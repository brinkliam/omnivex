using UnityEngine;

namespace OMX.Game.Monetization
{
    /// <summary>Plugs the real SDK adapters into ServicesHub before the first scene loads (only when their packages are installed).</summary>
    static class MonetizationRegistrar
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register()
        {
#if OMX_LEVELPLAY
            ServicesHub.RealAdsFactory = cfg => new LevelPlayAdProvider(cfg);
#endif
#if OMX_IAP
            ServicesHub.RealStoreFactory = cfg => new PlayBillingProvider(cfg);
#endif
        }
    }
}
