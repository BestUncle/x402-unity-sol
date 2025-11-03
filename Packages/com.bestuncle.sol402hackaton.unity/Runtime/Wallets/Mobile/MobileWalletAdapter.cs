using System;
using System.Threading;
using System.Threading.Tasks;
using Sol402.Payment.Models;
using Sol402.Wallets;
using Sol402.Wallets.Transactions;
using Solana.Unity.Rpc.Models;

namespace Sol402.Wallets.Mobile
{
    /// <summary>
    /// Base adapter that forwards signing duties to the Solana Mobile Wallet Adapter.
    /// </summary>
    public sealed class MobileWalletAdapter : IWallet
    {
        private readonly IMobileWalletBridge _bridge;

        public MobileWalletAdapter(IMobileWalletBridge bridge)
        {
            _bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
        }

        public string PublicKey => _bridge.PublicKey;

        public async Task<SignedTransactionEnvelope> SignTransactionAsync(Transaction transaction, X402PaymentRequirement requirement, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var message = transaction.Serialize();
            var signResult = await _bridge.SignTransactionAsync(message, requirement, cancellationToken).ConfigureAwait(false);

            if (signResult.Submitted)
            {
                return new SignedTransactionEnvelope(signResult.Signature, null, alreadySubmitted: true);
            }

            if (signResult.SignedTransaction.Length == 0)
            {
                throw new InvalidOperationException("Mobile wallet bridge must return signed transaction bytes when submission is delegated to the SDK.");
            }

            return new SignedTransactionEnvelope(signResult.Signature, signResult.SignedTransaction, alreadySubmitted: false);
        }
    }
}
