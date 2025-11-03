using System;

namespace X402.Payments
{
    [Serializable]
    public class X402PaymentConfig
    {
        public string ApiKey { get; set; }
        public string Network { get; set; }
        public string Currency { get; set; }
        public string PaymentEndpoint { get; set; }

        public X402PaymentConfig()
        {
            ApiKey = string.Empty;
            Network = "mainnet";
            Currency = "SOL";
            PaymentEndpoint = "https://api.solana.com";
        }
    }
}