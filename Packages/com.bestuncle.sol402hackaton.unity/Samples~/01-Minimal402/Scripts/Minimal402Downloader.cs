using System;
using System;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Sol402;
using Sol402.Payment;
using Sol402.Solana;
using Sol402.Wallets;
using Solana.Unity.Wallet;
using UnityEngine;

namespace Sol402.Samples
{
    /// <summary>
    /// Demonstrates calling GetWithX402Async to unlock a protected resource when the scene starts.
    /// </summary>
    public sealed class Minimal402Downloader : MonoBehaviour
    {
        [SerializeField]
        private string resourceUrl = "https://localhost:8080/dl/levelpack-1";

        [SerializeField]
        [Tooltip("Optional JSON file containing a 64-byte Solana secret key array for the Devnet payer account.")]
        private TextAsset devnetSecretKeyJson;

        private X402Client? _client;
        private SolanaUnityRpcFacade? _rpcFacade;
    private Account? _account;

        private void Awake()
        {
            var options = X402Settings.LoadOrCreate().Options;
            _rpcFacade = SolanaUnityRpcFacade.FromOptions(options);
            var wallet = new AccountWalletAdapter(LoadOrCreateAccount());
            var paymentEngine = new X402PaymentEngine(options, wallet, _rpcFacade);
            _client = new X402Client(new HttpClient(), paymentEngine, options, wallet);
        }

        private async void Start()
        {
            if (_client == null)
            {
                Debug.LogError("X402Client has not been initialised.");
                return;
            }

            try
            {
                Debug.Log("Requesting protected resource via x402...");
                using var response = await _client.GetWithX402Async(new Uri(resourceUrl));
                var body = await response.Content.ReadAsStringAsync();
                Debug.Log($"Download response ({response.StatusCode}): {body}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"x402 request failed: {ex.Message}");
            }
        }

        private void OnDestroy()
        {
            _rpcFacade?.Dispose();
        }

        private Account LoadOrCreateAccount()
        {
            if (devnetSecretKeyJson != null && !string.IsNullOrWhiteSpace(devnetSecretKeyJson.text))
            {
                if (TryParseSecretKey(devnetSecretKeyJson.text, out var secretKey))
                {
                    _account = new Account(secretKey);
                    return _account;
                }
                Debug.LogError("Failed to parse Devnet secret key asset. Expected 64 comma-separated integers (JSON array). Using a fresh account instead.");
            }

            _account = new Account();
            Debug.LogWarning($"Generated new Devnet wallet: {_account.PublicKey.Key}. Fund it before running the download flow.");
            return _account;
        }

        private static bool TryParseSecretKey(string raw, out byte[] secretKey)
        {
            secretKey = Array.Empty<byte>();
            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }

            var trimmed = raw.Trim();
            if (trimmed.StartsWith("[") && trimmed.EndsWith("]"))
            {
                trimmed = trimmed.Substring(1, trimmed.Length - 2);
            }

            var parts = trimmed
                .Split(new[] { ',', '\n', '\r', '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(token => token.Trim())
                .ToArray();

            if (parts.Length < 64)
            {
                return false;
            }

            var buffer = new byte[parts.Length];
            for (var i = 0; i < parts.Length; i++)
            {
                if (!int.TryParse(parts[i], out var value) || value < 0 || value > 255)
                {
                    return false;
                }

                buffer[i] = (byte)value;
            }

            secretKey = buffer.Length == 64 ? buffer : buffer.Take(64).ToArray();
            return secretKey.Length == 64;
        }
    }
}
