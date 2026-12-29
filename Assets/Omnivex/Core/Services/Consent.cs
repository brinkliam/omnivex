using System;

namespace OMX.Core
{
    /// <summary>What the player, their age and the platform allow. The default allows nothing.</summary>
    public sealed class ConsentDecision
    {
        public Audience Audience = Audience.For(AgeBand.Unknown);
        public bool Analytics;
        public bool PersonalizedAds;     // false = non-personalized (contextual) ads only
        public bool CanRequestAds;       // consent is settled; a consent error leaves this false, and then there are no ads
        public bool AttAuthorized;       // iOS App Tracking Transparency result (always false off iOS)
        public bool AdsAllowed => CanRequestAds && Audience.Ads;
    }

    /// <summary>Answer of Google's consent form (UMP).</summary>
    public struct UmpResult { public bool CanRequestAds, MayPersonalize; }

    /// <summary>
    /// Platform consent hooks. The store version plugs Google UMP (GDPR, US states) and Apple ATT in here; both are only ever
    /// asked for players old enough to agree. The stub says "nothing required here", so the in-game choice decides.
    /// </summary>
    public interface IConsentPlatform
    {
        string Name { get; }
        void RequestUmp(Action<UmpResult> done);
        /// <summary>Apple ATT prompt. Calls back with whether tracking was authorized (false when not iOS).</summary>
        void RequestAtt(Action<bool> done);
    }

    public sealed class StubConsentPlatform : IConsentPlatform
    {
        public string Name => "Stub (no UMP/ATT SDK yet)";
        public UmpResult Ump = new UmpResult { CanRequestAds = true, MayPersonalize = true };   // tests can simulate a refusal or an error
        public bool AttAnswer; public int Asked { get; private set; }
        public void RequestUmp(Action<UmpResult> done) { Asked++; done(Ump); }
        public void RequestAtt(Action<bool> done) => done(AttAnswer);
    }

    /// <summary>
    /// The order that never changes: age, then consent, then the ad network is told both, and only then the first request. Until this
    /// gate resolves, the ad SDK stays off and nothing is recorded. It always takes the most private of all answers.
    /// </summary>
    public sealed class ConsentGate
    {
        readonly IConsentPlatform _platform;
        public bool Resolved { get; private set; }
        public ConsentDecision Decision { get; private set; } = new ConsentDecision();
        public event Action<ConsentDecision> OnResolved;
        public string PlatformName => _platform.Name;

        public ConsentGate(IConsentPlatform platform) { _platform = platform; }

        public void Resolve(Audience who, bool analyticsChoice, bool personalizedChoice)
        {
            if (who.Band == AgeBand.Unknown) return;                                                      // age first, always
            if (!who.AsksConsent) { Finish(new ConsentDecision { Audience = who, CanRequestAds = true }); return; }   // too young to agree to anything: the private option
            _platform.RequestUmp(ump => _platform.RequestAtt(att => Finish(new ConsentDecision
            {
                Audience = who, Analytics = analyticsChoice, AttAuthorized = att, CanRequestAds = ump.CanRequestAds,
                PersonalizedAds = personalizedChoice && who.MayPersonalize && ump.MayPersonalize,
            })));
        }

        void Finish(ConsentDecision d) { Decision = d; Resolved = true; OnResolved?.Invoke(d); }
    }
}
