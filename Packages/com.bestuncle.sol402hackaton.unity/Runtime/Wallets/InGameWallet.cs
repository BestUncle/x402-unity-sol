using System;
using System.Threading;
using System.Threading.Tasks;
using Sol402.Payment.Models;
using Sol402.Utilities;
using Sol402.Wallets.Transactions;
using Solana.Unity.Rpc.Models;
using Solana.Unity.Wallet;

namespace Sol402.Wallets
{
    /// <summary>
    /// Development-only wallet that keeps a randomly generated keypair in memory.
    /// </summary>
    public sealed class InGameWallet : IWallet
    {
        private readonly Account _account;

        /// <summary>
        /// Instantiates an in-memory keypair suitable for development-only flows.
        /// </summary>
        public InGameWallet()
        {
            _account = new Account();
            PublicKey = _account.PublicKey.Key;
        }

        /// <inheritdoc />
        public string PublicKey { get; }

        /// <inheritdoc />
        public Task<SignedTransactionEnvelope> SignTransactionAsync(Transaction transaction, X402PaymentRequirement requirement, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var clone = Transaction.Deserialize(transaction.Serialize());
            clone.Sign(_account);
            var serialized = clone.Serialize();
            var signatureBytes = clone.Signatures[0].Signature;
            var signature = Base58Encoding.Encode(signatureBytes);

            var envelope = new SignedTransactionEnvelope(signature, serialized, alreadySubmitted: false);
            return Task.FromResult(envelope);
        }
    }
}
