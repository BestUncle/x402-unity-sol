using System.Threading;
using System.Threading.Tasks;
using Sol402.Payment.Models;

namespace Sol402.Wallets.Phantom
{
    /// <summary>
    /// Abstraction over the JavaScript bridge used to communicate with the Phantom wallet.
    /// </summary>
    public interface IPhantomWalletBridge
    {
        string PublicKey { get; }

        Task<PhantomSignResult> SignTransactionAsync(string transactionBase64, X402PaymentRequirement requirement, CancellationToken cancellationToken);

        Task SubmitTransactionAsync(string signedTransactionBase64, CancellationToken cancellationToken);
    }
}
