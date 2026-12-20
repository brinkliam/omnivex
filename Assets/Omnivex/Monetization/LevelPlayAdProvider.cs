#if OMX_LEVELPLAY
using System;
using OMX.Core;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace OMX.Game.Monetization
{
    /// <summary>
    /// Real ads through Unity LevelPlay (rewarded + interstitial), behind the same IAdProvider the mock implements.
    /// The AdManager owns pacing, caps, consent gating and duplicate-callback defence; this class only talks to the SDK.
    /// </summary>
    public sealed class LevelPlayAdProvider : IAdProvider
    {
        readonly MonetizationConfig _cfg;
        LevelPlayRewardedAd _rewarded;
        LevelPlayInterstitialAd _interstitial;
        Action<AdResult, bool, double> _pending;
        bool _earned;
        double _revenue;

        public LevelPlayAdProvider(MonetizationConfig cfg) { _cfg = cfg; }

        public string Name => "LevelPlay" + (_cfg.adsTestMode ? " (test mode)" : "");
        public bool IsTestMode => _cfg.adsTestMode;

        public void SetConsent(bool personalized, bool childDirected)
        {
            LevelPlay.SetConsent(personalized);                                  // GDPR
            LevelPlay.SetMetaData("do_not_sell", personalized ? "false" : "true"); // US state privacy laws
            LevelPlay.SetMetaData("is_child_directed", childDirected ? "true" : "false");
            LevelPlay.SetMetaData("is_deviceid_optout", childDirected ? "true" : "false");
        }

        public void Initialize(Action<bool> done)
        {
            bool finished = false;
            void Finish(bool ok) { if (finished) return; finished = true; done?.Invoke(ok); }
            LevelPlay.OnInitSuccess += _ =>
            {
                _rewarded = new LevelPlayRewardedAd(_cfg.rewardedAdUnitAndroid);
                _rewarded.OnAdRewarded += (_, __) => _earned = true;
                _rewarded.OnAdClosed += _ => Close(AdResult.Completed);
                _rewarded.OnAdDisplayFailed += (_, __) => Close(AdResult.Failed);
                _rewarded.OnAdImpressionDataReady += d => { if (d?.Revenue != null) _revenue = d.Revenue.Value; };
                _rewarded.OnAdLoadFailed += _ => Retry(() => _rewarded.LoadAd());
                if (!string.IsNullOrEmpty(_cfg.interstitialAdUnitAndroid))
                {
                    _interstitial = new LevelPlayInterstitialAd(_cfg.interstitialAdUnitAndroid);
                    _interstitial.OnAdClosed += _ => Close(AdResult.Completed);
                    _interstitial.OnAdDisplayFailed += (_, __) => Close(AdResult.Failed);
                    _interstitial.OnAdImpressionDataReady += d => { if (d?.Revenue != null) _revenue = d.Revenue.Value; };
                    _interstitial.OnAdLoadFailed += _ => Retry(() => _interstitial.LoadAd());
                }
                Finish(true);
            };
            LevelPlay.OnInitFailed += e => { Debug.LogWarning("[OMX] LevelPlay init failed: " + e?.ErrorMessage); Finish(false); };
            if (_cfg.adsTestMode) { LevelPlay.SetMetaData("is_test_suite", "enable"); LevelPlay.SetAdaptersDebug(true); }
            LevelPlay.Init(_cfg.levelPlayAppKeyAndroid);
        }

        public bool IsReady(string placementId, AdFormat format) =>
            format == AdFormat.Rewarded ? _rewarded != null && _rewarded.IsAdReady() : _interstitial != null && _interstitial.IsAdReady();

        public void Load(string placementId, AdFormat format)
        {
            if (format == AdFormat.Rewarded) { if (_rewarded != null && !_rewarded.IsAdReady()) _rewarded.LoadAd(); }
            else if (_interstitial != null && !_interstitial.IsAdReady()) _interstitial.LoadAd();
        }

        public void Show(string placementId, AdFormat format, Action<AdResult, bool, double> onClosed)
        {
            if (!IsReady(placementId, format)) { onClosed?.Invoke(AdResult.Unavailable, false, 0); return; }
            _pending = onClosed; _earned = false; _revenue = 0; _showing = format;
            // the placement name shows up in LevelPlay reporting; capping/pacing are ours, so it needs no dashboard setup
            if (format == AdFormat.Rewarded) _rewarded.ShowAd(placementId);
            else _interstitial.ShowAd(placementId);
        }

        void Close(AdResult r)
        {
            var cb = _pending; _pending = null;
            if (cb == null) return;
            cb(r == AdResult.Completed && _showing == AdFormat.Rewarded && !_earned ? AdResult.Skipped : r, _earned, _revenue);
        }

        AdFormat _showing;

        static void Retry(Action a)
        {
            // simple back-off: LevelPlay waterfall refreshes itself, so one delayed reload is enough
            var go = new GameObject("[OMX] ad reload"); UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<DelayedCall>().Run(30f, () => { a(); UnityEngine.Object.Destroy(go); });
        }

        sealed class DelayedCall : MonoBehaviour
        {
            float _t; Action _a;
            public void Run(float t, Action a) { _t = t; _a = a; }
            void Update() { if ((_t -= Time.unscaledDeltaTime) <= 0 && _a != null) { var a = _a; _a = null; a(); } }
        }
    }
}
#endif
