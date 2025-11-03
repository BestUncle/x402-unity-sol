using System;

namespace Sol402.Wallets.Mobile
{
    /// <summary>
    /// Result returned from a Mobile Wallet Adapter signing flow.
    /// </summary>
    public sealed class MobileSignResult
    {
        public MobileSignResult(string signature, byte[] signedTransaction, bool submitted)
        {
            Signature = signature ?? throw new ArgumentNullException(nameof(signature));
            SignedTransaction = signedTransaction ?? Array.Empty<byte>();
            Submitted = submitted;
        }

        public string Signature { get; }

        public byte[] SignedTransaction { get; }

        public bool Submitted { get; }
    }
}
