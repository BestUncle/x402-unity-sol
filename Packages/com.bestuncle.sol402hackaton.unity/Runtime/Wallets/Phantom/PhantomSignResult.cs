using System;

namespace Sol402.Wallets.Phantom
{
    /// <summary>
    /// Container for the data returned by the Phantom wallet after signing a transaction.
    /// </summary>
    public sealed class PhantomSignResult
    {
        public PhantomSignResult(string signature, string signedTransactionBase64, bool submitted)
        {
            Signature = signature ?? throw new ArgumentNullException(nameof(signature));
            SignedTransactionBase64 = signedTransactionBase64 ?? string.Empty;
            Submitted = submitted;
        }

        public string Signature { get; }

        public string SignedTransactionBase64 { get; }

        public bool Submitted { get; }
    }
}
