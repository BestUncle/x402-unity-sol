# Changelog

All notable changes to the Sol402 Unity SDK will be documented in this file.

## [Unreleased]
- Integrated the Solana Unity SDK via `ISolanaRpcFacade` and refactored `X402PaymentEngine` to build, sign, broadcast, and confirm real transactions.
- Added wallet adapters: `AccountWalletAdapter` (Account-backed), enhanced `InGameWallet`, `PhantomWalletAdapter` for WebGL bridges, and `MobileWalletAdapter` for MWA integration.
- Introduced `SignedTransactionEnvelope`, commitment configuration options, and Solana helper utilities.
- Updated documentation (manual, API, quickstart) to cover Solana setup and wallet integration paths.
- Implemented the Phantom WebGL JavaScript bridge and Unity callback router for production-ready browser flows.
- Hardened the demo server receipt verification to enforce payee, mint, and amount checks for SOL and SPL transfers.
- Refreshed Phantom-focused setup docs (manual, quickstart, devnet-config) with WebGL testing guidance and backend validation notes.

## [0.1.0] - 2025-11-02
### Added
- Rebooted the project under the `com.bestuncle.sol402hackaton.unity` UPM package with `X402Client`, `X402PaymentEngine`, `X402Options`, and wallet abstractions.
- Introduced the Sol402 Project Settings provider and ScriptableObject-backed configuration asset.
- Added the `01 - Minimal x402 Flow` sample showcasing `GetWithX402Async`.
- Shipped a TypeScript/Express demo server that responds with HTTP 402 and validates payment receipts.
- Authored new documentation set: quickstart, API guide, Devnet configuration, and video storyboard.
- Configured GitHub Actions workflow to lint the demo server and validate the package manifest.

### Removed
- Legacy `X402PaymentProcessor` scaffolding, placeholder Solana clients, and outdated tests/samples.