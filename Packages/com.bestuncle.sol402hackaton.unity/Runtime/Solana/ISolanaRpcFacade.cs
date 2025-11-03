using System.Threading;
using System.Threading.Tasks;
using Sol402.Solana.Models;

namespace Sol402.Solana
{
    /// <summary>
    /// Abstraction over Solana RPC operations required by the payment engine.
    /// </summary>
    public interface ISolanaRpcFacade
    {
        /// <summary>
        /// Retrieves the latest blockhash and last valid block height used when constructing a transaction.
        /// </summary>
        Task<BlockhashSnapshot> GetLatestBlockhashAsync(CancellationToken cancellationToken);

        /// <summary>
        /// Broadcasts a signed transaction to the network and returns the resulting signature.
        /// </summary>
        Task<string> SendTransactionAsync(byte[] signedTransaction, CancellationToken cancellationToken);

        /// <summary>
        /// Queries the status of a transaction signature until it reaches the desired commitment.
        /// </summary>
        Task<SignatureStatusSnapshot?> GetSignatureStatusAsync(string signature, CancellationToken cancellationToken);

        /// <summary>
        /// Looks up the decimal precision for an SPL mint (used when scaling token amounts).
        /// </summary>
        Task<byte> GetMintDecimalsAsync(string mint, CancellationToken cancellationToken);

        /// <summary>
        /// Checks whether an account exists on-chain (helpful for detecting associated token accounts).
        /// </summary>
        Task<bool> AccountExistsAsync(string accountPublicKey, CancellationToken cancellationToken);
    }
}
