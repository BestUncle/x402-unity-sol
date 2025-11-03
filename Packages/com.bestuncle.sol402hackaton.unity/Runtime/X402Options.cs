using System;
using UnityEngine;

namespace Sol402
{
    /// <summary>
    /// Represents the configuration options required to drive the x402 payment lifecycle.
    /// </summary>
    [Serializable]
    public class X402Options
    {
        [Tooltip("Solana RPC endpoint used to submit and confirm transactions.")]
        public string RpcUrl = "https://api.devnet.solana.com";

        [Tooltip("Optional custom HTTP header carrying wallet identity.")]
        public string WalletHeaderKey = "X-WALLET";

        [Tooltip("Timeout in seconds for individual Solana transaction confirmation checks.")]
        public int PaymentConfirmationTimeoutSeconds = 60;

        [Tooltip("Delay in seconds between retries when polling Solana confirmation status.")]
        public float ConfirmationPollIntervalSeconds = 2f;

        [Tooltip("Maximum number of times the HTTP request will retry with the X-PAYMENT header.")]
        public int MaxHttpRetries = 3;

        [Tooltip("Optional mint address for the SPL token used to settle payments (default SOL).")]
        public string SplMintAddress = string.Empty;

        [Tooltip("Friendly name of the payment provider to surface in UI copy.")]
        public string ProviderName = "x402";

    [Tooltip("Desired commitment level when checking transaction status.")]
    public string Commitment = "confirmed";

    [Tooltip("Commitment level used for preflight checks when submitting transactions.")]
    public string PreflightCommitment = "processed";

    [Tooltip("Skips Solana preflight checks when broadcasting transactions.")]
    public bool SkipPreflight;

        /// <summary>
        /// Creates a defensive copy of the current configuration to avoid shared state mutations.
        /// </summary>
        public X402Options Clone()
        {
            return (X402Options)MemberwiseClone();
        }
    }
}
