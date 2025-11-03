using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Sol402;
using Sol402.Payment;
using Sol402.Payment.Models;
using Sol402.Solana;
using Sol402.Solana.Models;
using Sol402.Utilities;
using Sol402.Wallets;
using Sol402.Wallets.Transactions;
using Solana.Unity.Programs;
using Solana.Unity.Rpc.Models;
using Solana.Unity.Wallet;

namespace Sol402Tests.Runtime
{
    public sealed class X402PaymentEngineTests
    {
        [Test]
        public async Task FulfilPaymentAsync_BuildsExpectedSolTransferAndMemo()
        {
            var payer = new Account();
            var payee = new Account();
            var options = new X402Options
            {
                PaymentConfirmationTimeoutSeconds = 10,
                ConfirmationPollIntervalSeconds = 0f,
            };

            var requirement = new X402PaymentRequirement
            {
                Payee = payee.PublicKey.Key,
                Amount = 0.25m,
                Mint = "SOL",
                Memo = "integration-test",
            };

            var wallet = new CapturingWallet(payer);
            var rpcFacade = new RecordingRpcFacade(_ => true, _ => 9);
            var engine = new X402PaymentEngine(options, wallet, rpcFacade);

            var result = await engine.FulfilPaymentAsync(requirement, CancellationToken.None).ConfigureAwait(false);

            Assert.That(result.Signature, Is.EqualTo(rpcFacade.SubmittedSignature));
            Assert.That(result.Slot, Is.EqualTo(rpcFacade.ReportedSlot));

            Assert.That(wallet.CapturedTransaction, Is.Not.Null);
            var transaction = wallet.CapturedTransaction!;
            Assert.That(transaction.FeePayer.Key, Is.EqualTo(payer.PublicKey.Key));
            Assert.That(transaction.RecentBlockHash, Is.EqualTo(rpcFacade.Blockhash.Blockhash));
            Assert.That(transaction.Signatures, Has.Count.EqualTo(1));
            Assert.That(transaction.Signatures[0].PublicKey.Key, Is.EqualTo(payer.PublicKey.Key));
            Assert.That(transaction.Signatures[0].Signature, Is.Null);

            var expectedLamports = (ulong)Math.Round(requirement.Amount * 1_000_000_000m, MidpointRounding.AwayFromZero);
            var expectedTransfer = SystemProgram.Transfer(payer.PublicKey, payee.PublicKey, expectedLamports);
            var expectedMemo = MemoProgram.NewMemo(payer.PublicKey, requirement.Memo);

            Assert.That(transaction.Instructions, Has.Count.EqualTo(2));
            AssertInstructionEqual(transaction.Instructions[0], expectedTransfer);
            AssertInstructionEqual(transaction.Instructions[1], expectedMemo);

            Assert.That(rpcFacade.LastSubmittedTransaction, Is.Not.Null);
            var submitted = rpcFacade.LastSubmittedTransaction!;
            Assert.That(Base58Encoding.Encode(submitted.Signatures[0].Signature), Is.EqualTo(result.Signature));
            Assert.That(rpcFacade.SignatureStatusQueries, Is.EquivalentTo(new[] { result.Signature }));
        }

        [Test]
        public async Task FulfilPaymentAsync_BuildsSplInstructionsAndCreatesAssociatedAccount()
        {
            var payer = new Account();
            var payee = new Account();
            var mintAccount = new Account();
            var mint = mintAccount.PublicKey;
            const byte decimals = 6;

            var payeeAta = AssociatedTokenAccountProgram.DeriveAssociatedTokenAccount(payee.PublicKey, mint);

            var options = new X402Options
            {
                PaymentConfirmationTimeoutSeconds = 10,
                ConfirmationPollIntervalSeconds = 0f,
            };

            var requirement = new X402PaymentRequirement
            {
                Payee = payee.PublicKey.Key,
                Amount = 12.345678m,
                Mint = mint.Key,
                Memo = "spl-payment",
            };

            var wallet = new CapturingWallet(payer);
            var rpcFacade = new RecordingRpcFacade(
                accountKey => !string.Equals(accountKey, payeeAta.Key, StringComparison.Ordinal),
                _ => decimals);

            var engine = new X402PaymentEngine(options, wallet, rpcFacade);
            var result = await engine.FulfilPaymentAsync(requirement, CancellationToken.None).ConfigureAwait(false);

            Assert.That(result.Signature, Is.EqualTo(rpcFacade.SubmittedSignature));
            Assert.That(result.Slot, Is.EqualTo(rpcFacade.ReportedSlot));

            Assert.That(wallet.CapturedTransaction, Is.Not.Null);
            var transaction = wallet.CapturedTransaction!;
            Assert.That(transaction.Instructions, Has.Count.EqualTo(3));

            var expectedCreate = AssociatedTokenAccountProgram.CreateAssociatedTokenAccount(payer.PublicKey, payee.PublicKey, mint);
            var payerAta = AssociatedTokenAccountProgram.DeriveAssociatedTokenAccount(payer.PublicKey, mint);
            var expectedRawAmount = ScaleAmount(requirement.Amount, decimals);
            var expectedTransfer = TokenProgram.TransferChecked(
                payerAta,
                mint,
                payeeAta,
                payer.PublicKey,
                expectedRawAmount,
                decimals,
                Array.Empty<PublicKey>());
            var expectedMemo = MemoProgram.NewMemo(payer.PublicKey, requirement.Memo);

            AssertInstructionEqual(transaction.Instructions[0], expectedCreate);
            AssertInstructionEqual(transaction.Instructions[1], expectedTransfer);
            AssertInstructionEqual(transaction.Instructions[2], expectedMemo);

            Assert.That(rpcFacade.AccountExistsQueries, Does.Contain(payeeAta.Key));
            Assert.That(rpcFacade.MintQueries, Is.EquivalentTo(new[] { mint.Key }));

            Assert.That(rpcFacade.LastSubmittedTransaction, Is.Not.Null);
            var submitted = rpcFacade.LastSubmittedTransaction!;
            Assert.That(Base58Encoding.Encode(submitted.Signatures[0].Signature), Is.EqualTo(result.Signature));
        }

        private static ulong ScaleAmount(decimal amount, byte decimals)
        {
            if (decimals == 0)
            {
                return (ulong)Math.Round(amount, MidpointRounding.AwayFromZero);
            }

            decimal scale = 1m;
            for (var i = 0; i < decimals; i++)
            {
                scale *= 10m;
            }

            return (ulong)Math.Round(amount * scale, MidpointRounding.AwayFromZero);
        }

        private static void AssertInstructionEqual(TransactionInstruction actual, TransactionInstruction expected)
        {
            Assert.That(actual.ProgramId.Key, Is.EqualTo(expected.ProgramId.Key));
            Assert.That(actual.Data, Is.EqualTo(expected.Data));
            Assert.That(actual.Keys.Count, Is.EqualTo(expected.Keys.Count));

            for (var i = 0; i < expected.Keys.Count; i++)
            {
                Assert.That(actual.Keys[i].PublicKey.Key, Is.EqualTo(expected.Keys[i].PublicKey.Key));
                Assert.That(actual.Keys[i].IsSigner, Is.EqualTo(expected.Keys[i].IsSigner));
                Assert.That(actual.Keys[i].IsWritable, Is.EqualTo(expected.Keys[i].IsWritable));
            }
        }

        private sealed class CapturingWallet : IWallet
        {
            private readonly Account _account;

            public CapturingWallet(Account account)
            {
                _account = account ?? throw new ArgumentNullException(nameof(account));
            }

            public Transaction? CapturedTransaction { get; private set; }

            public string PublicKey => _account.PublicKey.Key;

            public Task<SignedTransactionEnvelope> SignTransactionAsync(Transaction transaction, X402PaymentRequirement requirement, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();

                CapturedTransaction = Transaction.Deserialize(transaction.Serialize());
                var clone = Transaction.Deserialize(transaction.Serialize());
                clone.Sign(_account);
                var serialized = clone.Serialize();
                var signature = Base58Encoding.Encode(clone.Signatures[0].Signature);

                return Task.FromResult(new SignedTransactionEnvelope(signature, serialized, alreadySubmitted: false));
            }
        }

        private sealed class RecordingRpcFacade : ISolanaRpcFacade
        {
            private readonly Func<string, bool> _accountExistsSelector;
            private readonly Func<string, byte> _mintSelector;

            public RecordingRpcFacade(Func<string, bool> accountExistsSelector, Func<string, byte> mintSelector)
            {
                _accountExistsSelector = accountExistsSelector;
                _mintSelector = mintSelector;
                Blockhash = new BlockhashSnapshot(new Account().PublicKey.Key, 2048);
            }

            public BlockhashSnapshot Blockhash { get; }

            public ulong ReportedSlot { get; set; } = 654321UL;

            public Transaction? LastSubmittedTransaction { get; private set; }

            public byte[]? LastSubmittedBytes { get; private set; }

            public string? SubmittedSignature { get; private set; }

            public List<string> AccountExistsQueries { get; } = new();

            public List<string> MintQueries { get; } = new();

            public List<string> SignatureStatusQueries { get; } = new();

            public Task<BlockhashSnapshot> GetLatestBlockhashAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult(Blockhash);
            }

            public Task<string> SendTransactionAsync(byte[] signedTransaction, CancellationToken cancellationToken)
            {
                LastSubmittedBytes = signedTransaction;
                LastSubmittedTransaction = Transaction.Deserialize(signedTransaction);
                SubmittedSignature = Base58Encoding.Encode(LastSubmittedTransaction.Signatures[0].Signature);
                return Task.FromResult(SubmittedSignature);
            }

            public Task<SignatureStatusSnapshot?> GetSignatureStatusAsync(string signature, CancellationToken cancellationToken)
            {
                SignatureStatusQueries.Add(signature);
                return Task.FromResult<SignatureStatusSnapshot?>(new SignatureStatusSnapshot("finalized", hasError: false, ReportedSlot));
            }

            public Task<byte> GetMintDecimalsAsync(string mint, CancellationToken cancellationToken)
            {
                MintQueries.Add(mint);
                return Task.FromResult(_mintSelector(mint));
            }

            public Task<bool> AccountExistsAsync(string accountPublicKey, CancellationToken cancellationToken)
            {
                AccountExistsQueries.Add(accountPublicKey);
                return Task.FromResult(_accountExistsSelector(accountPublicKey));
            }
        }
    }
}
