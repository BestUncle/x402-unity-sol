# Devnet Configuration

```
RPC_URL=https://api.devnet.solana.com
PAYEE=F1ctPayeeKey11111111111111111111111111111
PRICE=0.01
MINT=SOL
```

Store these values in a `.env` file inside `/Server` while developing. Use `solana-keygen new --outfile devnet-authority.json` to generate a wallet and request funds using `solana airdrop 1 <PUBKEY> --url https://api.devnet.solana.com`.

For the Unity sample, export the 64-byte secret key array (`solana-keygen export devnet-authority.json --format json-compact`) and drop it into a `TextAsset` so the `Minimal402Downloader` can reuse the same payer account.

The demo server verifies that the submitted transaction paid `PAYEE` the configured `PRICE` in the declared `MINT`, so keep these environment variables in sync with your funded Devnet wallet and test mint.
