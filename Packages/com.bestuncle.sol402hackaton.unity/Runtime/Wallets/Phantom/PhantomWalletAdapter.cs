using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Sol402.Payment.Models;
using Sol402.Wallets;
using Sol402.Wallets.Transactions;
using Solana.Unity.Rpc.Models;

namespace Sol402.Wallets.Phantom
{
    /// <summary>
    /// Wallet adapter that delegates signing to the Phantom browser wallet via a WebGL bridge.
    /// </summary>
    public sealed class PhantomWalletAdapter : IWallet
    {
        private readonly IPhantomWalletBridge _bridge;

        public PhantomWalletAdapter(IPhantomWalletBridge bridge)
        {
            _bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
        }

        public string PublicKey => _bridge.PublicKey;

        public async Task<SignedTransactionEnvelope> SignTransactionAsync(Transaction transaction, X402PaymentRequirement requirement, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var unsignedTransaction = Transaction.Deserialize(transaction.Serialize());
            if (unsignedTransaction.Signatures == null || unsignedTransaction.Signatures.Count == 0)
            {
                unsignedTransaction.Signatures = new List<SignaturePubKeyPair>
                {
                    new SignaturePubKeyPair { PublicKey = transaction.FeePayer }
                };
            }
            else
            {
                for (var i = 0; i < unsignedTransaction.Signatures.Count; i++)
                {
                    unsignedTransaction.Signatures[i].Signature = null;
                }
            }
            var serialized = unsignedTransaction.Serialize();
            var base64Transaction = Convert.ToBase64String(serialized);

            var signResult = await _bridge.SignTransactionAsync(base64Transaction, requirement, cancellationToken).ConfigureAwait(false);

            if (signResult.Submitted)
            {
                return new SignedTransactionEnvelope(signResult.Signature, null, alreadySubmitted: true);
            }

            var signedBytes = Convert.FromBase64String(signResult.SignedTransactionBase64);
            return new SignedTransactionEnvelope(signResult.Signature, signedBytes, alreadySubmitted: false);
        }
    }
}
