using System;

namespace Sol402.Wallets.Phantom
{
    /// <summary>
    /// Helper method to provision a Phantom wallet bridge suited to the current runtime platform.
    /// </summary>
    public static class PhantomWalletBridgeFactory
    {
        public static IPhantomWalletBridge CreateDefault(bool submitViaWallet = true)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new PhantomWebGlBridge(submitViaWallet);
#else
            throw new PlatformNotSupportedException("Phantom wallet bridge is only available in WebGL builds. Use AccountWalletAdapter for local testing.");
#endif
        }
    }
}
