using System;

namespace Sol402.Wallets.Phantom
{
    /// <summary>
    /// Represents an error surfaced while communicating with the Phantom wallet bridge.
    /// </summary>
    public sealed class PhantomWalletException : Exception
    {
        public PhantomWalletException(string message)
            : base(message)
        {
        }

        public PhantomWalletException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
