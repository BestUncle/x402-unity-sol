using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Sol402.Payment.Models;
using Sol402.Solana;
using Sol402.Wallets;
using Sol402.Wallets.Transactions;
using Solana.Unity.Programs;
using Solana.Unity.Rpc.Models;
using Solana.Unity.Wallet;

namespace Sol402.Payment
{
    /// <summary>
    /// Responsible for orchestrating Solana transaction creation, submission, and confirmation for an x402 payment requirement.
    /// </summary>
    public sealed class X402PaymentEngine
    {
        private const decimal LamportsPerSol = 1_000_000_000m;
        private readonly X402Options _options;
        private readonly IWallet _wallet;
        private readonly ISolanaRpcFacade _rpcFacade;

        /// <summary>
        /// Creates a new payment engine for a specific wallet and configuration profile.
        /// </summary>
        public X402PaymentEngine(X402Options options, IWallet wallet, ISolanaRpcFacade rpcFacade)
        {
            _options = options.Clone();
            _wallet = wallet;
            _rpcFacade = rpcFacade;
        }

        /// <summary>
        /// Fulfils an x402 payment requirement by building, signing, sending, and confirming a transaction.
        /// </summary>
        /// <param name="requirement">The payment requirement received from the HTTP 402 response.</param>
        /// <param name="cancellationToken">Token used to cancel the fulfilment process.</param>
        /// <returns>A transaction result containing the Solana signature and slot.</returns>
        public async Task<WalletTransactionResult> FulfilPaymentAsync(X402PaymentRequirement requirement, CancellationToken cancellationToken)
        {
            var transaction = await BuildTransactionAsync(requirement, cancellationToken).ConfigureAwait(false);
            var signedEnvelope = await _wallet.SignTransactionAsync(transaction, requirement, cancellationToken).ConfigureAwait(false);

            if (string.IsNullOrWhiteSpace(signedEnvelope.Signature))
            {
                throw new InvalidOperationException("Wallet did not return a valid transaction signature.");
            }

            if (!signedEnvelope.AlreadySubmitted)
            {
                if (signedEnvelope.SerializedTransaction == null)
                {
                    throw new InvalidOperationException("Wallet did not provide serialized transaction bytes for broadcasting.");
                }

                var broadcastSignature = await _rpcFacade.SendTransactionAsync(signedEnvelope.SerializedTransaction, cancellationToken).ConfigureAwait(false);
                var slotResult = await WaitForConfirmationAsync(broadcastSignature, cancellationToken).ConfigureAwait(false);
                return new WalletTransactionResult(broadcastSignature, slotResult);
            }

            var slot = await WaitForConfirmationAsync(signedEnvelope.Signature, cancellationToken).ConfigureAwait(false);
            return new WalletTransactionResult(signedEnvelope.Signature, slot);
        }

        private async Task<Transaction> BuildTransactionAsync(X402PaymentRequirement requirement, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(requirement.Payee))
            {
                throw new ArgumentException("Payment requirement did not specify a payee public key.", nameof(requirement));
            }

            var blockhash = await _rpcFacade.GetLatestBlockhashAsync(cancellationToken).ConfigureAwait(false);
            var payer = new PublicKey(_wallet.PublicKey);
            var payee = new PublicKey(requirement.Payee);

            var instructions = new List<TransactionInstruction>();

            if (string.IsNullOrWhiteSpace(requirement.Mint) || string.Equals(requirement.Mint, "SOL", StringComparison.OrdinalIgnoreCase))
            {
                instructions.Add(BuildNativeTransferInstruction(payer, payee, requirement.Amount));
            }
            else
            {
                var splInstructions = await BuildSplTransferInstructionsAsync(payer, payee, requirement, cancellationToken).ConfigureAwait(false);
                instructions.AddRange(splInstructions);
            }

            if (!string.IsNullOrWhiteSpace(requirement.Memo))
            {
                instructions.Add(MemoProgram.NewMemo(payer, requirement.Memo));
            }

            return new Transaction
            {
                FeePayer = payer,
                RecentBlockHash = blockhash.Blockhash,
                Signatures = new List<SignaturePubKeyPair>
                {
                    new SignaturePubKeyPair
                    {
                        PublicKey = payer,
                        Signature = null,
                    },
                },
                Instructions = instructions,
            };
        }

        private async Task<ulong> WaitForConfirmationAsync(string signature, CancellationToken cancellationToken)
        {
            var start = DateTimeOffset.UtcNow;
            var timeout = TimeSpan.FromSeconds(_options.PaymentConfirmationTimeoutSeconds);
            while (DateTimeOffset.UtcNow - start < timeout)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var status = await _rpcFacade.GetSignatureStatusAsync(signature, cancellationToken).ConfigureAwait(false);
                if (status != null)
                {
                    if (status.HasError)
                    {
                        throw new InvalidOperationException($"Transaction {signature} failed to confirm.");
                    }

                    if (status.IsFinalized || status.IsConfirmed)
                    {
                        return status.Slot ?? 0UL;
                    }
                }

                await Task.Delay(TimeSpan.FromSeconds(_options.ConfirmationPollIntervalSeconds), cancellationToken).ConfigureAwait(false);
            }

            throw new TimeoutException($"Transaction {signature} was not confirmed within the allotted timeout.");
        }

        private static TransactionInstruction BuildNativeTransferInstruction(PublicKey payer, PublicKey payee, decimal amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Payment amount must be greater than zero.");
            }

            var lamports = (ulong)Math.Round(amount * LamportsPerSol, MidpointRounding.AwayFromZero);
            return SystemProgram.Transfer(payer, payee, lamports);
        }

        private async Task<IReadOnlyList<TransactionInstruction>> BuildSplTransferInstructionsAsync(PublicKey payer, PublicKey payee, X402PaymentRequirement requirement, CancellationToken cancellationToken)
        {
            var mint = new PublicKey(requirement.Mint);
            var payerTokenAccount = AssociatedTokenAccountProgram.DeriveAssociatedTokenAccount(payer, mint);
            var payeeTokenAccount = AssociatedTokenAccountProgram.DeriveAssociatedTokenAccount(payee, mint);

            var instructions = new List<TransactionInstruction>();

            if (!await _rpcFacade.AccountExistsAsync(payeeTokenAccount.Key, cancellationToken).ConfigureAwait(false))
            {
                instructions.Add(AssociatedTokenAccountProgram.CreateAssociatedTokenAccount(payer, payee, mint));
            }

            var decimals = await _rpcFacade.GetMintDecimalsAsync(requirement.Mint, cancellationToken).ConfigureAwait(false);
            var rawAmount = ScaleSplTokenAmount(requirement.Amount, decimals);

            instructions.Add(TokenProgram.TransferChecked(
                payerTokenAccount,
                mint,
                payeeTokenAccount,
                payer,
                rawAmount,
                decimals,
                Array.Empty<PublicKey>()));

            return instructions;
        }

        private static ulong ScaleSplTokenAmount(decimal amount, byte decimals)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Payment amount must be greater than zero.");
            }

            decimal scale = 1m;
            for (var i = 0; i < decimals; i++)
            {
                scale *= 10m;
            }

            var raw = amount * scale;
            return (ulong)Math.Round(raw, MidpointRounding.AwayFromZero);
        }
    }
}
