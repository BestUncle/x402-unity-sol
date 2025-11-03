# Sol402 Quickstart (Devnet)

## Prerequisites
- Unity 6 LTS
- Node.js 20+
- Solana CLI (`solana-keygen`, `solana airdrop`) configured for Devnet
- Solana Unity SDK (`com.solana.unity`) installed or available via Git submodule

## 1. Clone & Install
```powershell
cd d:\hackathon
git clone https://github.com/BestUncle/x402-unity-sol.git
```

## 2. Add the Package & Dependencies
Edit your Unity `Packages/manifest.json`:
```json
{
  "dependencies": {
    "com.bestuncle.sol402hackaton.unity": "file:../x402-unity-sol/Packages/com.bestuncle.sol402hackaton.unity",
    "com.solana.unity": "https://github.com/solana-mobile/solana-unity-sdk.git#upm"
  }
}
```

## 3. Configure Sol402
- Open *Project Settings ▸ Sol402*.
- RPC URL: `https://api.devnet.solana.com`.
- SPL Mint: leave empty for SOL or use `EPjFWdd5AufqSSqeM2qN1xzybapC8G4wEGGkZwyTDt1v` for USDC.
- Adjust timeouts/retries as needed.

## 4. Run the Demo Server
```powershell
cd x402-unity-sol/Server
npm install
npm run dev
```
Server responds on `http://localhost:8080/dl/levelpack-1` with a 402 payload until payment proof arrives.

## 5. Play the Sample
- Import *01 - Minimal x402 Flow* from the package samples UI.
- Open the scene, press Play, and monitor the Console for the 402 → payment → 200 lifecycle.
- Optional: assign a TextAsset with your 64-byte Devnet secret key JSON to the sample so it reuses a funded payer account.

## 6. Next Steps
- Swap in `AccountWalletAdapter` or `PhantomWalletAdapter` for production testing.
- Build for WebGL, serve the player from `https://`, and approve the Phantom prompt to confirm the bridge works end-to-end.
- Extend the sample to unlock real DLC content following the same HTTP 402 contract.
