# 01 - Minimal x402 Flow

This sample demonstrates the bare minimum required to unlock a protected resource using the Sol402 Unity SDK. It relies on the Solana Unity SDK and spins up an ephemeral `Account` to fund the payment.

## Steps
- Add the `Minimal402Downloader` MonoBehaviour to an empty GameObject.
- (Optional) Assign a `TextAsset` containing your 64-byte Devnet secret key JSON to the `Devnet Secret Key Json` field. Leaving it empty generates a fresh account and logs the public key that needs funding.
- Ensure the demo server is running (see `/Server` in the repository).
- Enter Play Mode to trigger the `GetWithX402Async` flow.
