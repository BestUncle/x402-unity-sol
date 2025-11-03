using System;

namespace Sol402.Wallets
{
    /// <summary>
    /// Represents the result returned by the payment engine after confirming a transaction on-chain.
    /// </summary>
    public sealed class WalletTransactionResult
    {
        /// <summary>
        /// Creates a new transaction result snapshot with signature and slot information.
        /// </summary>
        public WalletTransactionResult(string signature, ulong slot)
        {
            Signature = signature;
            Slot = slot;
            Timestamp = DateTimeOffset.UtcNow;
        }

        /// <summary>
        /// Base58 encoded Solana transaction signature.
        /// </summary>
        public string Signature { get; }

        /// <summary>
        /// Slot number at which the transaction reached the desired confirmation level.
        /// </summary>
        public ulong Slot { get; }

        /// <summary>
        /// UTC timestamp captured at confirmation time.
        /// </summary>
        public DateTimeOffset Timestamp { get; }
    }
}
