using System;
using System.Collections.Generic;

namespace OMX.Core
{
    /// <summary>The DNA strands that food carries. What you eat decides which mutations you're offered.</summary>
    public enum Dna { Flesh, Flora, Mineral, Volt, Toxin, Void, Alloy }

    public enum Rarity { Common, Rare, Legendary }

    /// <summary>Builds the player can lean into. Hybrids happen naturally because cards come from several strands.</summary>
    public enum Archetype { Predator, Titan, Parasite, Technophage, Cosmic }

    /// <summary>All the numbers a mutation can change. Values add per level, except Armor which stacks multiplicatively.</summary>
    public struct Stats
    {
        public float Speed, Turn, Reach, Biomass, Armor, MaxHealth, Regen, Thorns, Lure, Dash, Volt, Acid, Gravity, Spores, Sight, Bite;
        public float Cannon, Emp, Demolish, Quake, Stealth;   // Stage 2: the town

        public static Stats Base => new Stats { Speed = 6.5f, Turn = 7f, Reach = 1f, Biomass = 1f, MaxHealth = 100, Bite = 1f };

        public static Stats operator +(Stats a, Stats b) => new Stats
        {
            Speed = a.Speed + b.Speed, Turn = a.Turn + b.Turn, Reach = a.Reach + b.Reach, Biomass = a.Biomass + b.Biomass,
            Armor = 1f - (1f - a.Armor) * (1f - b.Armor), MaxHealth = a.MaxHealth + b.MaxHealth, Regen = a.Regen + b.Regen,
            Thorns = a.Thorns + b.Thorns, Lure = a.Lure + b.Lure, Dash = a.Dash + b.Dash, Volt = a.Volt + b.Volt, Acid = a.Acid + b.Acid,
            Gravity = a.Gravity + b.Gravity, Spores = a.Spores + b.Spores, Sight = a.Sight + b.Sight, Bite = a.Bite + b.Bite,
            Cannon = a.Cannon + b.Cannon, Emp = a.Emp + b.Emp, Demolish = a.Demolish + b.Demolish, Quake = a.Quake + b.Quake, Stealth = a.Stealth + b.Stealth,
        };
    }

    public sealed class MutationDef
    {
        public string Id, Name, Blurb, Part;
        public Dna Dna;
        public Rarity Rarity;
        public Archetype Archetype;
        public int MaxLevel = 3;
        public Stats PerLevel;
        /// <summary>Only offered after this flag is set (e.g. a boss infection).</summary>
        public string RequiresFlag;
    }

    /// <summary>The Stage 1 mutation catalogue. Every entry has a body part (Part) the creature grows and a real effect.</summary>
    public static class MutationCatalog
    {
        public static readonly List<MutationDef> All = new List<MutationDef>
        {
            // Predator
            new MutationDef { Id = "lashers", Name = "Grabby Tentacles", Part = "tentacles", Dna = Dna.Flesh, Rarity = Rarity.Common, Archetype = Archetype.Predator,
                Blurb = "Reach further. +35% bite range.", PerLevel = new Stats { Reach = 0.35f } },
            new MutationDef { Id = "maw", Name = "Second Mouth", Part = "maw", Dna = Dna.Flesh, Rarity = Rarity.Rare, Archetype = Archetype.Predator,
                Blurb = "Grow 25% faster and bite bosses harder.", PerLevel = new Stats { Biomass = 0.25f, Bite = 0.5f } },
            new MutationDef { Id = "siphons", Name = "Jet Boosters", Part = "siphons", Dna = Dna.Flora, Rarity = Rarity.Common, Archetype = Archetype.Predator,
                Blurb = "+12% speed and a stronger dash.", PerLevel = new Stats { Speed = 0.8f, Dash = 1f } },
            new MutationDef { Id = "eyes", Name = "Stalk Eyes", Part = "eyes", Dna = Dna.Flesh, Rarity = Rarity.Common, Archetype = Archetype.Predator, MaxLevel = 2,
                Blurb = "See further. Arrows point to rare food.", PerLevel = new Stats { Sight = 1f, Turn = 1f } },
            // Titan
            new MutationDef { Id = "plates", Name = "Tough Plates", Part = "plates", Dna = Dna.Mineral, Rarity = Rarity.Common, Archetype = Archetype.Titan,
                Blurb = "Take 18% less damage.", PerLevel = new Stats { Armor = 0.18f, MaxHealth = 10 } },
            new MutationDef { Id = "spines", Name = "Spiky Back", Part = "spines", Dna = Dna.Mineral, Rarity = Rarity.Common, Archetype = Archetype.Titan,
                Blurb = "Whoever bites you gets hurt.", PerLevel = new Stats { Thorns = 12 } },
            new MutationDef { Id = "bulk", Name = "Big Belly", Part = "bulk", Dna = Dna.Flesh, Rarity = Rarity.Common, Archetype = Archetype.Titan,
                Blurb = "+30 health, but a little slower.", PerLevel = new Stats { MaxHealth = 30, Speed = -0.3f } },
            // Parasite
            new MutationDef { Id = "acid", Name = "Acid Spit", Part = "acid", Dna = Dna.Toxin, Rarity = Rarity.Common, Archetype = Archetype.Parasite,
                Blurb = "Spits at the closest enemy.", PerLevel = new Stats { Acid = 1f } },
            new MutationDef { Id = "lure", Name = "Glow Lure", Part = "lure", Dna = Dna.Flora, Rarity = Rarity.Common, Archetype = Archetype.Parasite,
                Blurb = "Small food swims right to you.", PerLevel = new Stats { Lure = 1f } },
            new MutationDef { Id = "membrane", Name = "Healing Skin", Part = "membrane", Dna = Dna.Flora, Rarity = Rarity.Common, Archetype = Archetype.Parasite,
                Blurb = "Heal 2.5 health every second.", PerLevel = new Stats { Regen = 2.5f } },
            new MutationDef { Id = "spores", Name = "Baby Swarm", Part = "spores", Dna = Dna.Toxin, Rarity = Rarity.Legendary, Archetype = Archetype.Parasite, MaxLevel = 2,
                Blurb = "Your food can hatch into babies that hunt for you.", PerLevel = new Stats { Spores = 0.22f } },
            // Technophage (Stage 1 flavour: living electricity)
            new MutationDef { Id = "volt", Name = "Zap Organ", Part = "volt", Dna = Dna.Volt, Rarity = Rarity.Rare, Archetype = Archetype.Technophage,
                Blurb = "Zaps everything near you every few seconds.", PerLevel = new Stats { Volt = 1f } },
            new MutationDef { Id = "cilia", Name = "Swift Fringe", Part = "cilia", Dna = Dna.Volt, Rarity = Rarity.Common, Archetype = Archetype.Technophage,
                Blurb = "+8% speed and sharper turns.", PerLevel = new Stats { Turn = 2.5f, Speed = 0.5f } },
            // Cosmic seed
            new MutationDef { Id = "gravity", Name = "Gravity Pull", Part = "gravity", Dna = Dna.Void, Rarity = Rarity.Legendary, Archetype = Archetype.Cosmic, MaxLevel = 2,
                Blurb = "Small things spiral into your mouth.", PerLevel = new Stats { Gravity = 1f, Lure = 0.5f } },
            // Stage 2: what you eat in the town (Alloy from vehicles, the base and the substations)
            new MutationDef { Id = "hull", Name = "Steel Shell", Part = "hull", Dna = Dna.Alloy, Rarity = Rarity.Common, Archetype = Archetype.Titan, RequiresFlag = "stage2",
                Blurb = "15% less damage and +20 health.", PerLevel = new Stats { Armor = 0.15f, MaxHealth = 20 } },
            new MutationDef { Id = "railspine", Name = "Rail Cannon", Part = "railspine", Dna = Dna.Alloy, Rarity = Rarity.Rare, Archetype = Archetype.Technophage, RequiresFlag = "stage2",
                Blurb = "Shoots soldiers, tanks and buildings.", PerLevel = new Stats { Cannon = 1f } },
            new MutationDef { Id = "emp", Name = "Shock Pulse", Part = "emp", Dna = Dna.Volt, Rarity = Rarity.Rare, Archetype = Archetype.Technophage, RequiresFlag = "stage2",
                Blurb = "Freezes cars and helicopters around you.", PerLevel = new Stats { Emp = 1f, Volt = 0.3f } },
            new MutationDef { Id = "crusher", Name = "Crusher Jaws", Part = "crusher", Dna = Dna.Flesh, Rarity = Rarity.Common, Archetype = Archetype.Predator, RequiresFlag = "stage2",
                Blurb = "Buildings fall 45% faster.", PerLevel = new Stats { Demolish = 0.45f, Bite = 0.3f } },
            new MutationDef { Id = "stomp", Name = "Quake Dash", Part = "stomp", Dna = Dna.Mineral, Rarity = Rarity.Common, Archetype = Archetype.Titan, RequiresFlag = "stage2",
                Blurb = "Every dash shakes the ground and flips cars.", PerLevel = new Stats { Quake = 1f, Dash = 0.5f } },
            new MutationDef { Id = "chameleon", Name = "Sneaky Skin", Part = "chameleon", Dna = Dna.Flora, Rarity = Rarity.Common, Archetype = Archetype.Parasite, RequiresFlag = "stage2", MaxLevel = 2,
                Blurb = "The army notices you 35% slower.", PerLevel = new Stats { Stealth = 0.35f, Speed = 0.3f } },
            new MutationDef { Id = "reactor", Name = "Reactor Heart", Part = "reactor", Dna = Dna.Alloy, Rarity = Rarity.Legendary, Archetype = Archetype.Cosmic, MaxLevel = 1,
                RequiresFlag = "bastion_core", Blurb = "The Tank Crab's core: shots, shocks and a fiery glow.", PerLevel = new Stats { Cannon = 1f, Emp = 1f, MaxHealth = 40, Regen = 2 } },
            // Boss infection (the Matriarch's parting gift)
            new MutationDef { Id = "crown", Name = "Jelly Crown", Part = "crown", Dna = Dna.Void, Rarity = Rarity.Legendary, Archetype = Archetype.Parasite, MaxLevel = 1,
                RequiresFlag = "matriarch_infection", Blurb = "Her babies follow you now, and new ones keep hatching.", PerLevel = new Stats { Spores = 0.35f, MaxHealth = 25 } },
        };

        static Dictionary<string, MutationDef> _byId;
        public static MutationDef Get(string id)
        {
            if (_byId == null) { _byId = new Dictionary<string, MutationDef>(); foreach (var m in All) _byId[m.Id] = m; }
            return _byId.TryGetValue(id, out var d) ? d : null;
        }

        public static string DnaName(Dna d) => d switch
        {
            Dna.Flesh => "Flesh", Dna.Flora => "Flora", Dna.Mineral => "Mineral", Dna.Volt => "Volt", Dna.Toxin => "Toxin", Dna.Alloy => "Alloy", _ => "Void"
        };
    }
}
