using System;
using Solana.Unity.Rpc.Types;

namespace Sol402.Solana
{
    internal static class CommitmentUtility
    {
        public static Commitment Parse(string? value, Commitment fallback)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return fallback;
            }

            if (Enum.TryParse<Commitment>(value, true, out var commitment))
            {
                return commitment;
            }

            return fallback;
        }
    }
}
