using System;
using System.Collections.Generic;
using NUnit.Framework;
using OMX.Core;

namespace OMX.Tests
{
    /// <summary>Chains and feasts, player levels, eggs, the album, hunts and the numbers on screen.</summary>
    public class CollectionTests
    {
        // ---------------------------------------------------------------- chains and feasts

        [Test] public void AFeastComesAfterAboutAMinuteOfSteadyEating()
        {
            var f = new FeastMeter(); float t = 0; bool on = false;
            while (t < 300 && !on) { t += 0.55f; f.Tick(0.55f); on = f.Bite(0.35f, false); }
            Assert.IsTrue(on, "steady eating must lead to a feast"); Assert.That(t, Is.InRange(20f, 60f), "first feast after " + t + " s");
            Assert.IsTrue(f.Feasting); Assert.AreEqual(1, f.Feasts);
        }

        [Test] public void AFeastCannotGoOnForever()
        {
            var f = new FeastMeter(); f.Fill(1); float t = 0; while (f.Feasting && t < 60) { f.Bite(0.8f, false); f.Tick(0.1f); t += 0.1f; }
            Assert.LessOrEqual(t, FeastMeter.LongestFeast + 0.2f);
        }

        [Test] public void AChainBreaksWithoutFoodAndKeepsItsRecord()
        {
            var f = new FeastMeter(); for (int i = 0; i < 12; i++) { f.Tick(0.4f); f.Bite(0.3f, false); }
            Assert.AreEqual(12, f.Combo); Assert.AreEqual(FeastMeter.Ended.Chain, f.Tick(5)); Assert.AreEqual(0, f.Combo); Assert.AreEqual(12, f.Best);
        }

        [Test] public void DropletsKeepAChainAliveButDoNotCount()
        {
            var f = new FeastMeter(); f.Bite(0.3f, false); for (int i = 0; i < 20; i++) { f.Tick(1); f.Bite(0.1f, true); } Assert.AreEqual(1, f.Combo);
        }

        // ---------------------------------------------------------------- numbers on screen

        [Test] public void YouAlwaysGetLongerWhenYouGrow()
        {
            for (int stage = 1; stage <= 5; stage++) { double last = 0; for (float r = 0.5f; r < 5; r += 0.05f) { double m = Fmt.Metres(stage, r); Assert.GreaterOrEqual(m, last); last = m; } }
            for (int stage = 1; stage < 5; stage++) Assert.Less(Fmt.Metres(stage, 3f), Fmt.Metres(stage + 1, 2.4f), "a new world must never make you smaller (stage " + stage + ")");
        }

        [Test] public void LengthsPickAReadableUnit()
        {
            Assert.AreEqual("0.20 mm", Fmt.Length(0.0002)); Assert.AreEqual("3.10 cm", Fmt.Length(0.031)); Assert.AreEqual("27.5 m", Fmt.Length(27.5)); Assert.AreEqual("1,240 km", Fmt.Length(1240000)); Assert.AreEqual("1.40 million km", Fmt.Length(1.4e9));
        }

        // ---------------------------------------------------------------- level, eggs, album

        [Test] public void TheFirstRunOrTwoBringAnEgg()
        {
            var s = new SaveData(); int runs = 0; while (s.eggs == 0 && runs < 9) { runs++; PlayerLevel.Add(s, PlayerLevel.ForRun(180, 4, 0, 0, 36, 150)); }
            Assert.LessOrEqual(runs, 2, "the first egg must not take long"); Assert.AreEqual(2, s.level);
        }

        [Test] public void EveryLevelIsOneEggAndNothingGetsLost()
        {
            var s = new SaveData(); int up = PlayerLevel.Add(s, 5000); Assert.AreEqual(up, s.eggs); Assert.AreEqual(1 + up, s.level); int sum = s.xp; for (int l = 1; l < s.level; l++) sum += PlayerLevel.Need(l); Assert.AreEqual(5000, sum); Assert.Less(s.xp, PlayerLevel.Need(s.level));
        }

        [Test] public void EggOddsAreTheOnesOnScreen()
        {
            Assert.AreEqual(100, Eggs.HatPct + Eggs.ShardPct + Eggs.EssencePct); Assert.AreEqual(100, Eggs.HatOdds[0] + Eggs.HatOdds[1] + Eggs.HatOdds[2]);
            var r = new Rng(5); int n = 6000, legend = 0, rare = 0;
            for (int i = 0; i < n; i++) { var s = new SaveData { eggs = 1, eggsSinceHat = 2 }; var e = Eggs.Open(s, r); Assert.AreEqual(EggPrize.Hat, e.Kind); if (e.Rarity == Rarity.Legendary) legend++; if (e.Rarity == Rarity.Rare) rare++; }
            Assert.That(legend * 100f / n, Is.EqualTo(Eggs.HatOdds[2]).Within(1.5f)); Assert.That(rare * 100f / n, Is.EqualTo(Eggs.HatOdds[1]).Within(2.5f));
        }

        [Test] public void EveryThirdEggHoldsAHatUntilYouOwnThemAll()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var s = new SaveData { eggs = 400 }; var r = new Rng(seed); int dry = 0, opened = 0;
                while (s.hats.Count < Hats.All.Count) { var e = Eggs.Open(s, r); opened++; dry = e.Kind == EggPrize.Hat ? 0 : dry + 1; Assert.Less(dry, Eggs.SureHatEvery); Assert.Less(opened, 400); }
                Assert.AreEqual(Hats.All.Count, new HashSet<string>(s.hats).Count, "no hat twice"); for (int i = 0; i < 20; i++) Assert.AreNotEqual(EggPrize.Hat, Eggs.Open(s, r).Kind);
            }
        }

        [Test] public void AlbumStarsPayOnceAndTenOfThemBringAnEgg()
        {
            var s = new SaveData(); Assert.AreEqual(1, Album.Eat(s, "car")); long e = s.essence; Assert.AreEqual(Album.StarPay[0], e); Assert.AreEqual(0, Album.Eat(s, "car")); Assert.AreEqual(e, s.essence);
            for (int i = 0; i < 8; i++) Album.Eat(s, "x" + i); Assert.AreEqual(9, Album.TotalStars(s)); Assert.AreEqual(0, s.eggs); Album.Eat(s, "y"); Assert.AreEqual(1, s.eggs);
            Album.Eat(s, "y", 300); Assert.AreEqual(12, Album.TotalStars(s)); Assert.AreEqual(1, s.eggs); for (int i = 0; i < 8; i++) Album.Eat(s, "z" + i); Assert.AreEqual(2, s.eggs);
        }

        // ---------------------------------------------------------------- hunts

        [Test] public void HuntsAskForThingsThatAreThere()
        {
            var around = new List<(string id, string name, int count)> { ("car", "cars", 5), ("cow", "cows", 1) }; var r = new Rng(3);
            for (int n = 0; n < 60; n++)
            {
                var h = Hunt.Next(n, 2, around, r); Assert.Greater(h.Need, 0); Assert.Greater(h.Pay, 0); Assert.Less(h.Pay, 20, "small change, not the main income"); Assert.IsFalse(h.Line.Contains("{")); if (h.Goal == Hunt.What.Kind) Assert.AreEqual("car", h.Kind, "one cow is not enough for an order of cows");
            }
        }

        [Test] public void AHuntIsDoneOnce()
        {
            var h = new Hunt { Goal = Hunt.What.Kind, Kind = "car", Need = 2, Text = "Eat {0} cars" }; Assert.IsFalse(h.Ate("cow")); Assert.IsFalse(h.Ate("car")); Assert.IsTrue(h.Ate("car")); Assert.IsFalse(h.Ate("car")); Assert.IsTrue(h.Done);
        }

        // ---------------------------------------------------------------- ads stay a choice

        [Test] public void EveryRewardSaysWhatItGives()
        {
            foreach (var p in AdConfig.Default().placements) { if (p.format != AdFormat.Rewarded) continue; Assert.IsNotEmpty(p.rewardId); Assert.AreNotEqual(p.rewardId, Rewards.Describe(p.rewardId), p.id + " has no plain description"); Assert.Greater(p.maxPerDay, 0, p.id + " needs a daily limit"); }
            Assert.IsNotNull(AdConfig.Default().Get(Placements.TakeTwo)); Assert.AreEqual(1, AdConfig.Default().Get(Placements.BonusEgg).maxPerDay);
        }
    }
}
