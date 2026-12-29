using System;
using System.Collections.Generic;
using NUnit.Framework;
using OMX.Core;
using UnityEngine;

namespace OMX.Tests
{
    /// <summary>The rules for ads and age, the same ones in all our games: age, then consent, then ads. Never loosen one of these without asking.</summary>
    public class AudienceTests
    {
        static readonly DateTime Today = new DateTime(2026, 12, 29);
        static readonly AgeBand[] Known = { AgeBand.Child, AgeBand.YoungTeen, AgeBand.Teen, AgeBand.Adult };

        sealed class Gate : IGameplayGate { public bool IsCriticalMoment => false; public bool IsOnline => true; }

        sealed class Rig
        {
            public readonly ManualClock Clock = new ManualClock { Now = 1000 };
            public readonly MockAdProvider Net = new MockAdProvider();
            public readonly ConsentGate Consent; public readonly AdManager Ads;
            public Rig(StubConsentPlatform p = null)
            {
                Ads = new AdManager(AdConfig.Default(), Net, Clock, new EntitlementStore(true), null, new Gate());
                Consent = new ConsentGate(p ?? new StubConsentPlatform()); Consent.OnResolved += d => Ads.Initialize(d);
            }
            /// <summary>Half an hour of asking for every ad there is.</summary>
            public void Nag()
            {
                for (int i = 0; i < 180; i++)
                {
                    Clock.Now += 10; Ads.NotifyGameplay();
                    foreach (var p in Ads.Config.placements) if (p.format == AdFormat.Rewarded) Ads.ShowRewarded(p.id, _ => { }); else Ads.TryShowInterstitial(p.id);
                }
            }
        }

        [Test] public void BirthdaysBecomeTheRightGroup()
        {
            Assert.AreEqual(12, Ages.AgeOn(2013, 12, 30, Today)); Assert.AreEqual(13, Ages.AgeOn(2013, 12, 29, Today), "birthday today");
            Assert.AreEqual(AgeBand.Child, Ages.BandFor(12)); Assert.AreEqual(AgeBand.YoungTeen, Ages.BandFor(13)); Assert.AreEqual(AgeBand.YoungTeen, Ages.BandFor(15));
            Assert.AreEqual(AgeBand.Teen, Ages.BandFor(16)); Assert.AreEqual(AgeBand.Teen, Ages.BandFor(17)); Assert.AreEqual(AgeBand.Adult, Ages.BandFor(18));
            Assert.AreEqual(-1, Ages.AgeOn(2015, 2, 29, Today), "not a leap year"); Assert.AreEqual(10, Ages.AgeOn(2016, 2, 29, Today));
            Assert.AreEqual(-1, Ages.AgeOn(2027, 1, 1, Today), "not born yet"); Assert.AreEqual(-1, Ages.AgeOn(1899, 1, 1, Today)); Assert.AreEqual(-1, Ages.AgeOn(26, 1, 1, Today)); Assert.AreEqual(-1, Ages.AgeOn(2010, 13, 1, Today));
        }

        [Test] public void OnlyTheGroupIsKeptAndItIsAskedAgainAfterAYear()
        {
            var s = new SettingsData(); Assert.AreEqual(AgeBand.Unknown, Ages.Get(s, Today));
            Ages.Set(s, AgeBand.Teen, Today);
            Assert.AreEqual(AgeBand.Teen, Ages.Get(s, Today.AddDays(364))); Assert.AreEqual(AgeBand.Unknown, Ages.Get(s, Today.AddDays(365)));
            Assert.AreEqual(AgeBand.Unknown, Ages.Get(s, Today.AddDays(-1)), "a clock set back asks again");
            s.ageBand = 77; Assert.AreEqual(AgeBand.Unknown, Ages.Get(s, Today), "nonsense counts as unknown");
            Assert.IsFalse(JsonUtility.ToJson(s).ToLowerInvariant().Contains("birth"));
        }

        [Test] public void ChildrenGetNoRewardAdsNoShopAndNoQuestions()
        {
            var c = Audience.For(AgeBand.Child);
            Assert.IsTrue(c.Ads); Assert.AreEqual(0, c.RewardAds); Assert.AreEqual(AdTreatment.Child, c.Treatment); Assert.AreEqual("G", c.MaxRating);
            Assert.IsFalse(c.Shop); Assert.IsFalse(c.AsksConsent); Assert.IsFalse(c.MayPersonalize);
            var u = Audience.For(AgeBand.Unknown);
            Assert.IsFalse(u.Ads); Assert.AreEqual(0, u.RewardAds); Assert.IsFalse(u.Shop); Assert.IsFalse(u.AsksConsent);
            foreach (var b in new[] { AgeBand.YoungTeen, AgeBand.Teen, AgeBand.Adult }) { var a = Audience.For(b); Assert.Greater(a.RewardAds, 0); Assert.AreEqual("PG", a.MaxRating); Assert.IsTrue(a.Shop); Assert.AreEqual(b == AgeBand.Adult, a.MayPersonalize); }
        }

        [Test] public void TheStoreSignalOnlyTakesAway()
        {
            foreach (var typed in Known) foreach (var signal in Known)
            {
                var a = Audience.For(typed, signal);
                if (signal < typed) { Assert.IsFalse(a.Ads, typed + "/" + signal); Assert.AreEqual(0, a.RewardAds); Assert.AreEqual(signal, a.Band); }
                else { var plain = Audience.For(typed); Assert.AreEqual(plain.Ads, a.Ads); Assert.AreEqual(plain.RewardAds, a.RewardAds); Assert.AreEqual(typed, a.Band); Assert.AreEqual(plain.Treatment, a.Treatment); }
            }
            Assert.IsFalse(Audience.For(AgeBand.Unknown, AgeBand.Adult).Ads, "a signal never replaces the question");
        }

        [Test] public void NothingIsRequestedBeforeAgeAndConsent()
        {
            var r = new Rig(); r.Nag(); Assert.IsFalse(r.Net.Started, "nobody has answered anything");
            r.Consent.Resolve(Audience.For(AgeBand.Unknown), true, true); r.Nag(); Assert.IsFalse(r.Net.Started); Assert.AreEqual(0, r.Net.Requests.Count);
            foreach (var band in new[] { AgeBand.Teen, AgeBand.Adult })
            {
                var x = new Rig(new StubConsentPlatform { Ump = new UmpResult() }); x.Consent.Resolve(Audience.For(band), true, true); x.Nag();
                Assert.IsFalse(x.Net.Started, "consent failed: no ads"); Assert.AreEqual(0, x.Net.Requests.Count); Assert.AreEqual(0, x.Net.ShowCount);
            }
            foreach (var typed in Known) foreach (var signal in Known) if (signal < typed)
            {
                var y = new Rig(); y.Consent.Resolve(Audience.For(typed, signal), true, true); y.Nag(); Assert.IsFalse(y.Net.Started, typed + "/" + signal);
            }
        }

        [Test] public void TheNetworkKnowsTheAgeBeforeTheFirstRequest()
        {
            foreach (var band in Known)
            {
                var r = new Rig(); r.Consent.Resolve(Audience.For(band), true, true);
                Assert.IsTrue(r.Net.Started); Assert.AreEqual(Audience.For(band).Treatment, r.Net.Privacy.Audience.Treatment); Assert.AreEqual(band == AgeBand.Adult, r.Net.Privacy.PersonalizedAds);
            }
        }

        [Test] public void NoRewardAdIsEverRequestedForAChild()
        {
            var r = new Rig(); r.Consent.Resolve(Audience.For(AgeBand.Child), true, true); r.Nag();
            foreach (var id in r.Net.Requests) Assert.IsTrue(id.StartsWith("int_"), id);
            Assert.Greater(r.Net.ShowCount, 0, "breaks between runs may hold an ad rated G");
            Assert.IsFalse(r.Ads.CanShow(Placements.SecondChance, out var why)); Assert.AreEqual("no reward ads for this player", why);
        }

        [Test] public void AWithdrawnConsentStopsEverything()
        {
            var p = new StubConsentPlatform(); var r = new Rig(p); var grown = Audience.For(AgeBand.Adult); r.Consent.Resolve(grown, true, true);
            Assert.IsTrue(r.Ads.CanShow(Placements.DoubleEssence, out _));
            p.Ump = new UmpResult(); r.Consent.Resolve(grown, true, true); int asked = r.Net.Requests.Count, shown = r.Net.ShowCount; r.Nag();
            Assert.AreEqual(asked, r.Net.Requests.Count); Assert.AreEqual(shown, r.Net.ShowCount);
        }

        [Test] public void RewardAdsHaveOneLimitForTheWholeSession()
        {
            var r = new Rig(); r.Consent.Resolve(Audience.For(AgeBand.Adult), true, true); int got = 0;
            for (int i = 0; i < 400; i++) { r.Clock.Now += 60; foreach (var p in r.Ads.Config.placements) if (p.format == AdFormat.Rewarded) r.Ads.ShowRewarded(p.id, _ => got++); }
            Assert.AreEqual(Audience.MaxRewardAds, got);
        }

        [Test] public void NewPlayersPlayFirst()
        {
            var s = new SaveData(); Assert.IsFalse(FirstAds.AskAge(s, Today)); Assert.IsFalse(FirstAds.Open(s));
            s.runs = 1; s.playSeconds = 60; Assert.IsFalse(FirstAds.AskAge(s, Today), "one short run is not enough");
            s.playSeconds = 200; Assert.IsTrue(FirstAds.AskAge(s, Today)); Assert.IsFalse(FirstAds.Open(s), "the question comes before the first ad");
            s.runs = 2; Assert.IsFalse(FirstAds.Open(s)); s.playSeconds = 250; Assert.IsTrue(FirstAds.Open(s));
            Ages.Set(s.settings, AgeBand.Adult, Today); Assert.IsFalse(FirstAds.AskAge(s, Today)); Assert.IsTrue(FirstAds.AskAge(s, Today.AddYears(1).AddDays(1)));

            var r = new Rig(); r.Ads.Hooked = () => false; r.Consent.Resolve(Audience.For(AgeBand.Adult), true, true);
            Assert.IsFalse(r.Ads.CanShow(Placements.AfterRun, out var why)); Assert.AreEqual("new player", why);
            Assert.IsTrue(r.Ads.CanShow(Placements.SecondChance, out _), "a video somebody asks for is always fine");
            r.Ads.Hooked = () => true; Assert.IsTrue(r.Ads.CanShow(Placements.AfterRun, out _));
        }

        [Test] public void EveryBreakMayHoldAnAdButNeverTwoInARow()
        {
            var r = new Rig(); r.Consent.Resolve(Audience.For(AgeBand.Adult), true, true); int shown = 0;
            for (int run = 0; run < 10; run++) { r.Clock.Now += 240; r.Ads.NotifyGameplay(); if (r.Ads.TryShowInterstitial(Placements.AfterRun)) shown++; }
            Assert.AreEqual(10, shown, "four-minute runs: an ad after each");
            r.Clock.Now += 40; r.Ads.NotifyGameplay(); Assert.IsFalse(r.Ads.TryShowInterstitial(Placements.StageComplete), "less than 90 s after the last one");
        }

        [Test] public void AWorldPaysAnEggTheFirstTime()
        {
            var s = new SaveData(); var a = WorldPrize.Give(s, 2, true); Assert.AreEqual(1, a.eggs); Assert.AreEqual(1, s.eggs); Assert.AreEqual(WorldPrize.Essence(2), s.essence);
            var b = WorldPrize.Give(s, 2, false); Assert.AreEqual(0, b.eggs); Assert.AreEqual(1, s.eggs); Assert.AreEqual(2 * WorldPrize.Essence(2), s.essence);
        }
    }
}
