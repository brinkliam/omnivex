using System;
using System.Collections.Generic;

namespace OMX.Core
{
    [Serializable] public class KeyLevel { public string key; public int level; }
    [Serializable] public class KeyValue { public string key; public long value; }

    [Serializable]
    public class SettingsData
    {
        public float music = 0.7f, sfx = 0.9f;
        public int quality = -1;          // -1 = auto
        public bool haptics = true, shake = true, reducedFlashing;
        public bool consentAsked, analyticsConsent;
        public bool personalizedAds;     // only meaningful once consentAsked is true
    }

    /// <summary>Everything that persists between runs. Versioned; see SaveStore for migration and recovery.</summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 2;
        public int version = CurrentVersion;
        public long essence;
        public List<KeyLevel> lab = new List<KeyLevel>();
        public List<string> skins = new List<string> { "abyssal" };
        public string skin = "abyssal";
        public int skinShards;
        public List<string> codex = new List<string>();      // mutations ever grown
        public List<string> testReceipts = new List<string>(); // test-store product ids (dev only)
        public float bestBiomass;
        public int runs, bossKills, totalKills, bestEvolutions;
        public int bestStage = 1;
        public string lastDailyUtc = "";
        public int dailyStreak;
        public int seed = 0;               // 0 = random each run
        public SettingsData settings = new SettingsData();
        // v2: long-term progression (see Progression.cs)
        public long eons;
        public List<string> traits = new List<string>();
        public int ascension, ascensionUnlocked, bestAscension, stage5Clears;
        public int startStage = 1;
        public int dailyChallengeDay, dailyChallengeStreak;
        public int goalsDay, goalRerolls;
        public List<GoalState> goals = new List<GoalState>();
        public List<KeyValue> stats = new List<KeyValue>();
        public List<string> achievements = new List<string>();
        public string lastSeenUtc = "";
        public bool supporter, starterOffered, starterGranted;

        public int LabLevel(string key) { foreach (var k in lab) if (k.key == key) return k.level; return 0; }
        public void SetLab(string key, int level)
        {
            foreach (var k in lab) if (k.key == key) { k.level = level; return; }
            lab.Add(new KeyLevel { key = key, level = level });
        }
    }

    public sealed class LabUpgrade
    {
        public string Id, Name, Blurb;
        public int MaxLevel, BaseCost;
        public float Growth = 1.55f;
        public int Ring = 1;   // 1 always open; 2..4 open once that many stages have been cleared (bestStage > Ring)
        public int Cost(int currentLevel) => (int)Math.Round(BaseCost * Math.Pow(Growth, currentLevel) / 5.0) * 5;
    }

    /// <summary>The Genome Lab: permanent upgrades bought with Essence. Each one changes play, never just a menu number.</summary>
    public static class Lab
    {
        public static readonly List<LabUpgrade> All = new List<LabUpgrade>
        {
            new LabUpgrade { Id = "cytoplasm", Name = "Dense Cytoplasm", Blurb = "+12 max health per level", MaxLevel = 5, BaseCost = 30 },
            new LabUpgrade { Id = "hunger", Name = "Hungry Genome", Blurb = "+6% biomass from everything", MaxLevel = 5, BaseCost = 40 },
            new LabUpgrade { Id = "nucleus", Name = "Hardened Nucleus", Blurb = "Take 4% less damage per level", MaxLevel = 5, BaseCost = 35 },
            new LabUpgrade { Id = "helix", Name = "Lucky Helix", Blurb = "+1 free mutation reroll each run", MaxLevel = 3, BaseCost = 60, Growth = 1.9f },
            new LabUpgrade { Id = "memory", Name = "Ancestral Memory", Blurb = "Rare and legendary mutations appear more often", MaxLevel = 4, BaseCost = 70, Growth = 1.7f },
            new LabUpgrade { Id = "primer", Name = "Primed Egg", Blurb = "Hatch with your first mutation already chosen", MaxLevel = 1, BaseCost = 120 },
            new LabUpgrade { Id = "flagella", Name = "Strong Flagella", Blurb = "+0.35 base speed per level", MaxLevel = 3, BaseCost = 45 },
            // ring 2: unlocks after Harrowgate
            new LabUpgrade { Id = "carapace", Name = "Titan Carapace", Blurb = "+20 max health per level", MaxLevel = 5, BaseCost = 260, Ring = 2 },
            new LabUpgrade { Id = "maw", Name = "Gaping Maw", Blurb = "+8% bite reach per level", MaxLevel = 5, BaseCost = 240, Ring = 2 },
            new LabUpgrade { Id = "brood", Name = "Brood Chamber", Blurb = "Your brood gathers Essence while you're away", MaxLevel = 5, BaseCost = 300, Growth = 1.8f, Ring = 2 },
            new LabUpgrade { Id = "relic", Name = "Essence Glands", Blurb = "+5% Essence from every run", MaxLevel = 5, BaseCost = 400, Growth = 1.65f, Ring = 2 },
            // ring 3: unlocks after Kessler Metropolis
            new LabUpgrade { Id = "metabolism", Name = "Furnace Metabolism", Blurb = "Regenerate 0.4 health per second per level", MaxLevel = 4, BaseCost = 900, Growth = 1.6f, Ring = 3 },
            new LabUpgrade { Id = "apex", Name = "Apex Musculature", Blurb = "+5% damage per level", MaxLevel = 5, BaseCost = 1000, Growth = 1.5f, Ring = 3 },
            new LabUpgrade { Id = "brood_cap", Name = "Deep Burrow", Blurb = "Brood can gather for 2 more hours", MaxLevel = 3, BaseCost = 1200, Growth = 1.8f, Ring = 3 },
            // ring 4: unlocks after Planet Devourer
            new LabUpgrade { Id = "singularity", Name = "Singularity Core", Blurb = "+4% biomass and +15 max health per level", MaxLevel = 5, BaseCost = 2600, Growth = 1.45f, Ring = 4 },
            new LabUpgrade { Id = "insight_lab", Name = "Genetic Foresight", Blurb = "Rare and legendary mutations appear more often", MaxLevel = 3, BaseCost = 3000, Growth = 1.7f, Ring = 4 },
        };

        public static LabUpgrade Get(string id) { foreach (var u in All) if (u.Id == id) return u; return null; }

        public static Stats BonusFor(SaveData s) => new Stats
        {
            MaxHealth = 12 * s.LabLevel("cytoplasm") + 20 * s.LabLevel("carapace") + 15 * s.LabLevel("singularity"),
            Biomass = 0.06f * s.LabLevel("hunger") + 0.04f * s.LabLevel("singularity"),
            Armor = 0.04f * s.LabLevel("nucleus"),
            Speed = 0.35f * s.LabLevel("flagella"),
            Reach = 0.08f * s.LabLevel("maw"),
            Regen = 0.4f * s.LabLevel("metabolism"),
            Bite = 0.05f * s.LabLevel("apex"),
        };

        public static int FreeRerolls(SaveData s) => 1 + s.LabLevel("helix");
        public static float RareLuck(SaveData s) => 0.15f * s.LabLevel("memory") + 0.15f * s.LabLevel("insight_lab");
        public static bool RingOpen(SaveData s, int ring) => ring <= 1 || s.bestStage > ring || (ring == 4 && s.stage5Clears > 0);

        public static bool TryBuy(SaveData s, string id)
        {
            var u = Get(id); if (u == null) return false;
            int lvl = s.LabLevel(id);
            if (lvl >= u.MaxLevel || !RingOpen(s, u.Ring)) return false;
            int cost = u.Cost(lvl);
            if (s.essence < cost) return false;
            s.essence -= cost;
            s.SetLab(id, lvl + 1);
            return true;
        }

        /// <summary>How many upgrades the player could buy right now (drives the "spend your Essence" hints).</summary>
        public static int Affordable(SaveData s)
        {
            int n = 0;
            foreach (var u in All) { int l = s.LabLevel(u.Id); if (l < u.MaxLevel && RingOpen(s, u.Ring) && s.essence >= u.Cost(l)) n++; }
            return n;
        }

        public static long TotalCostToMax(int ring = 0)
        {
            long t = 0; foreach (var u in All) if (ring == 0 || u.Ring == ring) for (int l = 0; l < u.MaxLevel; l++) t += u.Cost(l);
            return t;
        }
    }

    /// <summary>Essence awarded at the end of a run. Linear in what you did - no exponential runaway.</summary>
    public static class Payout
    {
        public static int Essence(float biomass, int kills, int evolutions, bool bossKilled, bool stageCleared) =>
            (int)Math.Round(biomass * 0.35 + kills * 0.25 + evolutions * 3 + (bossKilled ? 60 : 0) + (stageCleared ? 25 : 0));

        public static int DailyGift(int streak) => 20 + 5 * Math.Min(streak, 6);
    }

    public sealed class SkinDef
    {
        public string Id, Name, Unlock, Product;
        public int Shards;
        public uint Body, Glow, Accent;     // 0xRRGGBB
    }

    /// <summary>Cosmetic skins. Never stat-bearing.</summary>
    public static class Skins
    {
        public static readonly List<SkinDef> All = new List<SkinDef>
        {
            new SkinDef { Id = "abyssal", Name = "Abyssal Bloom", Unlock = "Starting form", Body = 0x1F6F78, Glow = 0x3CF2D8, Accent = 0xFF4F9A },
            new SkinDef { Id = "ember", Name = "Ember Maw", Unlock = "Defeat the Hollow Matriarch", Body = 0x6B1F1A, Glow = 0xFF8A2A, Accent = 0xFFE15A },
            new SkinDef { Id = "crystal", Name = "Crystal Devourer", Unlock = "8 skin shards or purchase", Shards = 8, Product = Products.SkinCrystalDevourer, Body = 0x2A3F7A, Glow = 0x9FE8FF, Accent = 0xE8B8FF },
            new SkinDef { Id = "void", Name = "Void Leviathan", Unlock = "12 skin shards or purchase", Shards = 12, Product = Products.SkinVoidLeviathan, Body = 0x140F24, Glow = 0xA05CFF, Accent = 0x4CFFB0 },
            new SkinDef { Id = "nuclear", Name = "Nuclear Titan", Unlock = "Purchase", Product = Products.SkinNuclearTitan, Body = 0x2B3A12, Glow = 0xB8FF3A, Accent = 0xFFD23A },
            new SkinDef { Id = "maw", Name = "The Endless Maw", Unlock = "Achievement: devour 250,000", Body = 0x3A0A14, Glow = 0xFF2A4A, Accent = 0xFFD0D8 },
            new SkinDef { Id = "rubble", Name = "Rubble Golem", Unlock = "Achievement: topple 10,000 buildings", Body = 0x4A4438, Glow = 0xFFB060, Accent = 0xC8C0B0 },
            new SkinDef { Id = "crown", Name = "Crowned Apex", Unlock = "Achievement: defeat 200 bosses", Body = 0x2A1A40, Glow = 0xFFD84A, Accent = 0xFFFFFF },
            new SkinDef { Id = "dawn", Name = "Dawnfeeder", Unlock = "Achievement: 30-day Daily Seed streak", Body = 0x6A3A1A, Glow = 0xFFC86A, Accent = 0xFF7AA8 },
            new SkinDef { Id = "eldritch", Name = "Eldritch Bloom", Unlock = "Achievement: reach Ascension 20", Body = 0x0A0A14, Glow = 0x7AFFEA, Accent = 0xFF3AE0 },
            new SkinDef { Id = "neon", Name = "Neon Kaiju", Unlock = "Achievement: clear Kessler Metropolis", Body = 0x1A1030, Glow = 0xFF3AF0, Accent = 0x3AF0FF },
            new SkinDef { Id = "tectonic", Name = "Tectonic Horror", Unlock = "Achievement: clear Planet Devourer", Body = 0x3A1A0A, Glow = 0xFF6A1A, Accent = 0x5A5A5A },
            new SkinDef { Id = "starborn", Name = "Starborn", Unlock = "Achievement: clear The Hungering Dark", Body = 0x101840, Glow = 0xFFFFFF, Accent = 0x8AB8FF },
            new SkinDef { Id = "ghost", Name = "Gutter Ghost", Unlock = "Achievement: clear Harrowgate unnoticed", Body = 0x2A3438, Glow = 0xC8F0FF, Accent = 0x6A8A90 },
            new SkinDef { Id = "lab", Name = "Lab Specimen", Unlock = "Achievement: 50 Genome Lab ranks", Body = 0x1A3A2A, Glow = 0x8AFF6A, Accent = 0xF0F0F0 },
            new SkinDef { Id = "regal", Name = "Regal Leviathan", Unlock = "Supporter Pack", Product = Products.SupporterPack, Body = 0x2A0A3A, Glow = 0xE0A0FF, Accent = 0xFFD84A },
            new SkinDef { Id = "hatchling", Name = "Golden Hatchling", Unlock = "Starter Pack", Product = Products.StarterPack, Body = 0x5A4A1A, Glow = 0xFFE07A, Accent = 0xFFFFFF },
        };
        public static SkinDef Get(string id) { foreach (var s in All) if (s.Id == id) return s; return All[0]; }
    }

    public static class Daily
    {
        /// <summary>Returns true and updates the streak if a gift is due today (UTC).</summary>
        public static bool Claimable(SaveData s, DateTime utcNow) => s.lastDailyUtc != utcNow.ToString("yyyy-MM-dd");

        public static int Claim(SaveData s, DateTime utcNow)
        {
            if (!Claimable(s, utcNow)) return 0;
            string yesterday = utcNow.AddDays(-1).ToString("yyyy-MM-dd");
            s.dailyStreak = s.lastDailyUtc == yesterday ? s.dailyStreak + 1 : 0;
            s.lastDailyUtc = utcNow.ToString("yyyy-MM-dd");
            int gift = Payout.DailyGift(s.dailyStreak);
            s.essence += gift;
            return gift;
        }
    }
}
