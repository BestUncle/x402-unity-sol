# Sol402 Runtime API

## Overview
The Sol402 Unity SDK exposes two core runtime entrypoints:
- `Sol402.Payment.X402Client` orchestrates the HTTP 402 retry loop via `GetWithX402Async`.
- `Sol402.Payment.X402PaymentEngine` constructs, signs, and confirms Solana transactions.

Both components operate on Serializable models that match the x402 specification and are designed for extension toward production-ready wallet adapters and Solana Unity SDK bindings.

## `X402Client`
```csharp
public sealed class X402Client
{
    public Task<HttpResponseMessage> GetWithX402Async(Uri resourceUri, CancellationToken cancellationToken = default);
}
```
`GetWithX402Async` performs the following steps:
- Issues a standard `GET` request to the target URI.
- On `HTTP 402 Payment Required`, deserialises the response body into `X402PaymentRequirement`.
- Delegates settlement to `X402PaymentEngine.FulfilPaymentAsync`.
- Encodes the resulting `X402PaymentReceipt` and retries the request with the `X-PAYMENT` header.
- Returns the first non-402 response (success or failure) or throws after exhausting retries.

### `X402PaymentRequirement`
```json
{
  "payee": "Recipient public key",
  "amount": 0.01,
  "mint": "SOL",
  "memo": "levelpack-1",
  "expiresAt": "2025-11-11T23:59:59Z",
  "metadata": { "product": "Level Pack 1" }
}
```

### `X402PaymentReceipt`
```json
{
  "signature": "Base58 signature",
  "slot": 230450120,
  "mint": "SOL",
  "payer": "Wallet public key",
  "amount": 0.01,
  "memo": "levelpack-1"
}
```

## `X402PaymentEngine`
```csharp
public sealed class X402PaymentEngine
{
  public Task<WalletTransactionResult> FulfilPaymentAsync(X402PaymentRequirement requirement, CancellationToken cancellationToken);
}
```
- Builds a Solana transaction (native SOL or SPL token) using the Solana Unity Programs library, adding memo support when requested.
- Requests a signature envelope from the configured `IWallet` implementation.
- Broadcasts the transaction via an `ISolanaRpcFacade` (default `SolanaUnityRpcFacade`) unless the wallet already submitted it.
- Polls the Solana RPC for confirmation at the configured commitment level and returns the signature/slot pair.

### Wallet Abstraction
```csharp
public interface IWallet
{
  string PublicKey { get; }
  Task<SignedTransactionEnvelope> SignTransactionAsync(Transaction transaction, X402PaymentRequirement requirement, CancellationToken cancellationToken);
}
```

Implementations provided in the package:
- `InGameWallet` – auto-generated keypair for local testing.
- `AccountWalletAdapter` – wraps an existing `Solana.Unity.Wallet.Account`.
- `PhantomWalletAdapter` – bridges to a WebGL JavaScript layer that talks to Phantom.
- `MobileWalletAdapter` – integrates with the Solana Mobile Wallet Adapter through a platform bridge.

`SignedTransactionEnvelope` carries the base58 signature, optional signed bytes for broadcasting, and a flag indicating whether the wallet already submitted the transaction on behalf of the client.

### Solana RPC Facade
`ISolanaRpcFacade` abstracts blockhash retrieval, transaction submission, mint metadata, account lookups, and signature status polling. The default implementation (`SolanaUnityRpcFacade`) leverages `IRpcClient` from the Solana Unity SDK and honours the commitment settings in `X402Options`.

## Extensibility Notes
- Implement additional wallet adapters (Backpack, Mobile Wallet Adapter) by returning a `SignedTransactionEnvelope` from `SignTransactionAsync`.
- Swap in a custom `ISolanaRpcFacade` if you need rate limiting, batching, or priority fees.
- Extend `X402Options` to cover priority fee selection, alternative RPC endpoints, or advanced retry heuristics.