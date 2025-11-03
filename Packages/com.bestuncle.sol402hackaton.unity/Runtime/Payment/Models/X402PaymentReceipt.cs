using System;
using System.Text.Json.Serialization;

namespace Sol402.Payment.Models
{
    /// <summary>
    /// Represents the payload sent back to the server inside the X-PAYMENT header.
    /// </summary>
    [Serializable]
    public sealed class X402PaymentReceipt
    {
        [JsonPropertyName("signature")]
        public string Signature { get; set; } = string.Empty;

        [JsonPropertyName("slot")]
        public ulong Slot { get; set; }

        [JsonPropertyName("mint")]
        public string Mint { get; set; } = string.Empty;

        [JsonPropertyName("payer")]
        public string Payer { get; set; } = string.Empty;

        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }

        [JsonPropertyName("memo")]
        public string Memo { get; set; } = string.Empty;
    }
}
