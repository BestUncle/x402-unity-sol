using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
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
using Solana.Unity.Rpc.Models;
using Solana.Unity.Wallet;

namespace Sol402Tests.Runtime
{
    public sealed class X402ClientTests
    {
        [Test]
        public async Task GetWithX402Async_RetriesAfterPaymentRequired()
        {
            var payerAccount = new Account();
            var payeeAccount = new Account();

            var requirement = new X402PaymentRequirement
            {
                Payee = payeeAccount.PublicKey.Key,
                Amount = 0.01m,
                Mint = "SOL",
                Memo = "unit-test"
            };
            var handler = new RecordingHandler(requirement);
            var httpClient = new HttpClient(handler);
            var options = new X402Options { MaxHttpRetries = 2 };
            var wallet = new TestWallet(payerAccount);
            var rpcFacade = new FakeRpcFacade();
            var paymentEngine = new X402PaymentEngine(options, wallet, rpcFacade);
            var client = new X402Client(httpClient, paymentEngine, options, wallet);

            using var response = await client.GetWithX402Async(new Uri("https://example.com/test"));

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(handler.RequestCount, Is.EqualTo(2));
            Assert.That(handler.LastPaymentHeader, Is.Not.Null);
        }

        private sealed class RecordingHandler : HttpMessageHandler
        {
            private readonly string _serializedRequirement;
            private readonly ConcurrentQueue<HttpResponseMessage> _responses = new();

            public RecordingHandler(X402PaymentRequirement requirement)
            {
                _serializedRequirement = JsonSerializer.Serialize(requirement);
                _responses.Enqueue(CreatePaymentRequired());
                _responses.Enqueue(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("unlocked", Encoding.UTF8, "application/json")
                });
            }

            public int RequestCount { get; private set; }

            public string? LastPaymentHeader { get; private set; }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                RequestCount++;
                request.Headers.TryGetValues("X-PAYMENT", out var headerValues);
                LastPaymentHeader = headerValues is null ? null : string.Join(";", headerValues);

                if (_responses.TryDequeue(out var response))
                {
                    return Task.FromResult(response);
                }

                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.GatewayTimeout));
            }

            private HttpResponseMessage CreatePaymentRequired()
            {
                return new HttpResponseMessage(HttpStatusCode.PaymentRequired)
                {
                    Content = new StringContent(_serializedRequirement, Encoding.UTF8, "application/json")
                };
            }
        }

        private sealed class TestWallet : IWallet
        {
            private readonly Account _account;

            public TestWallet(Account account)
            {
                _account = account;
            }

            public string PublicKey => _account.PublicKey.Key;

            public Task<SignedTransactionEnvelope> SignTransactionAsync(Transaction transaction, X402PaymentRequirement requirement, CancellationToken cancellationToken)
            {
                var clone = Transaction.Deserialize(transaction.Serialize());
                clone.Sign(_account);
                var serialized = clone.Serialize();
                var signature = Base58Encoding.Encode(clone.Signatures[0].Signature);
                return Task.FromResult(new SignedTransactionEnvelope(signature, serialized, alreadySubmitted: false));
            }
        }

        private sealed class FakeRpcFacade : ISolanaRpcFacade
        {
            private readonly string _blockhash = new Account().PublicKey.Key;

            public Task<BlockhashSnapshot> GetLatestBlockhashAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult(new BlockhashSnapshot(_blockhash, 1024));
            }

            public Task<string> SendTransactionAsync(byte[] signedTransaction, CancellationToken cancellationToken)
            {
                var transaction = Transaction.Deserialize(signedTransaction);
                var signature = Base58Encoding.Encode(transaction.Signatures[0].Signature);
                return Task.FromResult(signature);
            }

            public Task<SignatureStatusSnapshot?> GetSignatureStatusAsync(string signature, CancellationToken cancellationToken)
            {
                var snapshot = new SignatureStatusSnapshot("finalized", hasError: false, slot: 123456UL);
                return Task.FromResult<SignatureStatusSnapshot?>(snapshot);
            }

            public Task<byte> GetMintDecimalsAsync(string mint, CancellationToken cancellationToken)
            {
                return Task.FromResult((byte)6);
            }

            public Task<bool> AccountExistsAsync(string accountPublicKey, CancellationToken cancellationToken)
            {
                return Task.FromResult(true);
            }
        }
    }
}
