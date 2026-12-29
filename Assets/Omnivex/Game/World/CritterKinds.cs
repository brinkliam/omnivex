using System.Collections.Generic;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    public enum Brain { Drift, Skittish, Predator, Lancer, Anchored, Morsel, Ally, Shooter, Ram, Flyer, Artillery }

    /// <summary>How a body moves: which procedural animation its sculpted mesh plays.</summary>
    public enum Gait { Float, Swim, Walk, Drive, Air, Spin, Sway }

    public sealed class CritterKind
    {
        public string Id, Name;
        public Dna Dna;
        public Brain Brain;
        public float Speed = 3f, Turn = 4f;
        public float Damage;              // per bite, scaled by size ratio
        public float EatRatio = 0.92f;    // must be this much smaller than the player to be swallowed
        public float HpPerArea = 10f;
        public bool Rare;
        public float ContactDamage;       // hurts the eater (Toxbloom) / brushes (Voltling)
        public float Altitude;            // flyers hover this high
        public float Value;               // fixed biomass (town things have real-world sizes)
        public float Size;                // fixed radius (town things); 0 = relative to the player
        public bool Military;

        // ---- looks
        /// <summary>Sculpted bodies in the model pack; one is picked at random each spawn.</summary>
        public string[] Models;
        /// <summary>What the same thing looks like in the neon city (hover cars instead of hatchbacks).</summary>
        public string[] CityModels;
        public Gait Gait = Gait.Float;
        public uint[] Paint = { 0xFFFFFF }, Paint2 = { 0xFFFFFF };
        /// <summary>Jaw hinge (y, z) inside the model; zero means the mouth doesn't open.</summary>
        public Vector2 Jaw;
        public float Sway = 0.14f;        // tail swing
        public float Lift;                // floats this many radii above the ground
        public float Fat = 1f;            // drawn this much bigger than its radius (thin things read too small otherwise)
        /// <summary>The first world this lives in (1-5), for the collection album.</summary>
        public int World = 1;
    }

    public static class Kinds
    {
        static readonly uint[] Clothes = { 0xFF5A4A, 0x4A8CFF, 0xFFC93A, 0x4AD07A, 0xC06AFF, 0xFF8F3A, 0xFFFFFF, 0xFF6FB0 };
        static readonly uint[] Paints = { 0xFF3B3B, 0x2F7BFF, 0xF6F8FF, 0x33384A, 0xFFB92E, 0x22C08A, 0xFF7AC0, 0x7AD3FF };
        static readonly uint[] Neons = { 0xFF3AB0, 0x2FE0FF, 0xFFD23A, 0x8A5AFF, 0x3AFF9A, 0xFF6A3A };

        // ---- Stage 1a: the micro world
        public static readonly CritterKind Driftspore = new CritterKind { Id = "driftspore", Name = "Sprout", Dna = Dna.Flora, Brain = Brain.Drift, Speed = 0.7f, Models = new[] { "driftspore" }, Gait = Gait.Spin, Lift = 0.25f };
        public static readonly CritterKind Glimmermite = new CritterKind { Id = "glimmermite", Name = "Bug", Dna = Dna.Flesh, Brain = Brain.Skittish, Speed = 4.6f, Turn = 7, Models = new[] { "glimmermite" }, Gait = Gait.Swim, Sway = 0.18f, Lift = 0.2f };
        public static readonly CritterKind Shellbit = new CritterKind { Id = "shellbit", Name = "Snail", Dna = Dna.Mineral, Brain = Brain.Drift, Speed = 1.2f, EatRatio = 0.78f, HpPerArea = 30, Models = new[] { "shellbit" }, Gait = Gait.Walk };
        public static readonly CritterKind Voltling = new CritterKind { Id = "voltling", Name = "Spark", Dna = Dna.Volt, Brain = Brain.Skittish, Speed = 3.8f, Turn = 10, ContactDamage = 4, Models = new[] { "voltling" }, Gait = Gait.Spin, Lift = 0.35f };
        public static readonly CritterKind Toxbloom = new CritterKind { Id = "toxbloom", Name = "Poison Flower", Dna = Dna.Toxin, Brain = Brain.Anchored, Speed = 0, ContactDamage = 7, Models = new[] { "toxbloom" }, Gait = Gait.Sway };
        public static readonly CritterKind Amoeba = new CritterKind { Id = "amoeba", Name = "Amoeba", Dna = Dna.Flesh, Brain = Brain.Predator, Speed = 3.8f, Turn = 3.2f, Damage = 14, HpPerArea = 20, EatRatio = 1.0f, Models = new[] { "amoeba" }, Gait = Gait.Float, Fat = 1.08f };

        // ---- Stage 1b: the fish years (the pond grows up at evolution PondFishAt, halfway to its boss)
        public const int PondFishAt = 6;
        public static readonly CritterKind Minnow = new CritterKind { Id = "minnow", Name = "Minnow", Dna = Dna.Flesh, Brain = Brain.Skittish, Speed = 4.8f, Turn = 7, Models = new[] { "minnow" }, Gait = Gait.Swim, Sway = 0.2f, Lift = 0.5f, Fat = 1.1f };
        public static readonly CritterKind Shrimp = new CritterKind { Id = "shrimp", Name = "Shrimp", Dna = Dna.Mineral, Brain = Brain.Skittish, Speed = 2.6f, Turn = 6, EatRatio = 0.8f, HpPerArea = 26, Models = new[] { "shrimp" }, Gait = Gait.Swim, Sway = 0.1f, Fat = 1.1f };
        public static readonly CritterKind Jelly = new CritterKind { Id = "jelly", Name = "Jellyfish", Dna = Dna.Toxin, Brain = Brain.Drift, Speed = 0.6f, ContactDamage = 6, Models = new[] { "jelly" }, Gait = Gait.Float, Sway = 0.07f, Lift = 0.9f };
        public static readonly CritterKind Glowfish = new CritterKind { Id = "glowfish", Name = "Glowfish", Dna = Dna.Volt, Brain = Brain.Skittish, Speed = 4f, Turn = 8, ContactDamage = 3, Models = new[] { "glowfish" }, Gait = Gait.Swim, Lift = 0.5f };
        public static readonly CritterKind KelpPod = new CritterKind { Id = "kelppod", Name = "Leaf Fish", Dna = Dna.Flora, Brain = Brain.Drift, Speed = 0.5f, Models = new[] { "kelppod" }, Gait = Gait.Spin };
        public static readonly CritterKind Snapjaw = new CritterKind { Id = "snapjaw", Name = "Piranha", Dna = Dna.Flesh, Brain = Brain.Predator, Speed = 4.4f, Turn = 3.4f, Damage = 16, HpPerArea = 22, EatRatio = 1.0f, Models = new[] { "snapjaw" }, Gait = Gait.Swim, Sway = 0.16f, Jaw = new Vector2(-0.1f, 0.0f), Lift = 0.3f, Fat = 1.12f };
        public static readonly CritterKind Lancer = new CritterKind { Id = "lancer", Name = "Sword Eel", Dna = Dna.Volt, Brain = Brain.Lancer, Speed = 3.2f, Turn = 2.5f, Damage = 22, HpPerArea = 20, EatRatio = 1.0f, Models = new[] { "lancer" }, Gait = Gait.Swim, Sway = 0f, Lift = 0.3f };
        public static readonly CritterKind Gulper = new CritterKind { Id = "gulper", Name = "Gulper", Dna = Dna.Void, Brain = Brain.Skittish, Speed = 3.3f, Turn = 2.2f, Rare = true, HpPerArea = 16, EatRatio = 1.1f, Models = new[] { "gulper" }, Gait = Gait.Swim, Lift = 0.4f, Fat = 1.15f };
        public static readonly CritterKind Brood = new CritterKind { Id = "brood", Name = "Purple Piranha", Dna = Dna.Void, Brain = Brain.Predator, Speed = 5.4f, Turn = 5, Damage = 9, HpPerArea = 30, Models = new[] { "brood" }, Gait = Gait.Swim, Sway = 0.16f, Jaw = new Vector2(-0.1f, 0.0f), Lift = 0.3f };

        public static readonly CritterKind Morsel = new CritterKind { Id = "morsel", Name = "Food", Dna = Dna.Flesh, Brain = Brain.Morsel, Speed = 0.4f, EatRatio = 99f, Models = new[] { "morsel" }, Gait = Gait.Spin, Lift = 0.5f, World = 0 };
        public static readonly CritterKind Spawnling = new CritterKind { Id = "spawnling", Name = "Helper", Dna = Dna.Toxin, Brain = Brain.Ally, Speed = 7f, Turn = 9, Damage = 10, HpPerArea = 30, Models = new[] { "spawnling" }, Gait = Gait.Swim, Lift = 0.2f, World = 0 };

        // ---- Stage 2: Harrowgate. Real-world sizes, so you feel yourself outgrow the town.
        public static readonly CritterKind Townsfolk = new CritterKind { Id = "townsfolk", Name = "Townsfolk", Dna = Dna.Flesh, Brain = Brain.Skittish, Speed = 2.6f, Turn = 8, Size = 0.32f, Value = 2.2f, HpPerArea = 20, Models = new[] { "person_a", "person_b", "person_c", "person_d", "person_e", "person_f" }, Gait = Gait.Walk, Paint = Clothes, Fat = 1.35f, World = 2 };
        public static readonly CritterKind Car = new CritterKind { Id = "car", Name = "Car", Dna = Dna.Alloy, Brain = Brain.Skittish, Speed = 5.5f, Turn = 2.6f, Size = 1.05f, Value = 9, HpPerArea = 20, Models = new[] { "car_sedan", "car_mini", "car_pickup", "car_van", "car_taxi" }, CityModels = new[] { "hovercar", "hovercar", "hovercar", "car_taxi", "car_van" }, Gait = Gait.Drive, Paint = Paints, World = 2 };
        public static readonly CritterKind Truck = new CritterKind { Id = "truck", Name = "Truck", Dna = Dna.Alloy, Brain = Brain.Skittish, Speed = 4.2f, Turn = 1.8f, Size = 1.5f, Value = 18, HpPerArea = 22, Models = new[] { "truck" }, Gait = Gait.Drive, Paint = Paints, World = 2 };
        public static readonly CritterKind Dog = new CritterKind { Id = "dog", Name = "Dog", Dna = Dna.Flesh, Brain = Brain.Skittish, Speed = 4.2f, Turn = 9, Size = 0.3f, Value = 2.5f, HpPerArea = 20, Models = new[] { "dog" }, Gait = Gait.Walk, Fat = 1.3f, World = 2 };
        public static readonly CritterKind Chicken = new CritterKind { Id = "chicken", Name = "Chicken", Dna = Dna.Flora, Brain = Brain.Skittish, Speed = 3.2f, Turn = 10, Size = 0.24f, Value = 1.8f, HpPerArea = 20, Models = new[] { "chicken" }, Gait = Gait.Walk, Fat = 1.3f, World = 2 };
        public static readonly CritterKind Pig = new CritterKind { Id = "pig", Name = "Pig", Dna = Dna.Flesh, Brain = Brain.Skittish, Speed = 2.8f, Turn = 5, Size = 0.46f, Value = 4.5f, HpPerArea = 22, Models = new[] { "pig" }, Gait = Gait.Walk, Fat = 1.2f, World = 2 };
        public static readonly CritterKind Sheep = new CritterKind { Id = "sheep", Name = "Sheep", Dna = Dna.Flora, Brain = Brain.Skittish, Speed = 2.8f, Turn = 5, Size = 0.48f, Value = 4.5f, HpPerArea = 22, Models = new[] { "sheep" }, Gait = Gait.Walk, Fat = 1.2f, World = 2 };
        public static readonly CritterKind Cow = new CritterKind { Id = "cow", Name = "Cow", Dna = Dna.Flesh, Brain = Brain.Skittish, Speed = 1.8f, Turn = 3, Size = 0.75f, Value = 8, HpPerArea = 24, Models = new[] { "cow" }, Gait = Gait.Walk, Fat = 1.15f, World = 2 };
        public static readonly CritterKind Deer = new CritterKind { Id = "deer", Name = "Deer", Dna = Dna.Flora, Brain = Brain.Skittish, Speed = 5.2f, Turn = 6, Size = 0.55f, Value = 5, HpPerArea = 20, Models = new[] { "deer" }, Gait = Gait.Walk, Fat = 1.2f, World = 2 };
        // ---- Stage 3: the neon city
        public static readonly CritterKind Robot = new CritterKind { Id = "robot", Name = "Robot", Dna = Dna.Volt, Brain = Brain.Skittish, Speed = 2.8f, Turn = 7, Size = 0.36f, Value = 3.2f, HpPerArea = 22, Models = new[] { "robot" }, Gait = Gait.Walk, Paint = Neons, Fat = 1.35f, World = 3 };
        // ---- Stage 4: a whole planet of wildlife, sized to you like the pond prey were
        public static readonly CritterKind Elephant = new CritterKind { Id = "elephant", Name = "Elephant", Dna = Dna.Flesh, Brain = Brain.Skittish, Speed = 2.4f, Turn = 3, HpPerArea = 24, Models = new[] { "elephant" }, Gait = Gait.Walk, Fat = 1.15f, World = 4 };
        public static readonly CritterKind Giraffe = new CritterKind { Id = "giraffe", Name = "Giraffe", Dna = Dna.Flora, Brain = Brain.Skittish, Speed = 4.0f, Turn = 5, Models = new[] { "giraffe" }, Gait = Gait.Walk, Fat = 1.25f, World = 4 };
        public static readonly CritterKind Whale = new CritterKind { Id = "whale", Name = "Whale", Dna = Dna.Flesh, Brain = Brain.Skittish, Speed = 3.0f, Turn = 2.4f, HpPerArea = 22, Models = new[] { "whale" }, Gait = Gait.Swim, Sway = 0.05f, Fat = 1.2f, World = 4 };
        public static readonly CritterKind Airliner = new CritterKind { Id = "airliner", Name = "Airliner", Dna = Dna.Alloy, Brain = Brain.Skittish, Speed = 5.0f, Turn = 2.2f, Models = new[] { "airliner" }, Gait = Gait.Air, Paint = Paints, Lift = 2.2f, Fat = 1.25f, World = 4 };
        public static readonly CritterKind Balloon = new CritterKind { Id = "balloon", Name = "Hot-Air Balloon", Dna = Dna.Flora, Brain = Brain.Drift, Speed = 1.0f, Models = new[] { "balloon" }, Gait = Gait.Float, Paint = Paints, Lift = 1.6f, Fat = 1.25f, World = 4 };
        // ---- Stage 5: small worlds, comets and rocks drift between the big bodies
        public static readonly CritterKind Planetoid = new CritterKind { Id = "planetoid", Name = "Little World", Dna = Dna.Mineral, Brain = Brain.Drift, Speed = 0.8f, Models = new[] { "lil_earth", "lil_mars", "lil_ice", "lil_candy", "lil_saturn" }, Gait = Gait.Float, Paint = new uint[] { 0xFFC86A, 0xFF8AC8, 0x8AE0FF, 0xC8A0FF }, Fat = 1.05f, World = 5 };
        public static readonly CritterKind Comet = new CritterKind { Id = "comet", Name = "Comet", Dna = Dna.Volt, Brain = Brain.Skittish, Speed = 4.2f, Turn = 3, Models = new[] { "comet" }, Gait = Gait.Swim, Sway = 0.08f, World = 5 };
        public static readonly CritterKind Asteroid = new CritterKind { Id = "asteroid", Name = "Asteroid", Dna = Dna.Mineral, Brain = Brain.Drift, Speed = 1.1f, EatRatio = 0.85f, HpPerArea = 20, Models = new[] { "asteroid_a", "asteroid_b" }, Gait = Gait.Spin, World = 5 };
        public static readonly CritterKind StarSeed = new CritterKind { Id = "starseed", Name = "Baby Star", Dna = Dna.Volt, Brain = Brain.Drift, Speed = 0.9f, Models = new[] { "starseed" }, Gait = Gait.Spin, Paint = new uint[] { 0xFFE05A, 0xFF9AE0, 0x7AF0FF, 0xB9FF7A }, World = 5 };

        // ---- the opposition
        public static readonly CritterKind Police = new CritterKind { Id = "police", Name = "Police Car", Dna = Dna.Alloy, Brain = Brain.Shooter, Speed = 6.5f, Turn = 2.8f, Size = 1.1f, Value = 12, Damage = 7, HpPerArea = 25, Military = true, Models = new[] { "police" }, Gait = Gait.Drive, World = 2 };
        public static readonly CritterKind Soldier = new CritterKind { Id = "soldier", Name = "Soldier", Dna = Dna.Flesh, Brain = Brain.Shooter, Speed = 2.6f, Turn = 6, Size = 0.36f, Value = 4, Damage = 3.5f, HpPerArea = 40, Military = true, Models = new[] { "soldier" }, Gait = Gait.Walk, Fat = 1.35f, World = 2 };
        public static readonly CritterKind Heli = new CritterKind { Id = "heli", Name = "Helicopter", Dna = Dna.Alloy, Brain = Brain.Flyer, Speed = 6f, Turn = 1.8f, Size = 1.6f, Value = 40, Damage = 9, HpPerArea = 22, Altitude = 9, EatRatio = 1.1f, Military = true, Models = new[] { "heli" }, Gait = Gait.Air, Fat = 1.15f, World = 2 };
        public static readonly CritterKind Tank = new CritterKind { Id = "tank", Name = "Tank", Dna = Dna.Alloy, Brain = Brain.Artillery, Speed = 1.8f, Turn = 1.4f, Size = 2.6f, Value = 70, Damage = 16, HpPerArea = 28, EatRatio = 0.95f, Military = true, Models = new[] { "tank_hull" }, Gait = Gait.Drive, World = 2 };
        public static readonly CritterKind Drone = new CritterKind { Id = "drone", Name = "Drone", Dna = Dna.Volt, Brain = Brain.Shooter, Speed = 5f, Turn = 5, Size = 0.5f, Value = 6, Damage = 4, HpPerArea = 30, Altitude = 4, Military = true, Models = new[] { "drone" }, Gait = Gait.Air, Fat = 1.3f, World = 3 };
        public static readonly CritterKind Jet = new CritterKind { Id = "jet", Name = "Fighter Jet", Dna = Dna.Alloy, Brain = Brain.Flyer, Speed = 7.5f, Turn = 1.8f, Size = 1.6f, Value = 40, Damage = 13, HpPerArea = 22, Altitude = 9, EatRatio = 1.1f, Military = true, Models = new[] { "jet" }, Gait = Gait.Air, Fat = 1.3f, World = 4 };
        public static readonly CritterKind Warden = new CritterKind { Id = "warden", Name = "Angry Sun", Dna = Dna.Volt, Brain = Brain.Flyer, Speed = 6f, Turn = 2f, Size = 1.6f, Value = 40, Damage = 14, HpPerArea = 22, Altitude = 9, EatRatio = 1.1f, Military = true, Models = new[] { "angry_sun" }, Gait = Gait.Air, Fat = 1.2f, World = 5 };
        public static readonly CritterKind Meteor = new CritterKind { Id = "meteor", Name = "Angry Meteor", Dna = Dna.Mineral, Brain = Brain.Shooter, Speed = 5f, Turn = 5, Size = 0.5f, Value = 6, Damage = 6, HpPerArea = 30, Altitude = 4, Military = true, Models = new[] { "angry_meteor" }, Gait = Gait.Air, Fat = 1.4f, World = 5 };

        public static bool IsMicro(CritterKind k) => k == Driftspore || k == Glimmermite || k == Shellbit || k == Voltling || k == Toxbloom || k == Amoeba;
        public static bool IsVehicle(CritterKind k) => k == Car || k == Truck;
        public static bool IsGunship(CritterKind k) => k == Heli || k == Jet || k == Warden;
        /// <summary>The flying gunner each world fields.</summary>
        public static CritterKind GunshipFor(int stage) => stage >= 5 ? Warden : stage == 4 ? Jet : Heli;
        /// <summary>The small, quick hunters each world fields. Nothing in space was built by anyone.</summary>
        public static CritterKind HunterFor(int stage) => stage >= 5 ? Meteor : Drone;
        public static bool IsHunter(CritterKind k) => k == Drone || k == Meteor;
        public static bool IsCivilian(CritterKind k) => !k.Military && k.World >= 2 && k.Brain != Brain.Morsel && k.Brain != Brain.Ally;

        /// <summary>"Eat 8 ..." wants more than one of them.</summary>
        public static string Plural(CritterKind k) => k == Glowfish || k == Shrimp || k == Sheep || k == Deer || k == Townsfolk || k == Jelly || k == KelpPod ? k.Name : k.Name + "s";

        public static readonly CritterKind[] Prey = { Driftspore, Glimmermite, Shellbit, Voltling, Toxbloom };

        /// <summary>Everything that can be collected in the album, in the order you meet it.</summary>
        public static readonly CritterKind[] All =
        {
            Driftspore, Glimmermite, Shellbit, Voltling, Toxbloom, Amoeba, Minnow, Shrimp, Jelly, Glowfish, KelpPod, Snapjaw, Lancer, Gulper, Brood,
            Townsfolk, Car, Truck, Dog, Chicken, Pig, Sheep, Cow, Deer, Police, Soldier, Heli, Tank,
            Robot, Drone, Elephant, Giraffe, Whale, Airliner, Balloon, Jet, Planetoid, Comet, Asteroid, StarSeed, Meteor, Warden,
        };

        public static CritterKind PreyFor(Dna d, Rng r, bool fish) => fish ? d switch
        {
            Dna.Flora => KelpPod,
            Dna.Flesh => Minnow,
            Dna.Mineral => Shrimp,
            Dna.Volt => Glowfish,
            Dna.Toxin => Jelly,
            _ => r.Chance(0.5f) ? Minnow : Shrimp,
        } : d switch
        {
            Dna.Flora => Driftspore,
            Dna.Flesh => Glimmermite,
            Dna.Mineral => Shellbit,
            Dna.Volt => Voltling,
            Dna.Toxin => Toxbloom,
            _ => Prey[r.Range(0, Prey.Length)],
        };
    }
}
