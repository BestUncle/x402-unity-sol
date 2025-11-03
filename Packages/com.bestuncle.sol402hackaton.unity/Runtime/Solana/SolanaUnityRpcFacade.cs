using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Sol402.Solana.Models;
using Solana.Unity.Rpc;
using Solana.Unity.Rpc.Core.Http;
using Solana.Unity.Rpc.Types;
using Sol402;

namespace Sol402.Solana
{
    /// <summary>
    /// Solana RPC facade backed by the Solana Unity SDK.
    /// </summary>
    public sealed class SolanaUnityRpcFacade : ISolanaRpcFacade, IDisposable
    {
        private readonly IRpcClient _rpcClient;
        private readonly Commitment _commitment;
        private readonly Commitment _preflightCommitment;
        private readonly bool _skipPreflight;
        private readonly ConcurrentDictionary<string, byte> _mintDecimalsCache = new(StringComparer.OrdinalIgnoreCase);

        public SolanaUnityRpcFacade(IRpcClient rpcClient, Commitment commitment, Commitment preflightCommitment, bool skipPreflight)
        {
            _rpcClient = rpcClient;
            _commitment = commitment;
            _preflightCommitment = preflightCommitment;
            _skipPreflight = skipPreflight;
        }

        public static SolanaUnityRpcFacade FromRpcUrl(string rpcUrl, Commitment commitment, Commitment preflightCommitment, bool skipPreflight)
        {
            var client = ClientFactory.GetClient(rpcUrl);
            return new SolanaUnityRpcFacade(client, commitment, preflightCommitment, skipPreflight);
        }

        /// <summary>
        /// Builds a facade instance using the commitment, preflight, and RPC URL values provided by <see cref="X402Options"/>.
        /// </summary>
        public static SolanaUnityRpcFacade FromOptions(X402Options options)
        {
            var commitment = CommitmentUtility.Parse(options.Commitment, Commitment.Confirmed);
            var preflightCommitment = CommitmentUtility.Parse(options.PreflightCommitment, Commitment.Processed);
            return FromRpcUrl(options.RpcUrl, commitment, preflightCommitment, options.SkipPreflight);
        }

        public async Task<BlockhashSnapshot> GetLatestBlockhashAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = await _rpcClient.GetLatestBlockHashAsync(_commitment).ConfigureAwait(false);
            if (!result.WasSuccessful || result.Result == null)
            {
                throw new InvalidOperationException($"Unable to fetch latest blockhash: {result.Reason}");
            }

            return new BlockhashSnapshot(result.Result.Value.Blockhash, result.Result.Value.LastValidBlockHeight);
        }

        public async Task<string> SendTransactionAsync(byte[] signedTransaction, CancellationToken cancellationToken)
        {
            var payload = Convert.ToBase64String(signedTransaction);
            cancellationToken.ThrowIfCancellationRequested();
            var result = await _rpcClient.SendTransactionAsync(payload, _skipPreflight, _preflightCommitment).ConfigureAwait(false);
            if (!result.WasSuccessful || string.IsNullOrWhiteSpace(result.Result))
            {
                throw new InvalidOperationException($"Failed to send transaction: {result.Reason}");
            }

            return result.Result;
        }

        public async Task<SignatureStatusSnapshot?> GetSignatureStatusAsync(string signature, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = await _rpcClient.GetSignatureStatusesAsync(new[] { signature }, _commitment).ConfigureAwait(false);
            if (!result.WasSuccessful)
            {
                throw new InvalidOperationException($"Failed to fetch signature status: {result.Reason}");
            }

            var value = result.Result?.Value?[0];
            if (value == null)
            {
                return null;
            }

            var confirmation = value.ConfirmationStatus ?? (value.Confirmations > 0 ? "confirmed" : "processed");
            return new SignatureStatusSnapshot(confirmation, value.Err != null, value.Slot);
        }

        public async Task<byte> GetMintDecimalsAsync(string mint, CancellationToken cancellationToken)
        {
            if (_mintDecimalsCache.TryGetValue(mint, out var cached))
            {
                return cached;
            }

            cancellationToken.ThrowIfCancellationRequested();
            var result = await _rpcClient.GetTokenSupplyAsync(mint, _commitment).ConfigureAwait(false);
            if (!result.WasSuccessful || result.Result?.Value == null)
            {
                throw new InvalidOperationException($"Unable to fetch mint decimals for {mint}: {result.Reason}");
            }

            var decimals = (byte)result.Result.Value.Decimals;
            _mintDecimalsCache[mint] = decimals;
            return decimals;
        }

        public async Task<bool> AccountExistsAsync(string accountPublicKey, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = await _rpcClient.GetAccountInfoAsync(accountPublicKey, _commitment).ConfigureAwait(false);
            return result.WasSuccessful && result.Result?.Value != null;
        }

        public void Dispose()
        {
            (_rpcClient as IDisposable)?.Dispose();
        }
    }
}
