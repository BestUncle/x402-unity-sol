namespace Sol402.Solana.Models
{
    /// <summary>
    /// Represents the on-chain status of a submitted transaction signature.
    /// </summary>
    public sealed class SignatureStatusSnapshot
    {
        public SignatureStatusSnapshot(string confirmationStatus, bool hasError, ulong? slot)
        {
            ConfirmationStatus = confirmationStatus;
            HasError = hasError;
            Slot = slot;
        }

        public string ConfirmationStatus { get; }

        public bool HasError { get; }

        public ulong? Slot { get; }

        public bool IsFinalized => string.Equals(ConfirmationStatus, "finalized", System.StringComparison.OrdinalIgnoreCase);

        public bool IsConfirmed => string.Equals(ConfirmationStatus, "confirmed", System.StringComparison.OrdinalIgnoreCase) || IsFinalized;
    }
}
