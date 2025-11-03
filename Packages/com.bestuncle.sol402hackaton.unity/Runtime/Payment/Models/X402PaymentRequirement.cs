using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Sol402.Payment.Models
{
    /// <summary>
    /// Represents the structured payload expected from an HTTP 402 response compliant with the x402 protocol.
    /// </summary>
    [Serializable]
    public sealed class X402PaymentRequirement
    {
        [JsonPropertyName("payee")]
        public string Payee { get; set; } = string.Empty;

        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }

        [JsonPropertyName("mint")]
        public string Mint { get; set; } = "SOL";

        [JsonPropertyName("expiresAt")]
        public DateTimeOffset? ExpiresAt { get; set; }

        [JsonPropertyName("memo")]
        public string Memo { get; set; } = string.Empty;

        [JsonPropertyName("metadata")]
        public Dictionary<string, string> Metadata { get; set; } = new();
    }
}
