using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OMX.Core;

namespace OMX.Tests
{
    public class ProgressionTests
    {
        static readonly DateTime Day = new DateTime(2027, 3, 10, 12, 0, 0, DateTimeKind.Utc);

        [Test] public void LabIsALongClimbAndRingsGateTheLateNodes()
        {
            long total = Lab.TotalCostToMax();
            Assert.Greater(total, 35000, "the Lab should take weeks, not an afternoon");
            Assert.Less(total, 150000, "but not forever");
            var s = new SaveData { essence = 1_000_000 };
            Assert.IsFalse(Lab.TryBuy(s, "carapace"), "ring 2 is closed until Harrowgate is cleared");
            s.bestStage = 3;
            Assert.IsTrue(Lab.TryBuy(s, "carapace"));
            Assert.IsFalse(Lab.TryBuy(s, "singularity"), "ring 4 needs Planet Devourer cleared");
            s.bestStage = 5;
            Assert.IsTrue(Lab.TryBuy(s, "singularity"));
            Assert.AreEqual(20 + 15, Lab.BonusFor(s).MaxHealth, 1e-4);
        }

        [Test] public void EssenceAlwaysPaysAndGrowsWithTheClimb()
        {
            int death = Payout2.Essence(5, 2, 0, 1, 0, false, 1, 0);
            Assert.GreaterOrEqual(death, 15, "even a quick death pays something");
            int s1 = Payout2.Essence(220, 120, 12, 1, 1, false, 1, 0);
            int s3 = Payout2.Essence(4800, 600, 40, 3, 3, false, 1, 0);
            int s5 = Payout2.Essence(60000, 1500, 90, 5, 5, true, 1, 0);
            Assert.Less(s1, s3); Assert.Less(s3, s5);
            Assert.Less(Payout2.Essence(4800, 600, 40, 3, 1, false, 3, 0), s3, "starting later pays a little less");
            Assert.Greater(Payout2.Essence(4800, 600, 40, 3, 3, false, 1, 10), s3, "Ascension pays more");
        }

        [Test] public void PondIsMostlyEdibleAndEmptiesForTheBoss()
        {
            for (int tier = 0; tier <= 8; tier++)
            {
                Assert.LessOrEqual(FightBalance.BigPredatorCap(tier, 1f), 4, "never a crowd of bigger hunters");
                Assert.GreaterOrEqual(FightBalance.BigPredatorCap(tier, 1f), 1, "but always something to fear");
            }
            Assert.AreEqual(0, FightBalance.PredatorTarget(5, 1f, 0), "no new hunters during the boss");
            Assert.AreEqual(0, FightBalance.BigPredatorCap(5, 0), "no eels during the boss either");
        }

        [Test] public void FirstBossFallsToOrdinaryBites()
        {
            float r = Genome.RadiusFor(Stages.BossAt[1]);   // no bite mutations, no lab upgrades
            float open = FightBalance.BossBite(FightBalance.OpenBite, 1, r), dash = FightBalance.BossBite(FightBalance.DashBite, 1, r);
            Assert.LessOrEqual(FightBalance.MatriarchHp / dash, 18, "dash bites alone finish her");
            Assert.LessOrEqual(FightBalance.MatriarchHp / open, 10, "one full open-core window nearly does it");
            Assert.Greater(FightBalance.MatriarchHp / open, 5, "still a fight");
        }

        [Test] public void AscensionStacksAndRebirthUnlocksTheNextLevel()
        {
            Assert.AreEqual(1f, Ascension.EnemyDamageMul(0), 1e-5);
            Assert.Greater(Ascension.EnemyDamageMul(6), Ascension.EnemyDamageMul(1));
            Assert.Greater(Ascension.BossHealthMul(12), Ascension.BossHealthMul(2));
            Assert.AreEqual(2, Ascension.OfferCount(10));
            Assert.AreEqual(3, Ascension.OfferCount(9));
            for (int a = 1; a <= Ascension.Max; a++) Assert.IsNotEmpty(Ascension.Modifier(a));

            var s = new SaveData();
            Assert.IsFalse(Rebirth.Available(s));
            int eons = Rebirth.OnStage5Clear(s);
            Assert.AreEqual(Ascension.EonsForClear(0), eons);
            Assert.AreEqual(1, s.ascensionUnlocked);
            Rebirth.SetLevel(s, 5);
            Assert.AreEqual(1, s.ascension, "can't pick a level you haven't unlocked");
            Rebirth.OnStage5Clear(s);
            Assert.AreEqual(2, s.ascensionUnlocked);
            Rebirth.SetLevel(s, 0);
            Rebirth.OnStage5Clear(s);
            Assert.AreEqual(2, s.ascensionUnlocked, "clearing a lower level doesn't skip ahead");
        }

        [Test] public void TraitsCostEonsAndShapeTheRun()
        {
            var s = new SaveData { eons = 25 };
            Assert.IsTrue(Traits.TryBuy(s, "glutton"));
            Assert.IsFalse(Traits.TryBuy(s, "glutton"), "owned once");
            Assert.IsFalse(Traits.TryBuy(s, "eternal"), "too expensive");
            Assert.AreEqual(5, s.eons);
            var m = RunMods.For(s, 0);
            Assert.AreEqual(0.10f, m.Bonus.Biomass, 1e-4);
            Assert.Greater(Traits.TotalCost(), 400, "traits are a long-term goal across many rebirths");
            s.traits.Add("insight"); s.traits.Add("eternal");
            m = RunMods.For(s, 10);
            Assert.AreEqual(3, m.OfferCount, "Insight offsets A10's smaller offers");
            Assert.IsTrue(m.FreeRevive);
        }

        [Test] public void DailySeedIsStableForTheDayAndPaysOnce()
        {
            Assert.AreEqual(DailyChallenge.SeedFor(Day), DailyChallenge.SeedFor(Day.AddHours(10)));
            Assert.AreNotEqual(DailyChallenge.SeedFor(Day), DailyChallenge.SeedFor(Day.AddDays(1)));
            Assert.IsNotNull(DailyChallenge.MutatorFor(Day));
            var s = new SaveData();
            int pay = DailyChallenge.Complete(s, Day);
            Assert.Greater(pay, 0);
            Assert.AreEqual(0, DailyChallenge.Complete(s, Day), "once a day");
            DailyChallenge.Complete(s, Day.AddDays(1));
            Assert.AreEqual(2, s.dailyChallengeStreak);
            DailyChallenge.Complete(s, Day.AddDays(3));
            Assert.AreEqual(1, s.dailyChallengeStreak, "a missed day resets the streak");
            Assert.AreEqual(2, Achievements.Stat(s, "daily_streak"), "best streak is remembered");
            foreach (var mu in DailyChallenge.Mutators) Assert.IsNotNull(RunMods.For(s, 0, mu.Id));
        }

        [Test] public void DailyGoalsRollThreeDistinctGoalsAndClaimOnce()
        {
            var s = new SaveData();
            DailyGoals.EnsureToday(s, Day);
            Assert.AreEqual(3, s.goals.Count);
            Assert.AreEqual(3, s.goals.Select(g => g.stat).Distinct().Count());
            var first = s.goals[0];
            Assert.AreEqual(0, DailyGoals.Claim(s, 0), "not done yet");
            DailyGoals.Track(s, first.stat, first.target + 50);
            long before = s.essence;
            Assert.AreEqual(first.reward, DailyGoals.Claim(s, 0));
            Assert.AreEqual(before + first.reward, s.essence);
            Assert.AreEqual(0, DailyGoals.Claim(s, 0), "claimed once");
            var old = s.goals[1].stat;
            Assert.IsTrue(DailyGoals.Reroll(s, 1, 1));
            Assert.AreNotEqual(old, s.goals[1].stat);
            Assert.AreEqual(3, s.goals.Select(g => g.stat).Distinct().Count());
            DailyGoals.EnsureToday(s, Day.AddDays(1));
            Assert.IsTrue(s.goals.All(g => !g.claimed && g.progress == 0), "a new day brings fresh goals");
        }

        [Test] public void NobodyIsAskedForSomethingOutOfReach()
        {
            var town = new[] { "cars", "buildings", "military", "stage_clear" };
            for (int best = 1; best <= Stages.Count; best++)
            {
                var kinds = new System.Collections.Generic.HashSet<string>();
                for (int day = 0; day < 90; day++)
                {
                    var s = new SaveData { bestStage = best }; DailyGoals.EnsureToday(s, Day.AddDays(day)); for (int i = 0; i < 3; i++) DailyGoals.Reroll(s, i, day + i);
                    Assert.AreEqual(3, s.goals.Select(g => g.stat).Distinct().Count());
                    foreach (var g in s.goals)
                    {
                        kinds.Add(g.stat); var def = DailyGoals.Pool.First(p => p.Text == g.text); Assert.LessOrEqual(def.World, best, g.text);
                        if (best == 1) { Assert.IsFalse(town.Contains(g.stat), g.text + " for somebody who has never left the pond"); if (g.stat == "biomass_run") Assert.Less(g.target, Fmt.Points(Stages.BossAt[1])); }
                    }
                }
                Assert.GreaterOrEqual(kinds.Count, best == 1 ? 7 : 10, "enough variety for weeks");
            }
        }

        [Test] public void AchievementsPayOnceAndGrantForms()
        {
            var s = new SaveData();
            Assert.AreEqual(Achievements.All.Count, Achievements.All.Select(a => a.Id).Distinct().Count(), "unique ids");
            Assert.GreaterOrEqual(Achievements.All.Count, 50);
            foreach (var a in Achievements.All)
                if (!string.IsNullOrEmpty(a.Skin)) Assert.AreEqual(a.Skin, Skins.Get(a.Skin).Id, "achievement form " + a.Skin + " exists");
            Achievements.AddStat(s, "boss", 200);
            Assert.GreaterOrEqual(Achievements.CountReady(s), 4);
            int paid = 0;
            foreach (var a in Achievements.All.ToList()) paid += Achievements.Claim(s, a);
            Assert.Greater(paid, 0);
            Assert.Contains("crown", s.skins);
            Assert.AreEqual(0, Achievements.CountReady(s));
            foreach (var a in Achievements.All) Assert.AreEqual(0, Achievements.Claim(s, a), "never twice");
        }

        [Test] public void BroodGathersWhileAwayCappedAndIgnoresClockRollback()
        {
            var s = new SaveData();
            Brood.Touch(s, Day);
            Assert.AreEqual(0, Brood.Pending(s, Day.AddHours(5)), "nothing without the Brood Chamber");
            s.SetLab("brood", 2);
            Assert.AreEqual((int)(5 * Brood.PerHour(s)), Brood.Pending(s, Day.AddHours(5)));
            Assert.AreEqual(Brood.Pending(s, Day.AddHours(8)), Brood.Pending(s, Day.AddHours(30)), "capped at 8 hours");
            Assert.AreEqual(0, Brood.Pending(s, Day.AddHours(-3)), "clock moved back: nothing");
            int got = Brood.Collect(s, Day.AddHours(4));
            Assert.Greater(got, 0);
            Assert.AreEqual(0, Brood.Pending(s, Day.AddHours(4)));
            float baseRate = Brood.PerHour(s);
            s.supporter = true;
            Assert.AreEqual(baseRate * 2, Brood.PerHour(s), 1e-3);
        }

        [Test] public void StageSelectOnlyOffersReachedStages()
        {
            var s = new SaveData();
            Assert.IsTrue(Stages.CanStartAt(s, 1));
            Assert.IsFalse(Stages.CanStartAt(s, 2));
            s.bestStage = 3;
            Assert.IsTrue(Stages.CanStartAt(s, 3));
            Assert.IsFalse(Stages.CanStartAt(s, 4));
            for (int i = 2; i <= Stages.Count; i++) Assert.Greater(Stages.BossAt[i], Stages.StartBiomass[i], "each stage has room to grow before its boss");
        }

        /// <summary>The pond stays gentle, and no later world is milder than the one before it.</summary>
        [Test] public void LaterWorldsHitHarderButThePondStaysGentle()
        {
            Assert.AreEqual(Stages.Count + 1, Stages.Danger.Length);
            Assert.AreEqual(1f, Stages.Danger[1], "the pond is where everybody learns to play");
            for (int i = 2; i <= Stages.Count; i++)
            {
                Assert.GreaterOrEqual(Stages.Danger[i], Stages.Danger[i - 1]);
                Assert.LessOrEqual(Stages.Danger[i], Stages.Danger[i - 1] * 1.6f, "no wall between two worlds");
            }
        }

        [Test] public void OldSavesMigrateToV2()
        {
            var fs = new MemoryFileStore();
            var store = new SaveStore(fs, "s.json", d => UnityEngine.JsonUtility.ToJson(d), j => UnityEngine.JsonUtility.FromJson<SaveData>(j));
            var old = new SaveData { essence = 77, bestStage = 2 };
            store.Save(old);
            var loaded = store.Load(out var outcome);
            Assert.AreEqual(77, loaded.essence);
            Assert.IsNotNull(loaded.traits); Assert.IsNotNull(loaded.goals); Assert.IsNotNull(loaded.stats); Assert.IsNotNull(loaded.achievements);
            Assert.AreEqual(SaveData.CurrentVersion, loaded.version);
        }

        [Test] public void ConsumablesAndBundlesGrantEssence()
        {
            Assert.IsTrue(Products.IsConsumable(Products.EssenceLarge));
            Assert.IsFalse(Products.IsConsumable(Products.RemoveAds));
            Assert.Greater(Products.EssenceFor(Products.EssenceLarge), Products.EssenceFor(Products.EssenceSmall));
            Assert.AreEqual(0, Products.EssenceFor(Products.RemoveAds));
        }
    }
}
