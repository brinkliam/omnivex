using System;
using System.Collections.Generic;

namespace OMX.Core
{
    /// <summary>
    /// Player level: every run earns XP, every level brings an egg. It never goes down, so even a short, bad run moves something.
    /// </summary>
    public static class PlayerLevel
    {
        /// <summary>XP to go from this level to the next. Early levels take one or two runs, later ones a good session.</summary>
        public static int Need(int level) => 60 + 35 * Math.Min(level, 40) + 4 * Math.Max(0, level - 10) * Math.Max(0, Math.Min(level, 40) - 10) / 2;

        /// <summary>XP for a run. Eating always counts, so there is no such thing as a wasted run.</summary>
        public static int ForRun(int kills, int evolutions, int bosses, int stagesCleared, int bestChain, float seconds) =>
            Math.Max(5, kills / 6 + evolutions * 6 + bosses * 60 + stagesCleared * 60 + bestChain / 3 + (int)(Math.Min(seconds, 1800) / 12));

        /// <summary>Add XP; returns how many levels were gained (each one is worth an egg).</summary>
        public static int Add(SaveData s, int xp)
        {
            int up = 0; s.xp += Math.Max(0, xp);
            while (s.xp >= Need(s.level)) { s.xp -= Need(s.level); s.level++; s.eggs++; up++; }
            return up;
        }

        public static float Progress(SaveData s) => Math.Min(1f, s.xp / (float)Need(s.level));
    }

    public sealed class HatDef { public string Id, Name, Model; public Rarity Rarity; }

    /// <summary>Hats. Pure decoration, found in eggs that are earned by playing. They are never sold.</summary>
    public static class Hats
    {
        public static readonly List<HatDef> All = new List<HatDef>
        {
            new HatDef { Id = "party", Name = "Party Hat", Rarity = Rarity.Common }, new HatDef { Id = "cone", Name = "Traffic Cone", Rarity = Rarity.Common },
            new HatDef { Id = "flower", Name = "Flower", Rarity = Rarity.Common }, new HatDef { Id = "propeller", Name = "Propeller Cap", Rarity = Rarity.Common },
            new HatDef { Id = "mushroom", Name = "Mushroom Cap", Rarity = Rarity.Common }, new HatDef { Id = "chef", Name = "Chef's Hat", Rarity = Rarity.Common },
            new HatDef { Id = "cowboy", Name = "Cowboy Hat", Rarity = Rarity.Common }, new HatDef { Id = "santa", Name = "Red Winter Hat", Rarity = Rarity.Common },
            new HatDef { Id = "headphones", Name = "Headphones", Rarity = Rarity.Rare }, new HatDef { Id = "cat", Name = "Cat Ears", Rarity = Rarity.Common },
            new HatDef { Id = "top", Name = "Top Hat", Rarity = Rarity.Rare }, new HatDef { Id = "pirate", Name = "Pirate Hat", Rarity = Rarity.Rare },
            new HatDef { Id = "viking", Name = "Viking Helmet", Rarity = Rarity.Rare }, new HatDef { Id = "wizard", Name = "Wizard Hat", Rarity = Rarity.Rare },
            new HatDef { Id = "halo", Name = "Halo", Rarity = Rarity.Legendary }, new HatDef { Id = "ufo", Name = "Tiny UFO", Rarity = Rarity.Legendary },
            new HatDef { Id = "crown", Name = "Royal Crown", Rarity = Rarity.Legendary },
        };
        public static HatDef Get(string id) { foreach (var h in All) if (h.Id == id) return h; return null; }
        public static bool Owned(SaveData s, string id) => s.hats.Contains(id);
    }

    public enum EggPrize { Essence, Shards, Hat }
    public struct EggResult { public EggPrize Kind; public int Amount; public string Hat; public Rarity Rarity; }

    /// <summary>
    /// What is in an egg. Eggs come from playing (one per level, plus one a day for a rewarded video) and are never sold.
    /// The odds are the ones shown on the egg screen. A hat you already own is never drawn; when you own them all, eggs pay Essence.
    /// </summary>
    public static class Eggs
    {
        public const int HatPct = 45, ShardPct = 25, EssencePct = 30, SureHatEvery = 3;
        /// <summary>Among hats, by rarity: common, rare, legendary.</summary>
        public static readonly int[] HatOdds = { 72, 22, 6 };

        /// <summary>Open one egg. Every third egg without a hat is certain to hold one.</summary>
        public static EggResult Open(SaveData s, Rng r)
        {
            if (s.eggs > 0) s.eggs--;
            s.eggsOpened++;
            bool left = s.hats.Count < Hats.All.Count; int roll = r.Range(0, 100);
            if (left && (s.eggsSinceHat >= SureHatEvery - 1 || roll < HatPct)) { var h = PickHat(s, r); s.hats.Add(h.Id); s.eggsSinceHat = 0; return new EggResult { Kind = EggPrize.Hat, Hat = h.Id, Rarity = h.Rarity }; }
            s.eggsSinceHat++;
            if (roll < HatPct + ShardPct) { int n = r.Range(0, 100) < 20 ? 3 : 1; s.skinShards += n; return new EggResult { Kind = EggPrize.Shards, Amount = n, Rarity = n > 1 ? Rarity.Rare : Rarity.Common }; }
            int e = 25 + 5 * Math.Min(s.level, 30) + r.Range(0, 5) * 5; if (r.Range(0, 100) < 10) e *= 3; s.essence += e;
            return new EggResult { Kind = EggPrize.Essence, Amount = e, Rarity = Rarity.Common };
        }

        static HatDef PickHat(SaveData s, Rng r)
        {
            int sum = 0; foreach (var h in Hats.All) if (!s.hats.Contains(h.Id)) sum += Weight(h.Rarity);
            int t = r.Range(0, Math.Max(1, sum));
            foreach (var h in Hats.All) { if (s.hats.Contains(h.Id)) continue; t -= Weight(h.Rarity); if (t < 0) return h; }
            foreach (var h in Hats.All) if (!s.hats.Contains(h.Id)) return h;
            return Hats.All[0];
        }
        /// <summary>Odds are per rarity, shared by the hats in it.</summary>
        static int Weight(Rarity q) { int n = 0; foreach (var h in Hats.All) if (h.Rarity == q) n++; return HatOdds[(int)q] * 60 / Math.Max(1, n); }
    }

    /// <summary>What finishing a world pays on the spot: Essence every time, and an egg the first time.</summary>
    public static class WorldPrize
    {
        public static int Essence(int stage) => 15 * stage;
        public static (int eggs, int essence) Give(SaveData s, int stage, bool first)
        {
            int pay = Essence(stage), eggs = first ? 1 : 0; s.essence += pay; s.eggs += eggs; return (eggs, pay);
        }
    }

    /// <summary>
    /// The album: every creature, car and planet you have eaten, with up to three stars for how many. New stars pay Essence.
    /// </summary>
    public static class Album
    {
        public static readonly int[] StarAt = { 1, 40, 250 };
        public static readonly int[] StarPay = { 5, 15, 40 };
        /// <summary>Every this many stars bring an egg.</summary>
        public const int EggEvery = 10;

        public static long Count(SaveData s, string id) { foreach (var k in s.eaten) if (k.key == id) return k.value; return 0; }
        public static int Stars(long n) { int st = 0; foreach (int a in StarAt) if (n >= a) st++; return st; }
        /// <summary>Record meals; returns the star just reached (1-3), or 0.</summary>
        public static int Eat(SaveData s, string id, int n = 1)
        {
            foreach (var k in s.eaten) if (k.key == id) { int before = Stars(k.value); k.value += n; int now = Stars(k.value); return now > before ? Reward(s, now, now - before) : 0; }
            s.eaten.Add(new KeyValue { key = id, value = n }); return Reward(s, Stars(n), Stars(n));
        }
        static int Reward(SaveData s, int star, int gained)
        {
            if (star <= 0) return 0; s.essence += StarPay[star - 1]; int now = TotalStars(s); if (now / EggEvery > (now - gained) / EggEvery) s.eggs++; return star;
        }
        public static int TotalStars(SaveData s) { int t = 0; foreach (var k in s.eaten) t += Stars(k.value); return t; }
    }

    /// <summary>
    /// Hunts: one small order at a time during a run ("Eat 8 cars"). Finishing one pays at once and starts a feast, then the next
    /// arrives a few seconds later. They always ask for something that is around you right now.
    /// </summary>
    public sealed class Hunt
    {
        public enum What { Kind, Chain, Dash, Topple, Any }
        public What Goal; public string Kind, Text; public int Need, Have, Pay;
        public bool Done => Have >= Need;
        public float Progress => Math.Min(1f, Have / (float)Math.Max(1, Need));

        /// <summary>
        /// The n-th order of a run. <paramref name="around"/> lists the edible kinds nearby (id, plural name, how many).
        /// </summary>
        public static Hunt Next(int n, int stage, List<(string id, string name, int count)> around, Rng r)
        {
            int grow = Math.Min(n, 8), pay = 2 + stage + grow / 2; int roll = r.Range(0, 100);
            if (n % 4 == 3) return new Hunt { Goal = What.Chain, Need = Math.Min(90, 20 + 8 * grow), Text = "Chain {0} bites", Pay = pay + 4 };
            if (stage >= 2 && n % 4 == 1) return new Hunt { Goal = What.Topple, Need = 2 + grow / 2, Text = stage >= 5 ? "Swallow {0} moons or planets" : "Bring down {0} buildings", Pay = pay + 4 };
            var pick = new List<(string id, string name, int count)>(); foreach (var a in around) if (a.count >= 3) pick.Add(a);
            if (pick.Count == 0 || roll < 15) return new Hunt { Goal = What.Any, Need = 30 + 6 * grow, Text = "Eat {0} of anything", Pay = pay };
            var k = pick[r.Range(0, pick.Count)];
            return new Hunt { Goal = What.Kind, Kind = k.id, Need = Math.Max(4, Math.Min(8 + 2 * grow, k.count + 4)), Text = "Eat {0} " + k.name, Pay = pay };
        }

        public string Line => string.Format(Text, Need);
        /// <summary>True the moment it is completed.</summary>
        public bool Ate(string id) { if (Done || (Goal != What.Any && !(Goal == What.Kind && Kind == id))) return false; Have++; return Done; }
        public bool Chain(int combo) { if (Done || Goal != What.Chain || combo <= Have) return false; Have = combo; return Done; }
        public bool Toppled() { if (Done || Goal != What.Topple) return false; Have++; return Done; }
    }
}
