using System;
using System.Collections.Generic;

namespace OMX.Core
{
    // =====================================================================================================
    //  Long-term progression: stage select, Essence v2, Rebirth / Ascension / Eons / Primordial Traits,
    //  daily seed + mutator, daily goals, achievements, offline brood. Pure logic, unit-tested.
    //  See docs/CONTENT_PLAN.md for the pacing targets these numbers serve.
    // =====================================================================================================

    /// <summary>The five stages of the microbe-to-cosmos climb.</summary>
    public static class Stages
    {
        public const int Count = 5;
        public static readonly string[] Names = { "", "The Pond", "The Town", "Mega City", "The Planet", "Outer Space" };
        public static readonly string[] Bosses = { "", "The Jelly Queen", "The Tank Crab", "The Mega Mech", "The Magma Titan", "The Star King" };
        /// <summary>Biomass you hatch with when a run starts at this stage (Stage Select). Matches each stage's natural entry size.</summary>
        public static readonly float[] StartBiomass = { 0, 0, 320, 1300, 5200, 18000 };
        /// <summary>What each piece of a beaten boss is worth: all of them together make you a good bit bigger than he was.</summary>
        public static float BossPiece(int stage, int pieces) => 0.15f * BossAt[stage] / (pieces * BiteWorth[stage]);
        /// <summary>
        /// What a mouthful is worth in each world. The later worlds are built to the same proportions, so each bite counts for more, but for less than the full
        /// size ratio: every world takes a little longer than the last. The pond is full of small fry, many gulps worth little each.
        /// </summary>
        public static readonly float[] BiteWorth = { 1, 0.55f, 0.28f, 0.75f, 1.6f, 4.5f };
        /// <summary>
        /// How hard everything hits, world by world. You leave every world tougher (more health, more armour), so the same bullet would stop mattering;
        /// this keeps the later worlds a little dangerous. The pond, where everybody learns to play, stays as gentle as it is.
        /// </summary>
        public static readonly float[] Danger = { 1, 1, 1.15f, 1.8f, 2.4f, 3f };
        /// <summary>The biomass at which each stage's boss marches in.</summary>
        public static readonly float[] BossAt = { 0, 275, 1100, 4800, 17000, 60000 };   // pond boss after ~13 evolutions (was ~11 at 200)
        /// <summary>Essence per run grows with the stage reached, so the long Lab is fundable without grinding Stage 1.</summary>
        public static readonly float[] EssenceMul = { 0, 1f, 1.6f, 2.4f, 3.4f, 4.6f };

        public static string Name(int stage) => Names[Math.Max(1, Math.Min(Count, stage))];

        /// <summary>Starting later than Stage 1 pays a little less, so the full climb stays the best value.</summary>
        public static float StartPenalty(int startStage) => startStage <= 1 ? 1f : 0.75f;

        public static bool CanStartAt(SaveData s, int stage) => stage >= 1 && stage <= Math.Min(Count, s.bestStage);
    }

    /// <summary>Essence awarded at the end of a run (v2). Linear in what you did, scaled by how far you climbed.</summary>
    public static class Payout2
    {
        public static int Essence(float biomass, int kills, int evolutions, int stageReached, int bossesKilled, bool runCleared, int startStage, int ascension)
        {
            double basePart = Math.Sqrt(Math.Max(0, biomass)) * 3.2 + kills * 0.07 + evolutions * 3 + bossesKilled * 70 + (runCleared ? 150 : 0);
            double mul = Stages.EssenceMul[Math.Max(1, Math.Min(Stages.Count, stageReached))] * Stages.StartPenalty(startStage) * Ascension.EssenceMul(ascension);
            return (int)Math.Round(Math.Max(15, basePart * mul));   // a run always pays something
        }
    }

    // ------------------------------------------------------------------------------------------- Ascension

    /// <summary>Rebirth after clearing Stage 5 raises the Ascension level. Each level adds one lasting challenge and pays more.</summary>
    /// <summary>How crowded the pond is and how hard your bites land on bosses. Pure numbers so tests can hold them.</summary>
    public static class FightBalance
    {
        /// <summary>All pond hunters alive at once (small ones you can eat included).</summary>
        public static int PredatorTarget(int tier, float danger, float scale) => (int)Math.Round((2 + Math.Min(tier, 8) * 0.6f) * (0.6f + danger) * scale);
        /// <summary>Hunters bigger than you alive at once, Lancer Eels included.</summary>
        public static int BigPredatorCap(int tier, float scale) => scale <= 0 ? 0 : Math.Max(1, (int)Math.Round(Math.Min(4, 1 + tier / 2) * scale));

        public const float MatriarchHp = 950;
        // damage per bite before mutations and size: core open / dashing into armour / swimming into her (standing still does nothing)
        public const float OpenBite = 75, DashBite = 40, TouchBite = 10;
        public const float GuardianOpenBite = 60, GuardianDashBite = 32, GuardianTouchBite = 8;
        public static float BossBite(float baseDamage, float bite, float radius) => baseDamage * bite * (0.5f + radius * 0.4f);
    }

    public static class Ascension
    {
        public const int Max = 20;

        /// <summary>What level <paramref name="a"/> adds (cumulative with every level below it).</summary>
        public static string Modifier(int a)
        {
            if (a <= 0) return "";
            if (a == 10) return "Only 2 cards to pick from instead of 3";
            if (a == 20) return "The universe remembers you: everything hits 25% harder";
            switch (a % 5)
            {
                case 1: return "Enemies hit 12% harder";
                case 2: return "Bosses have 15% more health";
                case 3: return "10% less food";
                case 4: return "The army comes faster";
                default: return "Evolving heals 15% less";
            }
        }

        static int Count(int a, int residue) { int n = 0; for (int i = 1; i <= Math.Min(a, Max); i++) if (i != 10 && i != 20 && i % 5 == residue) n++; return n; }

        public static float EnemyDamageMul(int a) => (1f + 0.12f * Count(a, 1)) * (a >= 20 ? 1.25f : 1f);
        public static float BossHealthMul(int a) => 1f + 0.15f * Count(a, 2);
        public static float PreyMul(int a) => (float)Math.Pow(0.9, Count(a, 3));
        public static float MilitaryRateMul(int a) => 1f + 0.2f * Count(a, 4);
        public static float EvolveHealMul(int a) => (float)Math.Pow(0.85, Count(a, 0));
        public static int OfferCount(int a) => a >= 10 ? 2 : 3;

        public static float EssenceMul(int a) => 1f + 0.12f * Math.Max(0, Math.Min(Max, a));
        /// <summary>Eons for clearing Stage 5 at this level. Higher levels pay much more.</summary>
        public static int EonsForClear(int a) => 10 + 4 * a + (a >= 10 ? 10 : 0) + (a >= 20 ? 30 : 0);
    }

    /// <summary>Permanent, build-shaping perks bought with Eons (earned by Rebirth). Never removed by Rebirth.</summary>
    public sealed class TraitDef { public string Id, Name, Blurb; public int Cost; }

    public static class Traits
    {
        public static readonly List<TraitDef> All = new List<TraitDef>
        {
            new TraitDef { Id = "head_start", Name = "Head Start", Blurb = "Hatch a good bit bigger", Cost = 10 },
            new TraitDef { Id = "thick_hide", Name = "Thick Hide", Blurb = "Take 10% less damage", Cost = 15 },
            new TraitDef { Id = "magnet_maw", Name = "Magnet Maw", Blurb = "Food is pulled in from further away", Cost = 15 },
            new TraitDef { Id = "frenzy_blood", Name = "Frenzy Blood", Blurb = "Frenzy lasts 50% longer", Cost = 15 },
            new TraitDef { Id = "rare_seed", Name = "Rare Seed", Blurb = "Rare cards show up far more often", Cost = 20 },
            new TraitDef { Id = "glutton", Name = "Glutton", Blurb = "Grow 10% faster", Cost = 20 },
            new TraitDef { Id = "acid_blood", Name = "Acid Blood", Blurb = "Whoever touches you gets hurt", Cost = 20 },
            new TraitDef { Id = "quiet_step", Name = "Quiet Step", Blurb = "The army comes 25% slower", Cost = 20 },
            new TraitDef { Id = "rapid_dash", Name = "Rapid Dash", Blurb = "Dash recharges faster and hits harder", Cost = 20 },
            new TraitDef { Id = "lucky_reroll", Name = "Lucky Reroll", Blurb = "+2 free card rolls per run", Cost = 20 },
            new TraitDef { Id = "titan_bite", Name = "Titan Bite", Blurb = "Buildings and tanks break faster", Cost = 20 },
            new TraitDef { Id = "hoarder", Name = "Hoarder", Blurb = "Daily goals pay 50% more", Cost = 20 },
            new TraitDef { Id = "second_wind", Name = "Second Wind", Blurb = "Once per run, survive a deadly hit", Cost = 25 },
            new TraitDef { Id = "brood_queen", Name = "Brood Queen", Blurb = "Your brood gathers 50% more", Cost = 25 },
            new TraitDef { Id = "boss_bane", Name = "Boss Bane", Blurb = "+20% damage to bosses", Cost = 30 },
            new TraitDef { Id = "regrowth", Name = "Regrowth", Blurb = "Heal 1.5 health per second", Cost = 30 },
            new TraitDef { Id = "apex_start", Name = "Apex Start", Blurb = "Every run starts with one extra power", Cost = 30 },
            new TraitDef { Id = "deep_pockets", Name = "Deep Pockets", Blurb = "+15% Essence from runs", Cost = 35 },
            new TraitDef { Id = "insight", Name = "Insight", Blurb = "One more card to pick from, always", Cost = 40 },
            new TraitDef { Id = "eternal", Name = "Eternal", Blurb = "One free second chance every run", Cost = 60 },
        };

        public static TraitDef Get(string id) { foreach (var t in All) if (t.Id == id) return t; return null; }

        public static bool TryBuy(SaveData s, string id)
        {
            var t = Get(id);
            if (t == null || s.traits.Contains(id) || s.eons < t.Cost) return false;
            s.eons -= t.Cost; s.traits.Add(id);
            return true;
        }

        public static int TotalCost() { int n = 0; foreach (var t in All) n += t.Cost; return n; }
    }

    public static class Rebirth
    {
        public static bool Available(SaveData s) => s.stage5Clears > 0;

        /// <summary>Called when Stage 5 is cleared: pays Eons once per clear and unlocks the next Ascension level.</summary>
        public static int OnStage5Clear(SaveData s)
        {
            int eons = Ascension.EonsForClear(s.ascension);
            s.eons += eons; s.stage5Clears++;
            if (s.ascension >= s.ascensionUnlocked && s.ascensionUnlocked < Ascension.Max) s.ascensionUnlocked = s.ascension + 1;
            s.bestAscension = Math.Max(s.bestAscension, s.ascension);
            return eons;
        }

        /// <summary>Choose the Ascension level for the next runs (0..unlocked).</summary>
        public static void SetLevel(SaveData s, int level) => s.ascension = Math.Max(0, Math.Min(s.ascensionUnlocked, level));
    }

    // ------------------------------------------------------------------------------------------- daily

    public sealed class MutatorDef { public string Id, Name, Blurb; }

    /// <summary>The daily seed: everyone gets the same world and twist each UTC day. Clearing the first stage completes it.</summary>
    public static class DailyChallenge
    {
        public static readonly List<MutatorDef> Mutators = new List<MutatorDef>
        {
            new MutatorDef { Id = "glass", Name = "Double Trouble", Blurb = "You hit twice as hard, and so does everything else" },
            new MutatorDef { Id = "feast", Name = "Big Bites", Blurb = "Half the food, but every bite counts double" },
            new MutatorDef { Id = "swift", Name = "Speed Run", Blurb = "You move 30% faster but take 30% more damage" },
            new MutatorDef { Id = "giants", Name = "Land of Giants", Blurb = "Hunters are bigger and meaner" },
            new MutatorDef { Id = "armored", Name = "Iron Belly", Blurb = "You are armoured, but slower" },
            new MutatorDef { Id = "regen", Name = "Fast Healer", Blurb = "You heal fast, but evolving doesn't heal" },
            new MutatorDef { Id = "blitz", Name = "Blitz", Blurb = "Bosses come much sooner" },
            new MutatorDef { Id = "lucky", Name = "Lucky Genes", Blurb = "Rare cards everywhere, but no card rolls" },
        };

        public static int DayKey(DateTime utc) => utc.Year * 10000 + utc.Month * 100 + utc.Day;
        public static int SeedFor(DateTime utc) { unchecked { uint h = 2166136261; foreach (char c in DayKey(utc).ToString()) h = (h ^ c) * 16777619; return (int)(h % 900000) + 1000; } }
        public static MutatorDef MutatorFor(DateTime utc) => Mutators[(int)((uint)(SeedFor(utc) * 7 + 3) % (uint)Mutators.Count)];
        public static MutatorDef Get(string id) { foreach (var m in Mutators) if (m.Id == id) return m; return null; }
        public static int Reward(int streak) => 150 + 25 * Math.Min(streak, 10);

        public static bool Completed(SaveData s, DateTime utc) => s.dailyChallengeDay == DayKey(utc);

        /// <summary>Records today's clear and pays once. Returns the Essence paid (0 if already done today).</summary>
        public static int Complete(SaveData s, DateTime utc)
        {
            int today = DayKey(utc);
            if (s.dailyChallengeDay == today) return 0;
            int yesterday = DayKey(utc.AddDays(-1));
            s.dailyChallengeStreak = s.dailyChallengeDay == yesterday ? s.dailyChallengeStreak + 1 : 1;
            s.dailyChallengeDay = today;
            int pay = Reward(s.dailyChallengeStreak - 1);
            s.essence += pay;
            Achievements.SetStat(s, "daily_streak", Math.Max(Achievements.Stat(s, "daily_streak"), s.dailyChallengeStreak));
            return pay;
        }
    }

    // ------------------------------------------------------------------------------------------- run modifiers

    /// <summary>
    /// Everything that bends a run away from the baseline (Genome Lab, Primordial Traits, Ascension, the daily mutator),
    /// folded into one object the game reads. Built once at run start.
    /// </summary>
    public sealed class RunMods
    {
        public Stats Bonus;                  // added to the genome's base stats
        public float EnemyDamage = 1, BossHealth = 1, PreyMul = 1, MilitaryRate = 1, EvolveHeal = 1, BossDamage = 1;
        public float EssenceMul = 1, FrenzyMul = 1, PredatorScale = 1, BossAtMul = 1, BiomassMul = 1, RareLuck;
        public int OfferCount = 3, FreeRerolls = 1, StartBiomass, StartEvolutions;
        public bool SecondWind, FreeRevive;
        public int Ascension;
        public string Mutator;               // null unless this is the daily seed

        public static RunMods For(SaveData s, int ascension, string mutator = null)
        {
            var m = new RunMods { Ascension = ascension, Mutator = mutator };
            var t = s.traits;
            var b = Lab.BonusFor(s);
            if (t.Contains("thick_hide")) b.Armor = 1f - (1f - b.Armor) * 0.9f;
            if (t.Contains("glutton")) b.Biomass += 0.10f;
            if (t.Contains("magnet_maw")) b.Lure += 0.35f;
            if (t.Contains("acid_blood")) b.Thorns += 1.2f;
            if (t.Contains("rapid_dash")) b.Dash += 1f;
            if (t.Contains("titan_bite")) b.Demolish += 0.5f;
            if (t.Contains("regrowth")) b.Regen += 1.5f;

            m.FreeRerolls = Lab.FreeRerolls(s) + (t.Contains("lucky_reroll") ? 2 : 0);
            m.RareLuck = Lab.RareLuck(s) + (t.Contains("rare_seed") ? 0.4f : 0);
            m.OfferCount = OMX.Core.Ascension.OfferCount(ascension) + (t.Contains("insight") ? 1 : 0);
            m.StartBiomass = t.Contains("head_start") ? 40 : 0;
            m.StartEvolutions = (s.LabLevel("primer") > 0 ? 1 : 0) + (t.Contains("apex_start") ? 1 : 0);
            m.SecondWind = t.Contains("second_wind");
            m.FreeRevive = t.Contains("eternal");
            m.BossDamage = t.Contains("boss_bane") ? 1.2f : 1f;
            m.FrenzyMul = t.Contains("frenzy_blood") ? 1.5f : 1f;
            m.MilitaryRate = OMX.Core.Ascension.MilitaryRateMul(ascension) * (t.Contains("quiet_step") ? 0.75f : 1f);
            m.EnemyDamage = OMX.Core.Ascension.EnemyDamageMul(ascension);
            m.BossHealth = OMX.Core.Ascension.BossHealthMul(ascension);
            m.PreyMul = OMX.Core.Ascension.PreyMul(ascension);
            m.EvolveHeal = OMX.Core.Ascension.EvolveHealMul(ascension);
            m.EssenceMul = (1f + 0.05f * s.LabLevel("relic")) * (t.Contains("deep_pockets") ? 1.15f : 1f);

            switch (mutator)
            {
                case "glass": b.Bite += 1f; m.EnemyDamage *= 2; break;
                case "feast": m.PreyMul *= 0.5f; m.BiomassMul *= 2; break;
                case "swift": b.Speed += 2f; m.EnemyDamage *= 1.3f; break;
                case "giants": m.PredatorScale *= 1.4f; m.EnemyDamage *= 1.15f; break;
                case "armored": b.Armor = 1f - (1f - b.Armor) * 0.6f; b.Speed -= 1.2f; break;
                case "regen": b.Regen += 4f; m.EvolveHeal = 0; break;
                case "blitz": m.BossAtMul = 0.6f; break;
                case "lucky": m.RareLuck += 1f; m.FreeRerolls = 0; break;
            }
            m.Bonus = b;
            return m;
        }
    }

    /// <summary>World: how far somebody must have come before this is a fair thing to ask (1 = from the first day).</summary>
    public sealed class GoalDef { public string Stat, Text; public int Target, Reward, World = 1; }
    [Serializable] public class GoalState { public string stat; public int target, progress, reward; public bool claimed; public string text; }

    /// <summary>Three small goals per UTC day. Progress comes from the same stat events achievements use.</summary>
    public static class DailyGoals
    {
        public static readonly List<GoalDef> Pool = new List<GoalDef>
        {
            new GoalDef { Stat = "eat", Target = 400, Reward = 60, Text = "Eat 400 creatures" },
            new GoalDef { Stat = "eat", Target = 1000, Reward = 120, Text = "Eat 1,000 creatures" },
            new GoalDef { Stat = "eat", Target = 2000, Reward = 200, Text = "Eat 2,000 creatures", World = 3 },
            new GoalDef { Stat = "hunt", Target = 5, Reward = 70, Text = "Finish 5 hunts" },
            new GoalDef { Stat = "hunt", Target = 12, Reward = 140, Text = "Finish 12 hunts", World = 2 },
            new GoalDef { Stat = "chain_run", Target = 40, Reward = 60, Text = "Reach a chain of 40" },
            new GoalDef { Stat = "chain_run", Target = 120, Reward = 130, Text = "Reach a chain of 120", World = 2 },
            new GoalDef { Stat = "evolve", Target = 12, Reward = 70, Text = "Evolve 12 times" },
            new GoalDef { Stat = "evolve", Target = 30, Reward = 140, Text = "Evolve 30 times", World = 2 },
            new GoalDef { Stat = "runs", Target = 3, Reward = 60, Text = "Play 3 runs" },
            new GoalDef { Stat = "boss", Target = 1, Reward = 100, Text = "Beat any boss" },
            new GoalDef { Stat = "boss", Target = 2, Reward = 180, Text = "Beat 2 bosses", World = 2 },
            new GoalDef { Stat = "boss", Target = 4, Reward = 300, Text = "Beat 4 bosses", World = 4 },
            new GoalDef { Stat = "stage_clear", Target = 2, Reward = 110, Text = "Finish 2 worlds", World = 2 },
            new GoalDef { Stat = "cars", Target = 40, Reward = 80, Text = "Eat 40 cars", World = 2 },
            new GoalDef { Stat = "buildings", Target = 25, Reward = 80, Text = "Flatten 25 buildings", World = 2 },
            new GoalDef { Stat = "military", Target = 30, Reward = 90, Text = "Eat 30 army units", World = 2 },
            new GoalDef { Stat = "daily_seed", Target = 1, Reward = 80, Text = "Finish the daily run" },
            new GoalDef { Stat = "biomass_run", Target = 5000, Reward = 60, Text = "Grow to 5,000 in one run" },
            new GoalDef { Stat = "biomass_run", Target = 25000, Reward = 100, Text = "Grow to 25,000 in one run", World = 2 },
            new GoalDef { Stat = "biomass_run", Target = 120000, Reward = 170, Text = "Grow to 120,000 in one run", World = 3 },
        };

        public static void EnsureToday(SaveData s, DateTime utc)
        {
            int today = DailyChallenge.DayKey(utc);
            if (s.goalsDay == today && s.goals.Count == 3) return;
            s.goalsDay = today; s.goalRerolls = 0;
            s.goals.Clear();
            var rng = new Rng(DailyChallenge.SeedFor(utc) ^ 0x5bd1);
            var used = new HashSet<string>();
            while (s.goals.Count < 3)
            {
                var g = Pool[rng.Range(0, Pool.Count)];
                if (!Fair(s, g) || !used.Add(g.Stat)) continue;
                s.goals.Add(new GoalState { stat = g.Stat, target = g.Target, reward = g.Reward, text = g.Text });
            }
        }

        /// <summary>Nobody is asked for cars before they have seen a street, and nobody who has been to the stars for the first few bites.</summary>
        public static bool Fair(SaveData s, GoalDef g)
        {
            int far = Math.Max(1, s.bestStage); if (g.World > far) return false;
            foreach (var o in Pool) if (o.Stat == g.Stat && o.World > g.World && o.World <= far) return false;   // there is a bigger one of the same kind for you
            return true;
        }

        /// <summary>Feed a stat event to today's goals (what ends in _run counts the best single run, everything else adds up).</summary>
        public static void Track(SaveData s, string stat, int amount)
        {
            foreach (var g in s.goals)
            {
                if (g.stat != stat || g.claimed) continue;
                g.progress = stat.EndsWith("_run") ? Math.Max(g.progress, amount) : Math.Min(g.target, g.progress + amount);
            }
        }

        public static int Claim(SaveData s, int index, float rewardMul = 1f)
        {
            if (index < 0 || index >= s.goals.Count) return 0;
            var g = s.goals[index];
            if (g.claimed || g.progress < g.target) return 0;
            g.claimed = true;
            int pay = (int)Math.Round(g.reward * rewardMul);
            s.essence += pay;
            return pay;
        }

        /// <summary>Swap one unclaimed goal for a different one. One free reroll a day; more via rewarded ad.</summary>
        public static bool Reroll(SaveData s, int index, int seedSalt)
        {
            if (index < 0 || index >= s.goals.Count || s.goals[index].claimed) return false;
            var rng = new Rng(s.goalsDay * 31 + seedSalt * 977 + index);
            var have = new HashSet<string>(); foreach (var x in s.goals) have.Add(x.stat);
            for (int tries = 0; tries < 50; tries++)
            {
                var g = Pool[rng.Range(0, Pool.Count)];
                if (have.Contains(g.Stat) || !Fair(s, g)) continue;
                s.goals[index] = new GoalState { stat = g.Stat, target = g.Target, reward = g.Reward, text = g.Text };
                s.goalRerolls++;
                return true;
            }
            return false;
        }
    }

    // ------------------------------------------------------------------------------------------- achievements

    public sealed class AchievementDef { public string Id, Name, Text, Stat, Skin; public long Target; public int Reward; }

    /// <summary>Lifetime stat milestones. Each pays Essence once; some unlock forms.</summary>
    public static class Achievements
    {
        public static readonly List<AchievementDef> All = Build();

        static List<AchievementDef> Build()
        {
            var l = new List<AchievementDef>();
            void Tier(string stat, string noun, string idBase, long[] targets, int[] rewards, string[] names, string skinAtLast = null)
            {
                for (int i = 0; i < targets.Length; i++)
                    l.Add(new AchievementDef { Id = idBase + (i + 1), Name = names[i], Text = $"{noun} {targets[i]:N0}", Stat = stat, Target = targets[i], Reward = rewards[i], Skin = i == targets.Length - 1 ? skinAtLast : null });
            }
            Tier("eat", "Eat", "eat", new long[] { 200, 2500, 25000, 125000, 500000 }, new[] { 25, 75, 200, 500, 1200 }, new[] { "First Bites", "Ravenous", "Insatiable", "World Hunger", "The Endless Maw" }, "maw");
            Tier("cars", "Eat cars:", "cars", new long[] { 50, 500, 5000 }, new[] { 40, 150, 500 }, new[] { "Fender Bender", "Traffic Jam", "Scrapyard Heart" });
            Tier("buildings", "Flatten buildings:", "bld", new long[] { 25, 250, 2500, 10000 }, new[] { 40, 150, 500, 1200 }, new[] { "Demolition Debut", "Urban Renewal", "Skyline Eraser", "City Breaker" }, "rubble");
            Tier("military", "Eat army units:", "mil", new long[] { 50, 500, 5000 }, new[] { 50, 200, 600 }, new[] { "Tin Can Opener", "War Machine Muncher", "Defense Budget" });
            Tier("evolve", "Evolve", "evo", new long[] { 25, 250, 2500 }, new[] { 30, 150, 600 }, new[] { "Adaptive", "Shapeshifter", "Never the Same" });
            Tier("runs", "Play runs:", "runs", new long[] { 10, 50, 200, 1000 }, new[] { 30, 100, 300, 1000 }, new[] { "Hatchling", "Regular Spawn", "Lifecycle", "Never Full" });
            Tier("boss", "Beat bosses:", "boss", new long[] { 1, 10, 50, 200 }, new[] { 50, 200, 600, 1500 }, new[] { "Giant Slayer", "Boss Hunter", "Apex Predator", "Boss Eater" }, "crown");
            Tier("daily_streak", "Daily runs in a row:", "streak", new long[] { 3, 7, 14, 30 }, new[] { 60, 150, 400, 1000 }, new[] { "Habit", "Devoted", "Fortnight Feast", "Whole Month" }, "dawn");
            Tier("ascension", "Reach Ascension", "asc", new long[] { 1, 5, 10, 15, 20 }, new[] { 200, 500, 1000, 2000, 5000 }, new[] { "Reborn", "Ascendant", "Transcendent", "Out of This World", "The Universe Remembers" }, "eldritch");
            Tier("codex", "Discoveries:", "codex", new long[] { 10, 30, 60 }, new[] { 50, 200, 600 }, new[] { "Field Notes", "Naturalist", "Omniscient" });
            // stage clears
            for (int st = 1; st <= Stages.Count; st++)
                l.Add(new AchievementDef { Id = "clear" + st, Name = Stages.Names[st] + ": eaten", Text = "Eat all of " + Stages.Names[st], Stat = "clear_s" + st, Target = 1, Reward = 50 * st * st, Skin = st == 3 ? "neon" : st == 4 ? "tectonic" : st == 5 ? "starborn" : null });
            // feats
            l.Add(new AchievementDef { Id = "nodash", Name = "Slow and Steady", Text = "Finish a world without dashing", Stat = "nodash_clear", Target = 1, Reward = 150 });
            l.Add(new AchievementDef { Id = "unnoticed", Name = "Sneaky Snacker", Text = "Eat The Town with less than 3 stars", Stat = "stealth_clear", Target = 1, Reward = 200, Skin = "ghost" });
            l.Add(new AchievementDef { Id = "flawless", Name = "Untouchable", Text = "Beat a boss without getting hurt", Stat = "flawless_boss", Target = 1, Reward = 250 });
            l.Add(new AchievementDef { Id = "speed", Name = "Speed Swallower", Text = "Meet the pond boss in under 3 minutes", Stat = "fast_boss1", Target = 1, Reward = 150 });
            l.Add(new AchievementDef { Id = "allmut", Name = "Full Set", Text = "Grow every power at least once", Stat = "mutations_seen", Target = 15, Reward = 400 });
            l.Add(new AchievementDef { Id = "lab", Name = "Mad Scientist", Text = "Buy 50 lab upgrades", Stat = "lab_ranks", Target = 50, Reward = 500, Skin = "lab" });
            l.Add(new AchievementDef { Id = "traits", Name = "Primordial", Text = "Own 12 Primordial Traits", Stat = "traits", Target = 12, Reward = 1000 });
            return l;
        }

        public static long Stat(SaveData s, string key) { foreach (var k in s.stats) if (k.key == key) return k.value; return 0; }
        public static void SetStat(SaveData s, string key, long v)
        {
            foreach (var k in s.stats) if (k.key == key) { k.value = v; return; }
            s.stats.Add(new KeyValue { key = key, value = v });
        }
        public static void AddStat(SaveData s, string key, long n) => SetStat(s, key, Stat(s, key) + n);

        /// <summary>Unlocked but not yet claimed (claim pays Essence and grants the form).</summary>
        public static bool Ready(SaveData s, AchievementDef a) => !s.achievements.Contains(a.Id) && Stat(s, a.Stat) >= a.Target;

        public static int CountReady(SaveData s) { int n = 0; foreach (var a in All) if (Ready(s, a)) n++; return n; }

        public static int Claim(SaveData s, AchievementDef a)
        {
            if (!Ready(s, a)) return 0;
            s.achievements.Add(a.Id);
            s.essence += a.Reward;
            if (!string.IsNullOrEmpty(a.Skin) && !s.skins.Contains(a.Skin)) s.skins.Add(a.Skin);
            return a.Reward;
        }
    }

    // ------------------------------------------------------------------------------------------- offline brood

    /// <summary>Your brood gathers Essence while you're away (Genome Lab "Brood Chamber"), capped so it rewards daily visits.</summary>
    public static class Brood
    {
        public static float PerHour(SaveData s)
        {
            int lvl = s.LabLevel("brood");
            if (lvl <= 0) return 0;
            float rate = 6f * lvl + 2f * lvl * lvl;
            if (s.traits.Contains("brood_queen")) rate *= 1.5f;
            if (s.supporter) rate *= 2f;
            return rate;
        }
        public static float CapHours(SaveData s) => 8f + 2f * s.LabLevel("brood_cap");

        /// <summary>Essence waiting since lastSeen (not yet collected).</summary>
        public static int Pending(SaveData s, DateTime utcNow)
        {
            if (string.IsNullOrEmpty(s.lastSeenUtc) || !DateTime.TryParse(s.lastSeenUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out var last)) return 0;
            double h = (utcNow - last).TotalHours;
            if (h <= 0) return 0;   // clock moved backwards: pay nothing
            return (int)Math.Floor(Math.Min(h, CapHours(s)) * PerHour(s));
        }

        public static int Collect(SaveData s, DateTime utcNow, float mul = 1f)
        {
            int pay = (int)Math.Round(Pending(s, utcNow) * mul);
            s.essence += pay;
            s.lastSeenUtc = utcNow.ToString("o");
            return pay;
        }

        public static void Touch(SaveData s, DateTime utcNow) { if (string.IsNullOrEmpty(s.lastSeenUtc)) s.lastSeenUtc = utcNow.ToString("o"); }
    }
}
