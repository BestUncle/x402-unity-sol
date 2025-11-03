# Sol402 Unity SDK

Unity UPM package delivering the x402 payment protocol workflow on Solana for the Solana x402 Hackathon 2025.

## Repository Layout
- `Packages/com.bestuncle.sol402hackaton.unity` – source for the Sol402 Unity package (runtime, editor, samples, tests).
- `Server` – TypeScript/Express demo backend that enforces the HTTP 402 flow.
- `Documentation~` – developer docs, quickstarts, and video storyboard.
- `.github/workflows` – CI for linting the demo server and validating the package manifest.

## Quick Start
1. **Install the package**: add a file reference to `Packages/com.bestuncle.sol402hackaton.unity` inside your Unity project's `Packages/manifest.json`.
2. **Install the Solana Unity SDK**: pull in `com.solana.unity` (RPC + Wallet + Programs assemblies) so the payment engine can build and submit transactions.
3. **Configure Sol402**: open *Project Settings ▸ Sol402* to set the Devnet RPC endpoint, mint, and retry behaviour.
4. **Run the demo server**:
   ```powershell
   cd Server
   npm install
   npm run dev
   ```
5. **Play the sample**: open the *01 - Minimal x402 Flow* sample, press Play, and watch `GetWithX402Async` unlock the resource.

### Wallet adapters
- `InGameWallet` – ephemeral keypair for local testing.
- `AccountWalletAdapter` – wraps a `Solana.Unity.Wallet.Account` (perfect for Devnet hot wallets).
- `PhantomWalletAdapter` – bridges to a WebGL JavaScript layer that communicates with Phantom.

### WebGL + Phantom setup
- Switch Unity to the WebGL platform; `Sol402Phantom.jslib` (under `Packages/com.bestuncle.sol402hackaton.unity/Runtime/Wallets/Phantom/Plugins/WebGL`) is included automatically when the package is installed.
- Host the generated WebGL build from `https://` (required by Phantom) and open it with the Phantom browser extension enabled.
- Approve the signature prompt inside Phantom and watch the browser console for `Sol402` logs to confirm the bridge hand‑shake and transaction flow.

## Hackathon Deliverables
- Unity SDK with `X402Client`, `X402PaymentEngine`, wallet abstractions (`InGameWallet`, `AccountWalletAdapter`, `PhantomWalletAdapter`), and configuration UI.
- Phantom WebGL bridge plus the Minimal sample scene demonstrating the end-to-end flow.
- Demo HTTP server that now validates the payee, mint, and amount before unlocking the resource.
- Documentation set: quickstart, API overview, Devnet configuration, and demo video storyboard.
- GitHub Actions workflow that keeps the package linted and verified.

## License
MIT © BestUncle (scrooge3056@gmail.com)