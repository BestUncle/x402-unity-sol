#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Threading;
using System.Threading.Tasks;
using Sol402.Payment.Models;
using Sol402.Wallets.Transactions;

namespace Sol402.Wallets.Phantom
{
    /// <summary>
    /// WebGL implementation of the Phantom wallet bridge that relies on a JavaScript plugin for provider access.
    /// </summary>
    public sealed class PhantomWebGlBridge : IPhantomWalletBridge, IDisposable
    {
        private readonly PhantomWebGlCallbackRouter _router;
        private readonly bool _submitViaWallet;
        private string _publicKey = string.Empty;
        private bool _disposed;

        public PhantomWebGlBridge(bool submitViaWallet)
        {
            _router = PhantomWebGlCallbackRouter.Instance;
            _submitViaWallet = submitViaWallet;
        }

        public string PublicKey => _publicKey;

        public async Task<PhantomSignResult> SignTransactionAsync(string transactionBase64, X402PaymentRequirement requirement, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(transactionBase64))
            {
                throw new ArgumentException("Transaction payload cannot be empty when using Phantom.", nameof(transactionBase64));
            }

            ThrowIfDisposed();

            if (string.IsNullOrWhiteSpace(_publicKey))
            {
                _publicKey = await _router.ConnectAsync(onlyIfTrusted: false, cancellationToken).ConfigureAwait(false);
            }

            var result = await _router.SignTransactionAsync(transactionBase64, _submitViaWallet, cancellationToken).ConfigureAwait(false);

            if (string.IsNullOrWhiteSpace(result.Signature))
            {
                throw new PhantomWalletException("Phantom did not return a transaction signature.");
            }

            return result;
        }

        public Task SubmitTransactionAsync(string signedTransactionBase64, CancellationToken cancellationToken)
        {
            ThrowIfDisposed();
            if (string.IsNullOrWhiteSpace(signedTransactionBase64))
            {
                throw new ArgumentException("Signed transaction payload cannot be empty when submitting via Phantom.", nameof(signedTransactionBase64));
            }

            return _router.SubmitTransactionAsync(signedTransactionBase64, cancellationToken);
        }

        public void Dispose()
        {
            _disposed = true;
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(PhantomWebGlBridge));
            }
        }
    }
}
#endif
