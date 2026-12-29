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

        public void SetPrivacy(ConsentDecision d)
        {
            bool child = d.Audience.Treatment == AdTreatment.Child, young = child || d.Audience.Treatment == AdTreatment.UnderConsentAge;
            LevelPlay.SetConsent(d.PersonalizedAds);                                      // GDPR
            LevelPlay.SetMetaData("do_not_sell", d.PersonalizedAds ? "false" : "true");   // US state privacy laws
            LevelPlay.SetMetaData("is_child_directed", child ? "true" : "false");
            LevelPlay.SetMetaData("is_deviceid_optout", young ? "true" : "false");
            // passed on to AdMob; check these names against its adapter guide when the package goes in
            LevelPlay.SetMetaData("AdMob_TFCD", child ? "true" : "false");
            LevelPlay.SetMetaData("AdMob_TFUA", d.Audience.Treatment == AdTreatment.UnderConsentAge ? "true" : "false");
            LevelPlay.SetMetaData("AdMob_MaxContentRating", "MAX_AD_CONTENT_RATING_" + d.Audience.MaxRating);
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
            // menus ask again every half second while they wait: one request at a time is enough
            if (format == AdFormat.Rewarded) { if (_rewarded != null && !_rewarded.IsAdReady() && Time.realtimeSinceStartup - _askedR > 10) { _askedR = Time.realtimeSinceStartup; _rewarded.LoadAd(); } }
            else if (_interstitial != null && !_interstitial.IsAdReady() && Time.realtimeSinceStartup - _askedI > 10) { _askedI = Time.realtimeSinceStartup; _interstitial.LoadAd(); }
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
        float _askedR = -99, _askedI = -99;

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
