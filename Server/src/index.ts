import express, { Request, Response } from "express";
import {
  Connection,
  LAMPORTS_PER_SOL,
  PublicKey,
  TokenBalance,
} from "@solana/web3.js";

const app = express();
const port = Number(process.env.PORT ?? 8080);
const rpcUrl = process.env.RPC_URL ?? "https://api.devnet.solana.com";
const providerName = "Sol402 Demo";
const connection = new Connection(rpcUrl, "confirmed");

type TransactionResponse = NonNullable<
  Awaited<ReturnType<Connection["getTransaction"]>>
>;

const requirementPayload = {
  payee: process.env.PAYEE ?? "DemoPayee1111111111111111111111111111111",
  amount: Number(process.env.PRICE ?? 0.01),
  mint: process.env.MINT ?? "SOL",
  memo: "levelpack-1",
  metadata: {
    product: "Level Pack 1",
    provider: providerName,
  },
};

app.get("/dl/levelpack-1", async (req: Request, res: Response) => {
  try {
    const paymentHeader = req.header("X-PAYMENT");
    if (!paymentHeader) {
      res.status(402).json(requirementPayload);
      return;
    }

    const decodedJson = Buffer.from(paymentHeader, "base64").toString("utf8");
    const receipt = JSON.parse(decodedJson) as {
      signature: string;
      payer: string;
      amount: number;
      mint: string;
    };

    const isValid = await verifyReceipt(receipt.signature, receipt.payer);
    if (!isValid) {
      res.status(402).json({
        ...requirementPayload,
        error: "Transaction signature could not be verified."
      });
      return;
    }

    res.status(200).json({
      assetUrl: "https://storage.example.com/levelpack-1.zip",
      message: "Payment accepted. Enjoy the DLC!",
    });
  } catch (error) {
    res.status(500).json({ message: (error as Error).message });
  }
});

async function verifyReceipt(signature: string, payer: string): Promise<boolean> {
  try {
    const normalizedPayer = new PublicKey(payer).toBase58();
    const normalizedPayee = new PublicKey(requirementPayload.payee).toBase58();

    const tx = await connection.getTransaction(signature, {
      commitment: "confirmed",
      maxSupportedTransactionVersion: 0,
    });

    if (!tx || !tx.meta) {
      return false;
    }

    if (tx.meta.err) {
      return false;
    }

    const mint = (requirementPayload.mint ?? "SOL").toUpperCase();
    if (mint === "SOL") {
      return verifySolTransfer(
        tx,
        normalizedPayer,
        normalizedPayee,
        requirementPayload.amount,
      );
    }

    return verifySplTransfer(
      tx,
      normalizedPayer,
      normalizedPayee,
      requirementPayload.amount,
      requirementPayload.mint,
    );
  } catch (error) {
    console.error("Failed to verify receipt", error);
    return false;
  }
}

function verifySolTransfer(
  tx: TransactionResponse,
  payer: string,
  payee: string,
  amount: number,
): boolean {
  const meta = tx.meta;
  if (!meta) {
    return false;
  }

  const accountKeys = tx.transaction.message.accountKeys.map((key: PublicKey) =>
    key.toBase58(),
  );
  const payerIndex = accountKeys.findIndex((key: string) => key === payer);
  const payeeIndex = accountKeys.findIndex((key: string) => key === payee);

  if (payerIndex === -1 || payeeIndex === -1) {
    return false;
  }

  const preBalances = meta.preBalances ?? [];
  const postBalances = meta.postBalances ?? [];

  const payerPre = BigInt(preBalances[payerIndex] ?? 0);
  const payerPost = BigInt(postBalances[payerIndex] ?? 0);
  const payeePre = BigInt(preBalances[payeeIndex] ?? 0);
  const payeePost = BigInt(postBalances[payeeIndex] ?? 0);

  const expectedLamports = BigInt(
    Math.round(amount * LAMPORTS_PER_SOL),
  );
  if (expectedLamports <= BigInt(0)) {
    return false;
  }

  const payeeDelta = payeePost - payeePre;
  if (payeeDelta < expectedLamports) {
    return false;
  }

  const payerDelta = payerPre - payerPost;
  if (payerDelta < expectedLamports) {
    return false;
  }

  return true;
}

function verifySplTransfer(
  tx: TransactionResponse,
  payer: string,
  payee: string,
  amount: number,
  mint: string,
): boolean {
  const meta = tx.meta;
  if (!meta) {
    return false;
  }

  const postBalances = (meta.postTokenBalances ?? []) as TokenBalance[];
  const preBalances = (meta.preTokenBalances ?? []) as TokenBalance[];

  const targetPost = postBalances.find(
    (entry: TokenBalance) => entry.mint === mint && entry.owner === payee,
  );
  if (!targetPost) {
    return false;
  }

  const decimals = targetPost.uiTokenAmount.decimals ?? 0;
  const expectedRaw = toRawAmount(amount, decimals);
  if (expectedRaw <= BigInt(0)) {
    return false;
  }

  const targetPre = preBalances.find(
    (entry: TokenBalance) => entry.mint === mint && entry.owner === payee,
  );

  const targetPreRaw = BigInt(targetPre?.uiTokenAmount.amount ?? "0");
  const targetPostRaw = BigInt(targetPost.uiTokenAmount.amount ?? "0");
  const targetDelta = targetPostRaw - targetPreRaw;
  if (targetDelta < expectedRaw) {
    return false;
  }

  const payerPre = preBalances.find(
    (entry: TokenBalance) => entry.mint === mint && entry.owner === payer,
  );
  const payerPost = postBalances.find(
    (entry: TokenBalance) => entry.mint === mint && entry.owner === payer,
  );

  if (!payerPre) {
    return false;
  }

  const payerPreRaw = BigInt(payerPre.uiTokenAmount.amount ?? "0");
  const payerPostRaw = BigInt(payerPost?.uiTokenAmount.amount ?? "0");
  const payerDelta = payerPreRaw - payerPostRaw;

  if (payerDelta < expectedRaw) {
    return false;
  }

  return true;
}

function toRawAmount(amount: number, decimals: number): bigint {
  const scale = Math.pow(10, Math.max(decimals, 0));
  return BigInt(Math.round(amount * scale));
}

app.listen(port, () => {
  console.log(`Sol402 demo server listening on http://localhost:${port}`);
});
