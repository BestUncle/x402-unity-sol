using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Sol402.Payment.Models;
using Sol402.Wallets;

namespace Sol402.Payment
{
    /// <summary>
    /// Provides helper methods to execute HTTP requests that require x402 payments before access is granted.
    /// </summary>
    public sealed class X402Client
    {
        private const string PaymentHeaderKey = "X-PAYMENT";
        private readonly HttpClient _httpClient;
        private readonly X402PaymentEngine _paymentEngine;
        private readonly X402Options _options;
        private readonly JsonSerializerOptions _serializerOptions;
        private readonly IWallet _wallet;

        /// <summary>
        /// Creates a new x402-aware HTTP client wrapper.
        /// </summary>
        /// <param name="httpClient">Underlying HTTP client to reuse for outbound requests.</param>
        /// <param name="paymentEngine">Engine responsible for settling payment requirements.</param>
        /// <param name="options">Runtime configuration for retries and headers.</param>
        /// <param name="wallet">Wallet used to sign and submit payments.</param>
        public X402Client(HttpClient httpClient, X402PaymentEngine paymentEngine, X402Options options, IWallet wallet)
        {
            _httpClient = httpClient;
            _paymentEngine = paymentEngine;
            _options = options.Clone();
            _wallet = wallet;
            _serializerOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
            };
        }

        /// <summary>
        /// Performs an HTTP GET that transparently handles HTTP 402 responses by executing the required payment and retrying.
        /// </summary>
        /// <param name="resourceUri">Target resource URI.</param>
        /// <param name="cancellationToken">Optional cancellation token.</param>
        /// <returns>The final HTTP 200 response message once payment succeeds.</returns>
        public async Task<HttpResponseMessage> GetWithX402Async(Uri resourceUri, CancellationToken cancellationToken = default)
        {
            if (resourceUri == null)
            {
                throw new ArgumentNullException(nameof(resourceUri));
            }

            X402PaymentReceipt? receipt = null;

            for (var attempt = 0; attempt < Math.Max(1, _options.MaxHttpRetries); attempt++)
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, resourceUri);

                if (receipt != null)
                {
                    var serializedReceipt = JsonSerializer.Serialize(receipt, _serializerOptions);
                    var encodedReceipt = Convert.ToBase64String(Encoding.UTF8.GetBytes(serializedReceipt));
                    request.Headers.Remove(PaymentHeaderKey);
                    request.Headers.Add(PaymentHeaderKey, encodedReceipt);

                    if (!string.IsNullOrWhiteSpace(_options.WalletHeaderKey))
                    {
                        request.Headers.Remove(_options.WalletHeaderKey);
                        request.Headers.Add(_options.WalletHeaderKey, _wallet.PublicKey);
                    }
                }

                var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);

                if (response.StatusCode == HttpStatusCode.PaymentRequired)
                {
                    var requirement = await ParseRequirementAsync(response, cancellationToken).ConfigureAwait(false);
                    response.Dispose();

                    receipt = await ExecutePaymentAsync(requirement, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                if (response.IsSuccessStatusCode)
                {
                    return response;
                }

                return response;
            }

            throw new InvalidOperationException($"Failed to satisfy the x402 payment for {resourceUri} after {_options.MaxHttpRetries} attempts.");
        }

        private async Task<X402PaymentRequirement> ParseRequirementAsync(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            if (string.IsNullOrWhiteSpace(json))
            {
                throw new InvalidOperationException("HTTP 402 response did not contain the expected payment requirement payload.");
            }

            var requirement = JsonSerializer.Deserialize<X402PaymentRequirement>(json, _serializerOptions);
            if (requirement == null)
            {
                throw new InvalidOperationException("Unable to deserialize payment requirement from HTTP 402 response.");
            }

            if (requirement.ExpiresAt.HasValue && requirement.ExpiresAt.Value < DateTimeOffset.UtcNow)
            {
                throw new InvalidOperationException("Payment requirement is already expired.");
            }

            return requirement;
        }

        private async Task<X402PaymentReceipt> ExecutePaymentAsync(X402PaymentRequirement requirement, CancellationToken cancellationToken)
        {
            var result = await _paymentEngine.FulfilPaymentAsync(requirement, cancellationToken).ConfigureAwait(false);
            return new X402PaymentReceipt
            {
                Signature = result.Signature,
                Slot = result.Slot,
                Mint = requirement.Mint,
                Payer = _wallet.PublicKey,
                Amount = requirement.Amount,
                Memo = requirement.Memo,
            };
        }
    }
}
