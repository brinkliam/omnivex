using System;
using System.Collections.Generic;

namespace OMX.Core
{
    public sealed class RewardGrant
    {
        public string token;
        public string rewardId;
        public string placementId;
    }

    /// <summary>
    /// The single gateway for every advertisement in the game. Enforces cooldowns, frequency caps, critical-moment
    /// protection, ad-free entitlements and exactly-once reward delivery. Gameplay never talks to an SDK directly.
    /// </summary>
    public sealed class AdManager
    {
        readonly AdConfig _config;
        readonly IAdProvider _provider;
        readonly IClock _clock;
        readonly EntitlementStore _entitlements;
        readonly AnalyticsService _analytics;
        readonly IGameplayGate _gate;

        readonly Dictionary<string, double> _lastShown = new Dictionary<string, double>();
        readonly Dictionary<string, int> _sessionCount = new Dictionary<string, int>();
        readonly Dictionary<string, int> _dayCount = new Dictionary<string, int>();
        readonly HashSet<string> _consumedTokens = new HashSet<string>();
        string _dayKey = "";
        double _lastInterstitial = double.NegativeInfinity;
        double _lastRewarded = double.NegativeInfinity;
        public double RewardedToInterstitialGapSeconds = 90;
        int _interstitialsThisSession;
        bool _gameplaySinceInterstitial = true;
        bool _inFlight;
        int _tokenSeq;
        // a provider that never calls back must not block ads forever
        public double TimeoutSeconds = 30;
        public double ResumeGraceSeconds = 5;
        double _deadline;
        double _pausedAt = double.NaN;
        string _pendingPlacement;
        Action _timeoutResolve;
        /// <summary>Raised when a pending ad is abandoned by the timeout (UI closes any overlay it opened).</summary>
        public event Action<string> OnTimedOut;
        public bool Busy => _inFlight;
        /// <summary>The one reason that passes by itself: the next ad is still on its way.</summary>
        public const string NotReady = "no ad ready";
        public ConsentDecision Privacy { get; private set; } = new ConsentDecision();
        /// <summary>Whether this player is past the first, ad-free stretch of the game (see FirstAds).</summary>
        public Func<bool> Hooked = () => true;
        int _rewardedThisSession;
        public bool Initialized { get; private set; }
        public string ProviderName => _provider.Name;
        public bool IsTestMode => _provider.IsTestMode;
        public AdConfig Config => _config;

        public event Action<RewardGrant> OnRewardGranted;

        public AdManager(AdConfig config, IAdProvider provider, IClock clock, EntitlementStore entitlements, AnalyticsService analytics, IGameplayGate gate)
        {
            _config = config; _provider = provider; _clock = clock; _entitlements = entitlements; _analytics = analytics; _gate = gate;
        }

        /// <summary>
        /// Only called once age and consent are known (see ConsentGate). Before that the manager reports "ads not initialised". The network is
        /// told about the player's age before it starts, and it does not start at all when this player gets no ads.
        /// </summary>
        public void Initialize(ConsentDecision consent, Action<bool> done = null)
        {
            Privacy = consent;
            if (!consent.AdsAllowed) { done?.Invoke(false); return; }
            _provider.SetPrivacy(consent);
            if (Initialized) { Preload(); done?.Invoke(true); return; }
            _provider.Initialize(ok => { Initialized = ok; if (ok) Preload(); done?.Invoke(ok); });
        }

        void Preload() { foreach (var p in _config.placements) if (p.enabled) Request(p); }

        /// <summary>The only way to the network: a player who gets no reward ads doesn't have any requested either.</summary>
        void Request(PlacementConfig p)
        {
            if (!Initialized || !Privacy.AdsAllowed) return;
            if (p.format == AdFormat.Rewarded ? Privacy.Audience.RewardAds <= 0 : _entitlements != null && _entitlements.Has(Products.RemoveAds)) return;
            _provider.Load(p.id, p.format);
        }

        /// <summary>Call every frame (real time). Resolves an ad whose provider never called back as a failure.</summary>
        public void Tick()
        {
            if (!_inFlight || _timeoutResolve == null || !double.IsNaN(_pausedAt) || _clock.Now < _deadline) return;
            var resolve = _timeoutResolve;
            _timeoutResolve = null;
            _analytics?.Track("ad_timeout", ("placement", _pendingPlacement ?? ""));
            OnTimedOut?.Invoke(_pendingPlacement);
            resolve();
        }

        /// <summary>
        /// The app lost focus or was paused. A real full-screen ad usually pauses the game, so pausing is not a failure;
        /// on resume the SDK gets a short grace period to deliver its callback before the request is abandoned.
        /// </summary>
        public void AppPaused(bool paused)
        {
            if (!_inFlight || _timeoutResolve == null) return;
            if (paused) { if (double.IsNaN(_pausedAt)) _pausedAt = _clock.Now; return; }
            if (double.IsNaN(_pausedAt)) return;
            // time spent paused doesn't count; afterwards the SDK still gets at least a short grace period
            _deadline = Math.Max(_deadline + (_clock.Now - _pausedAt), _clock.Now + ResumeGraceSeconds);
            _pausedAt = double.NaN;
        }

        void Arm(string placementId, Action resolveAsFailed)
        {
            _pausedAt = double.NaN;
            _pendingPlacement = placementId;
            _deadline = _clock.Now + TimeoutSeconds;
            _timeoutResolve = resolveAsFailed;
        }

        /// <summary>Call when the player does something meaningful; prevents back-to-back interstitials.</summary>
        public void NotifyGameplay() => _gameplaySinceInterstitial = true;

        void RollDay()
        {
            string key = _clock.UtcNow.ToString("yyyy-MM-dd");
            if (key != _dayKey) { _dayKey = key; _dayCount.Clear(); }
        }

        int Count(Dictionary<string, int> d, string id) => d.TryGetValue(id, out var n) ? n : 0;

        public bool CanShow(string placementId, out string reason)
        {
            RollDay();
            reason = "";
            var p = _config.Get(placementId);
            if (p == null) { reason = "unknown placement"; return false; }
            if (!_config.adsEnabled || !p.enabled) { reason = "disabled"; return false; }
            if (!Initialized) { reason = "ads not initialised"; return false; }
            if (!Privacy.AdsAllowed) { reason = "no ads for this player"; return false; }
            if (p.format == AdFormat.Rewarded && Privacy.Audience.RewardAds <= 0) { reason = "no reward ads for this player"; return false; }
            if (_inFlight) { reason = "another ad is showing"; return false; }
            if (_gate != null && !_gate.IsOnline) { reason = "offline"; return false; }
            if (_lastShown.TryGetValue(placementId, out var last) && _clock.Now - last < p.cooldownSeconds) { reason = "cooling down"; return false; }
            if (p.maxPerSession > 0 && Count(_sessionCount, placementId) >= p.maxPerSession) { reason = "session limit"; return false; }
            if (p.maxPerDay > 0 && Count(_dayCount, placementId) >= p.maxPerDay) { reason = "daily limit"; return false; }

            if (p.format == AdFormat.Rewarded && _rewardedThisSession >= Privacy.Audience.RewardAds) { reason = "session limit"; return false; }
            if (p.format == AdFormat.Interstitial)
            {
                if (Hooked != null && !Hooked()) { reason = "new player"; return false; }
                if (_entitlements != null && _entitlements.Has(Products.RemoveAds)) { reason = "ad-free"; return false; }
                if (_gate != null && _gate.IsCriticalMoment) { reason = "critical moment"; return false; }
                if (_clock.Now < _config.interstitialMinSessionSeconds) { reason = "too early in session"; return false; }
                if (_clock.Now - _lastInterstitial < _config.interstitialGlobalCooldownSeconds) { reason = "interstitial cooldown"; return false; }
                if (_config.interstitialMaxPerSession > 0 && _interstitialsThisSession >= _config.interstitialMaxPerSession) { reason = "interstitial session cap"; return false; }
                if (!_gameplaySinceInterstitial) { reason = "no consecutive interstitials"; return false; }
                if (_clock.Now - _lastRewarded < RewardedToInterstitialGapSeconds) { reason = "just watched a rewarded ad"; return false; }
            }

            if (!_provider.IsReady(placementId, p.format))
            {
                Request(p);
                reason = NotReady;
                return false;
            }
            return true;
        }

        /// <summary>Offer a voluntary rewarded ad. The reward callback fires at most once, only on verified completion.</summary>
        public void ShowRewarded(string placementId, Action<RewardGrant> onReward, Action<AdResult, string> onFinished = null)
        {
            var p = _config.Get(placementId);
            _analytics?.Track("ad_rewarded_offer_accepted", ("placement", placementId));
            if (p == null || p.format != AdFormat.Rewarded || !CanShow(placementId, out var reason))
            {
                string why = p == null ? "unknown placement" : (p.format != AdFormat.Rewarded ? "not a rewarded placement" : ReasonFor(placementId));
                _analytics?.Track("ad_unavailable", ("placement", placementId), ("reason", why));
                onFinished?.Invoke(why == "offline" || why == NotReady ? AdResult.Unavailable : AdResult.Blocked, why);
                return;
            }
            string token = $"{placementId}#{++_tokenSeq}";
            bool closed = false;
            _inFlight = true;
            _analytics?.Track("ad_rewarded_start", ("placement", placementId));
            Action<AdResult, bool, double> cb = null;
            cb = (result, earned, revenueUsd) =>
            {
                if (closed) { _analytics?.Track("ad_duplicate_callback", ("placement", placementId)); return; }
                closed = true;
                _inFlight = false;
                _timeoutResolve = null;
                MarkShown(placementId);
                _lastRewarded = _clock.Now; _rewardedThisSession++;
                if (result == AdResult.Completed && earned && _consumedTokens.Add(token))
                {
                    _analytics?.Track("ad_rewarded_complete", ("placement", placementId), ("reward", p.rewardId));
                    _analytics?.TrackRevenue(placementId, revenueUsd > 0 ? revenueUsd : p.estimatedEcpmUsd / 1000.0);
                    var grant = new RewardGrant { token = token, rewardId = p.rewardId, placementId = placementId };
                    onReward?.Invoke(grant);
                    OnRewardGranted?.Invoke(grant);
                }
                else
                {
                    _analytics?.Track(result == AdResult.Skipped ? "ad_rewarded_skipped" : "ad_rewarded_failed", ("placement", placementId));
                }
                onFinished?.Invoke(result, result == AdResult.Completed ? "" : result.ToString());
                Request(p);
            };
            Arm(placementId, () => cb(AdResult.Failed, false, 0));
            _provider.Show(placementId, AdFormat.Rewarded, cb);
        }

        string ReasonFor(string placementId) { CanShow(placementId, out var r); return r; }

        /// <summary>Try to show an interstitial at a natural break. Returns false (and does nothing) if any rule says no.</summary>
        public bool TryShowInterstitial(string placementId, Action<AdResult> onFinished = null)
        {
            var p = _config.Get(placementId);
            if (p == null || p.format != AdFormat.Interstitial) return false;
            if (!CanShow(placementId, out var reason))
            {
                _analytics?.Track("ad_interstitial_skipped", ("placement", placementId), ("reason", reason));
                return false;
            }
            bool closed = false;
            _inFlight = true;
            Action<AdResult, bool, double> cb = null;
            cb = (result, _, revenueUsd) =>
            {
                if (closed) return;
                closed = true;
                _inFlight = false;
                _timeoutResolve = null;
                MarkShown(placementId);
                _lastInterstitial = _clock.Now;
                _interstitialsThisSession++;
                _gameplaySinceInterstitial = false;
                if (result == AdResult.Completed || result == AdResult.Skipped)
                {
                    _analytics?.Track("ad_interstitial_impression", ("placement", placementId));
                    _analytics?.TrackRevenue(placementId, revenueUsd > 0 ? revenueUsd : p.estimatedEcpmUsd / 1000.0);
                }
                onFinished?.Invoke(result);
                Request(p);
            };
            Arm(placementId, () => cb(AdResult.Failed, false, 0));
            _provider.Show(placementId, AdFormat.Interstitial, cb);
            return true;
        }

        void MarkShown(string id)
        {
            RollDay();
            _lastShown[id] = _clock.Now;
            _sessionCount[id] = Count(_sessionCount, id) + 1;
            _dayCount[id] = Count(_dayCount, id) + 1;
        }
    }
}
