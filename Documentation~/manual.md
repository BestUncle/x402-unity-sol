# Sol402 Developer Manual

## Overview
Sol402 packages the x402 HTTP payment workflow for Unity titles targeting the Solana blockchain. It handles the 402 negotiation, constructs on-chain transactions, and retries the protected request after presenting proof-of-payment.

## Installing the Package
1. Clone this repository alongside your Unity project.
2. Add a `file:` dependency in your Unity `Packages/manifest.json` pointing to `Packages/com.bestuncle.sol402hackaton.unity`.
3. Install the Solana Unity SDK (`com.solana.unity`) so the runtime can access the RPC, Programs, and Wallet assemblies.
4. Open Unity and import the *01 - Minimal x402 Flow* sample from the Package Manager to preview the integration.

## Configuring Sol402
Open *Project Settings ▸ Sol402* to customise:
- **RPC URL** – Devnet endpoint by default.
- **SPL Mint Address** – leave blank for SOL, or specify an SPL token (e.g., USDC).
- **HTTP Retries** – number of times `GetWithX402Async` resubmits the request with payment proof.
- **Confirmation Settings** – timeout and polling cadence for Solana confirmations.
- **Commitment / Preflight / Skip Preflight** – map directly onto Solana RPC submission settings.

Settings are stored in `Assets/Resources/Sol402/X402Settings.asset`, making them addressable at runtime via `X402Settings.LoadOrCreate()`.

## Runtime Components
- `X402Client` – performs the HTTP 402 negotiation.
- `X402PaymentEngine` – builds Solana transactions, requests signatures from the current wallet, broadcasts via the Solana Unity SDK facade, and polls for confirmation.
- `IWallet` – abstraction for wallet adapters (Phantom, Backpack, extensions).
- `InGameWallet` – development-only adapter wrapping an ephemeral `Solana.Unity.Wallet.Account`.
- `AccountWalletAdapter` – signs transactions using a provided `Account` (ideal for Devnet wallets and CI pipelines).
- `PhantomWalletAdapter` – hands unsigned transactions to a JavaScript bridge that talks to Phantom before optionally broadcasting.
- `SolanaUnityRpcFacade` – convenience wrapper over `IRpcClient` providing blockhash, submission, status, mint, and account helpers.

### Phantom WebGL bridge
- Switch Unity to the WebGL build target and keep the package-provided `Sol402Phantom.jslib` under `Assets/Plugins/WebGL` so the bridge loads at runtime.
- Serve builds from `https://` (Phantom requires a secure context) and approve the wallet prompt to validate the connect/sign/submit loop.
- Use the browser console to review messages prefixed with `Sol402` when diagnosing handshake issues between Unity and the JavaScript bridge.

### Typical Usage
```csharp
var settings = X402Settings.LoadOrCreate();
var wallet = new AccountWalletAdapter(new Account());
using var rpcFacade = SolanaUnityRpcFacade.FromOptions(settings.Options);
var engine = new X402PaymentEngine(settings.Options, wallet, rpcFacade);
var client = new X402Client(new HttpClient(), engine, settings.Options, wallet);

using var response = await client.GetWithX402Async(new Uri("https://localhost:8080/dl/levelpack-1"));
```

## Extending Wallet Support
Implement `IWallet` and wire it into `X402Client`:
```csharp
public sealed class BackpackWallet : IWallet
{
	private readonly IBackpackBridge _bridge;

	public BackpackWallet(IBackpackBridge bridge)
	{
		_bridge = bridge;
	}

	public string PublicKey => _bridge.PublicKey;

	public async Task<SignedTransactionEnvelope> SignTransactionAsync(
		Transaction transaction,
		X402PaymentRequirement requirement,
		CancellationToken token)
	{
		var unsignedBase64 = Convert.ToBase64String(transaction.Serialize());
		var signResult = await _bridge.SignAsync(unsignedBase64, requirement, token);
		var signedBytes = Convert.FromBase64String(signResult.SignedTransactionBase64);
		return new SignedTransactionEnvelope(signResult.Signature, signedBytes, alreadySubmitted: false);
	}
}
```

## Backend Expectations
The demo server under `/Server` illustrates the contract:
- First `GET` returns `402` with a JSON payload.
- Client pays the specified amount and retries with `X-PAYMENT: <base64 receipt>`.
- Server validates the signature, payee, mint, and amount on-chain, then returns `200` with the resource payload.

## Next Steps
- Swap out `InGameWallet` for `AccountWalletAdapter`, `PhantomWalletAdapter`, or your own `IWallet` implementation as you move from prototyping to production.
- Run a WebGL build with Phantom enabled to confirm the full payment flow against the demo server.

## Troubleshooting
- Ensure Devnet funds exist for your wallet (`solana airdrop 1 <PUBKEY>`).
- Confirm the RPC endpoint is reachable; fallback to `https://api.devnet.solana.com`.
- Verify your backend decodes the `X-PAYMENT` header and checks `signature`, `amount`, and `memo`.

## Support
Open an issue on GitHub or contact scrooge3056@gmail.com with logs and reproduction steps.