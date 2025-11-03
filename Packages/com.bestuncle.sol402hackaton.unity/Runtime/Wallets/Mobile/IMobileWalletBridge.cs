using System.Threading;
using System.Threading.Tasks;
using Sol402.Payment.Models;

namespace Sol402.Wallets.Mobile
{
    /// <summary>
    /// Describes the host-side bridge responsible for interacting with the Solana Mobile Wallet Adapter (MWA).
    /// </summary>
    public interface IMobileWalletBridge
    {
        string PublicKey { get; }

        Task<MobileSignResult> SignTransactionAsync(byte[] message, X402PaymentRequirement requirement, CancellationToken cancellationToken);
    }
}
