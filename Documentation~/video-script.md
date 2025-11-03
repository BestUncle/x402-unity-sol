# Demo Video Script (≤3 minutes)

**0:00 – 0:10** — Title card with project name, hackathon category, and team credit.

**0:10 – 0:40** — Problem framing. Narration: “HTTP 402 unlocks paywalled game content. With Sol402 we bring it into Unity on Solana.” Show slide with the x402 flow.

**0:40 – 1:30** — Live Unity demo. Highlight the Project Settings panel, then Play the sample scene. Console logs show 402 → payment transaction signature → 200 success. Overlay callouts for `GetWithX402Async` and `X-PAYMENT` header.

**1:30 – 2:10** — Backend walkthrough. Switch to VS Code, show Express route verifying the Solana signature, emphasize TODO hook for on-chain validation.

**2:10 – 2:40** — Architecture overview. Quick cut to diagram (client, wallet adapters, Solana RPC, backend). Spotlight the new wallet lineup (InGame, Account, Phantom/WebGL) and call out Mobile Wallet Adapter as the next milestone.

**2:40 – 3:00** — Call to action. Narration: “Clone the repo, drop the package into your Unity game, and start shipping x402 paywalls on Solana.” End with GitHub URL and contact email.
