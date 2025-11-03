# Sol402 Demo Server

Minimal Express server that enforces the x402 payment flow for the `levelpack-1` asset.

## Scripts
- `npm run dev` – start the server with auto-reload.
- `npm run build` – compile to `dist/`.
- `npm start` – run the compiled JavaScript.
- `npm run lint` – lint TypeScript sources.

## Environment Variables
- `PORT` – listening port (default `8080`).
- `RPC_URL` – Solana RPC endpoint (default Devnet).
- `PAYEE` – destination account for Devnet payments.
- `PRICE` – amount in SOL.
- `MINT` – optional SPL mint (default native SOL).
