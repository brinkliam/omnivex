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
        public int ageBand, ageDay;      // the age group (AgeBand) and the day it was asked; the birthday itself is never stored
    }

    /// <summary>Everything that persists between runs. Versioned; see SaveStore for migration and recovery.</summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 3;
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
        // v3: player level, eggs, hats and the album (see Collection.cs)
        public int xp, level = 1, eggs, eggsOpened, eggsSinceHat;
        public List<string> hats = new List<string>();
        public string hat = "";
        public List<KeyValue> eaten = new List<KeyValue>();   // the album: how many of each kind
        public List<string> hints = new List<string>();       // one-time tips already shown
        public double bestSize;                               // metres
        public int bestChain, hunts;
        public int eggDay;                                    // the day a bonus egg was last taken
        public float playSeconds;                             // time in runs, all together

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
            new LabUpgrade { Id = "cytoplasm", Name = "Tough Belly", Blurb = "+12 health per level", MaxLevel = 5, BaseCost = 30 },
            new LabUpgrade { Id = "hunger", Name = "Big Appetite", Blurb = "Grow 6% faster per level", MaxLevel = 5, BaseCost = 40 },
            new LabUpgrade { Id = "nucleus", Name = "Thick Skin", Blurb = "Take 4% less damage per level", MaxLevel = 5, BaseCost = 35 },
            new LabUpgrade { Id = "helix", Name = "Lucky Dice", Blurb = "One more free card roll per run", MaxLevel = 3, BaseCost = 60, Growth = 1.9f },
            new LabUpgrade { Id = "memory", Name = "Rare Genes", Blurb = "Rare and legendary cards show up more often", MaxLevel = 4, BaseCost = 70, Growth = 1.7f },
            new LabUpgrade { Id = "primer", Name = "Head Start", Blurb = "Hatch with your first power already grown", MaxLevel = 1, BaseCost = 120 },
            new LabUpgrade { Id = "flagella", Name = "Fast Fins", Blurb = "A bit faster per level", MaxLevel = 3, BaseCost = 45 },
            // ring 2: opens after the town
            new LabUpgrade { Id = "carapace", Name = "Titan Shell", Blurb = "+20 health per level", MaxLevel = 5, BaseCost = 260, Ring = 2 },
            new LabUpgrade { Id = "maw", Name = "Wide Mouth", Blurb = "+8% bite range per level", MaxLevel = 5, BaseCost = 240, Ring = 2 },
            new LabUpgrade { Id = "brood", Name = "Brood Nest", Blurb = "Babies gather Essence while you are away", MaxLevel = 5, BaseCost = 300, Growth = 1.8f, Ring = 2 },
            new LabUpgrade { Id = "relic", Name = "Essence Glands", Blurb = "+5% Essence from every run", MaxLevel = 5, BaseCost = 400, Growth = 1.65f, Ring = 2 },
            // ring 3: opens after the city
            new LabUpgrade { Id = "metabolism", Name = "Quick Healing", Blurb = "Heal 0.4 health per second per level", MaxLevel = 4, BaseCost = 900, Growth = 1.6f, Ring = 3 },
            new LabUpgrade { Id = "apex", Name = "Strong Jaws", Blurb = "+5% damage per level", MaxLevel = 5, BaseCost = 1000, Growth = 1.5f, Ring = 3 },
            new LabUpgrade { Id = "brood_cap", Name = "Deep Nest", Blurb = "Your brood can gather 2 hours longer", MaxLevel = 3, BaseCost = 1200, Growth = 1.8f, Ring = 3 },
            // ring 4: opens after the planet
            new LabUpgrade { Id = "singularity", Name = "Star Core", Blurb = "Grow 4% faster and +15 health per level", MaxLevel = 5, BaseCost = 2600, Growth = 1.45f, Ring = 4 },
            new LabUpgrade { Id = "insight_lab", Name = "Sharp Genes", Blurb = "Even more rare and legendary cards", MaxLevel = 3, BaseCost = 3000, Growth = 1.7f, Ring = 4 },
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

    /// <summary>How a skin's body is painted. Numbers match OmxSkin in OMX_Life.shader.</summary>
    public enum SkinPattern { Plain = 0, Stripes = 1, Spots = 2, Cracks = 3, Galaxy = 4, Metal = 5, Holo = 6, Rings = 7, Stars = 8, Scales = 9, Circuit = 10 }

    public sealed class SkinDef
    {
        public string Id, Name, Unlock, Product;
        public int Shards;
        public uint Body, Glow, Accent;     // 0xRRGGBB: deep tone, light it gives off, contrast
        /// <summary>Paint for the body, for horns, fins and claws, and for the pattern on top.</summary>
        public uint Main, Trim, Mark;
        public SkinPattern Pattern;
        public float MarkScale = 1f, MarkGlow;
    }

    /// <summary>Cosmetic skins. Never stat-bearing.</summary>
    public static class Skins
    {
        public static readonly List<SkinDef> All = new List<SkinDef>
        {
            new SkinDef { Id = "abyssal", Name = "Deep Sea Classic", Unlock = "Yours from the start", Body = 0x1F6F78, Glow = 0x3CF2D8, Accent = 0xFF4F9A,
                Main = 0x1FE0C4, Trim = 0xFF7A3C, Mark = 0x0FB3B8, Pattern = SkinPattern.Spots },
            new SkinDef { Id = "ember", Name = "Ember Maw", Unlock = "Eat The Jelly Queen", Body = 0x6B1F1A, Glow = 0xFF8A2A, Accent = 0xFFE15A,
                Main = 0xF2481E, Trim = 0xFFC93A, Mark = 0xFFD75A, Pattern = SkinPattern.Cracks, MarkGlow = 1.2f },
            new SkinDef { Id = "crystal", Name = "Crystal Devourer", Unlock = "8 skin shards, or buy it", Shards = 8, Product = Products.SkinCrystalDevourer, Body = 0x2A3F7A, Glow = 0x9FE8FF, Accent = 0xE8B8FF,
                Main = 0x8FE4FF, Trim = 0xD9A8FF, Mark = 0xFFFFFF, Pattern = SkinPattern.Holo },
            new SkinDef { Id = "void", Name = "Void Leviathan", Unlock = "12 skin shards, or buy it", Shards = 12, Product = Products.SkinVoidLeviathan, Body = 0x140F24, Glow = 0xA05CFF, Accent = 0x4CFFB0,
                Main = 0x3A1E9A, Trim = 0x4CFFB0, Mark = 0xB04CFF, Pattern = SkinPattern.Galaxy, MarkGlow = 0.6f },
            new SkinDef { Id = "nuclear", Name = "Nuclear Titan", Unlock = "Buy it to support the game", Product = Products.SkinNuclearTitan, Body = 0x2B3A12, Glow = 0xB8FF3A, Accent = 0xFFD23A,
                Main = 0xC6F22E, Trim = 0x3A4048, Mark = 0x2E3A14, Pattern = SkinPattern.Stripes },
            new SkinDef { Id = "maw", Name = "The Endless Maw", Unlock = "Feat: eat 250,000 things", Body = 0x3A0A14, Glow = 0xFF2A4A, Accent = 0xFFD0D8,
                Main = 0xE8283F, Trim = 0xFFE3C8, Mark = 0x8A0F26, Pattern = SkinPattern.Stripes, MarkScale = 1.3f },
            new SkinDef { Id = "rubble", Name = "Rubble Golem", Unlock = "Feat: flatten 10,000 buildings", Body = 0x4A4438, Glow = 0xFFB060, Accent = 0xC8C0B0,
                Main = 0xB8A484, Trim = 0xFF9A3A, Mark = 0xFFB040, Pattern = SkinPattern.Cracks, MarkScale = 0.8f, MarkGlow = 0.8f },
            new SkinDef { Id = "crown", Name = "Crowned Apex", Unlock = "Feat: beat 200 bosses", Body = 0x2A1A40, Glow = 0xFFD84A, Accent = 0xFFFFFF,
                Main = 0x6E3AE0, Trim = 0xFFC92E, Mark = 0xFFE27A, Pattern = SkinPattern.Stars, MarkGlow = 0.5f },
            new SkinDef { Id = "dawn", Name = "Dawnfeeder", Unlock = "Feat: 30 daily runs in a row", Body = 0x6A3A1A, Glow = 0xFFC86A, Accent = 0xFF7AA8,
                Main = 0xFFB03A, Trim = 0xFF5F9A, Mark = 0xFF7A8A, Pattern = SkinPattern.Rings },
            new SkinDef { Id = "eldritch", Name = "Deep Dark", Unlock = "Feat: reach Ascension 20", Body = 0x0A0A14, Glow = 0x7AFFEA, Accent = 0xFF3AE0,
                Main = 0x2A2A5A, Trim = 0xFF3AE0, Mark = 0x7AFFEA, Pattern = SkinPattern.Spots, MarkScale = 1.4f, MarkGlow = 1.2f },
            new SkinDef { Id = "neon", Name = "Neon Kaiju", Unlock = "Feat: eat Mega City", Body = 0x1A1030, Glow = 0xFF3AF0, Accent = 0x3AF0FF,
                Main = 0xFF2EC0, Trim = 0x3AF0FF, Mark = 0x3AF0FF, Pattern = SkinPattern.Circuit, MarkGlow = 1.4f },
            new SkinDef { Id = "tectonic", Name = "Magma Rock", Unlock = "Feat: eat The Planet", Body = 0x3A1A0A, Glow = 0xFF6A1A, Accent = 0x5A5A5A,
                Main = 0x6E5548, Trim = 0xFF6A1A, Mark = 0xFF8A1A, Pattern = SkinPattern.Cracks, MarkScale = 1.2f, MarkGlow = 1.4f },
            new SkinDef { Id = "starborn", Name = "Starborn", Unlock = "Feat: eat Outer Space", Body = 0x101840, Glow = 0xFFFFFF, Accent = 0x8AB8FF,
                Main = 0x2C4FD8, Trim = 0xE4F0FF, Mark = 0xFFFFFF, Pattern = SkinPattern.Stars, MarkScale = 1.3f, MarkGlow = 1.2f },
            new SkinDef { Id = "ghost", Name = "Gutter Ghost", Unlock = "Feat: eat The Town with less than 3 stars", Body = 0x2A3438, Glow = 0xC8F0FF, Accent = 0x6A8A90,
                Main = 0xE6F8FF, Trim = 0x8AC4DC, Mark = 0xB4E2F6, Pattern = SkinPattern.Rings, MarkScale = 0.6f, MarkGlow = 0.2f },
            new SkinDef { Id = "lab", Name = "Lab Specimen", Unlock = "Feat: buy 50 lab upgrades", Body = 0x1A3A2A, Glow = 0x8AFF6A, Accent = 0xF0F0F0,
                Main = 0x7CE86A, Trim = 0xF6F8FA, Mark = 0x3FAE4A, Pattern = SkinPattern.Spots, MarkScale = 0.8f },
            new SkinDef { Id = "regal", Name = "Regal Leviathan", Unlock = "Supporter Pack", Product = Products.SupporterPack, Body = 0x2A0A3A, Glow = 0xE0A0FF, Accent = 0xFFD84A,
                Main = 0xA23AE0, Trim = 0xFFD23A, Mark = 0x6A1AB0, Pattern = SkinPattern.Scales },
            new SkinDef { Id = "hatchling", Name = "Golden Hatchling", Unlock = "Starter Pack", Product = Products.StarterPack, Body = 0x5A4A1A, Glow = 0xFFE07A, Accent = 0xFFFFFF,
                Main = 0xFFC21F, Trim = 0xFFFFFF, Mark = 0xFFF0A0, Pattern = SkinPattern.Metal },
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
