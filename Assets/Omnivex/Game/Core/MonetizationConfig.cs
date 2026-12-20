using System;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// Keys for real ads and billing, read from Resources/OmnivexMonetization.json. Paste the LevelPlay app key and ad
    /// unit ids there once the LevelPlay account exists (see docs/LAUNCH_GUIDE.md). With no app key, device builds show
    /// no ads at all (never the test placeholder); the editor and the web build keep the mock "TEST AD" presenter.
    /// </summary>
    [Serializable]
    public sealed class MonetizationConfig
    {
        public string levelPlayAppKeyAndroid = "";
        public string rewardedAdUnitAndroid = "";
        public string interstitialAdUnitAndroid = "";
        /// <summary>Keep true until the closed test is done: LevelPlay test suite available, logs verbose.</summary>
        public bool adsTestMode = true;
        /// <summary>Use Google Play Billing on Android (false = the test store, e.g. for local QA builds).</summary>
        public bool realBillingOnAndroid = true;

        public bool HasLevelPlay => !string.IsNullOrEmpty(levelPlayAppKeyAndroid) && !string.IsNullOrEmpty(rewardedAdUnitAndroid);

        public static MonetizationConfig Load()
        {
            var cfg = new MonetizationConfig();
            var ta = Resources.Load<TextAsset>("OmnivexMonetization");
            if (ta != null) { try { JsonUtility.FromJsonOverwrite(ta.text, cfg); } catch (Exception ex) { Debug.LogWarning("[OMX] monetization config ignored: " + ex.Message); } }
            return cfg;
        }
    }

    /// <summary>Device build without ad keys: nothing ever fills, so every ad button stays disabled. Never shows a fake ad.</summary>
    public sealed class NoAdsProvider : IAdProvider
    {
        public string Name => "None (no ad keys configured)";
        public bool IsTestMode => false;
        public void SetConsent(bool personalized, bool childDirected) { }
        public void Initialize(Action<bool> done) => done?.Invoke(true);
        public bool IsReady(string placementId, AdFormat format) => false;
        public void Load(string placementId, AdFormat format) { }
        public void Show(string placementId, AdFormat format, Action<AdResult, bool, double> onClosed) => onClosed?.Invoke(AdResult.Unavailable, false, 0);
    }
}
