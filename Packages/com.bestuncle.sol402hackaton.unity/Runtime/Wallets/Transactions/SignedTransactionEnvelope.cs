using System;

namespace Sol402.Wallets.Transactions
{
    /// <summary>
    /// Describes a signed transaction returned from a wallet adapter.
    /// </summary>
    public sealed class SignedTransactionEnvelope
    {
        public SignedTransactionEnvelope(string signature, byte[]? serializedTransaction, bool alreadySubmitted)
        {
            Signature = signature ?? throw new ArgumentNullException(nameof(signature));
            SerializedTransaction = serializedTransaction;
            AlreadySubmitted = alreadySubmitted;
        }

        /// <summary>
        /// Base58 encoded transaction signature.
        /// </summary>
        public string Signature { get; }

        /// <summary>
        /// Signed transaction bytes ready to be sent over RPC. Null if the wallet already broadcast the transaction.
        /// </summary>
        public byte[]? SerializedTransaction { get; }

        /// <summary>
        /// Indicates whether the wallet already submitted the transaction to the network.
        /// </summary>
        public bool AlreadySubmitted { get; }
    }
}
