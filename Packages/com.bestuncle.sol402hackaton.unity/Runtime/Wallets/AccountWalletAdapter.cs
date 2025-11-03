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
    /// Wallet adapter backed by a Solana Unity <see cref="Account" /> instance.
    /// </summary>
    public sealed class AccountWalletAdapter : IWallet
    {
        private readonly Account _account;

        public AccountWalletAdapter(Account account)
        {
            _account = account ?? throw new ArgumentNullException(nameof(account));
        }

        /// <inheritdoc />
        public string PublicKey => _account.PublicKey.Key;

        /// <inheritdoc />
        public Task<SignedTransactionEnvelope> SignTransactionAsync(Transaction transaction, X402PaymentRequirement requirement, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var clone = Transaction.Deserialize(transaction.Serialize());
            clone.Sign(_account);
            var serialized = clone.Serialize();
            var signature = Base58Encoding.Encode(clone.Signatures[0].Signature);
            var envelope = new SignedTransactionEnvelope(signature, serialized, alreadySubmitted: false);
            return Task.FromResult(envelope);
        }
    }
}
