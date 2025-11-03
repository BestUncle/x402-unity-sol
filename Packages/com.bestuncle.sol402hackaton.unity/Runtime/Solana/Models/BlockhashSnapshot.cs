namespace Sol402.Solana.Models
{
    /// <summary>
    /// Represents the latest blockhash information used when composing new transactions.
    /// </summary>
    public sealed class BlockhashSnapshot
    {
        public BlockhashSnapshot(string blockhash, ulong lastValidBlockHeight)
        {
            Blockhash = blockhash;
            LastValidBlockHeight = lastValidBlockHeight;
        }

        public string Blockhash { get; }

        public ulong LastValidBlockHeight { get; }
    }
}
