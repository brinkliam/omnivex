using System.Collections.Generic;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// What stands where. Stages 2-5 share the town engine (chewable structures, collapse, credit, ducking, military) with
    /// their own layouts. The player is scaled into each world (see PlayerCreature.WorldScale) so the same size rules hold:
    ///   2  HARROWGATE         - a sunny small town with gardens, shops shaped like their food, parks and a fort.
    ///   3  KESSLER METROPOLIS - a neon megacity: arcologies, megatowers, skyrail docks, Aegis Command.
    ///   4  PLANET DEVOURER    - seen from low orbit: oceans, continents, city sprawls, mountain ranges, defence silos.
    ///   5  THE HUNGERING DARK - a star system: planets, galaxies, stars and nebulas, the Star King's throne.
    /// </summary>
    public sealed partial class Town
    {
        /// <summary>2 Harrowgate, 3 Kessler Metropolis, 4 Planet Devourer, 5 The Hungering Dark.</summary>
        public int Layout { get; private set; } = 2;

        public void BuildLayout(int seed, int layout)
        {
            Layout = layout;
            Build(seed);
        }

        static Zone Z(string name, Dna a, Dna b, uint tint, float danger, bool cover = false) => new Zone { Name = name, Primary = a, Secondary = b, Tint = Palette.Hex(tint), Danger = danger, Cover = cover };

        void SetupZones()
        {
            switch (Layout)
            {
                case 3:
                    _suburb = Z("Old Town", Dna.Flesh, Dna.Mineral, 0x2A2440, 0.4f); _midtown = Z("Neon Street", Dna.Volt, Dna.Flesh, 0x3A1A48, 0.6f); _downtown = Z("Money Hill", Dna.Mineral, Dna.Alloy, 0x1E2440, 0.7f); _plaza = Z("Central Station", Dna.Alloy, Dna.Volt, 0x30284A, 0.5f);
                    _park = Z("Hanging Gardens", Dna.Flora, Dna.Flesh, 0x14382E, 0.3f, true); _industrial = Z("Robot Docks", Dna.Alloy, Dna.Volt, 0x2A2A30, 0.7f); _base = Z("Mech Base", Dna.Alloy, Dna.Volt, 0x1A2A3A, 1f); _outskirts = Z("City Wall", Dna.Mineral, Dna.Flesh, 0x14141E, 0.3f);
                    break;
                case 4:
                    _suburb = Z("Green Plains", Dna.Flora, Dna.Flesh, 0x1E3A1E, 0.3f); _midtown = Z("The Coast", Dna.Flesh, Dna.Mineral, 0x2A3030, 0.5f); _downtown = Z("The Capital", Dna.Mineral, Dna.Alloy, 0x30302A, 0.7f); _plaza = Z("Space Tower", Dna.Volt, Dna.Mineral, 0x3A3424, 0.5f);
                    _park = Z("Jungle", Dna.Flora, Dna.Toxin, 0x103018, 0.2f, true); _industrial = Z("Volcano Land", Dna.Mineral, Dna.Volt, 0x3A2A20, 0.6f); _base = Z("Rocket Base", Dna.Alloy, Dna.Volt, 0x24303A, 1f); _outskirts = Z("The Ocean", Dna.Flesh, Dna.Toxin, 0x0A1A30, 0.3f);
                    break;
                case 5:
                    _suburb = Z("Ice Belt", Dna.Mineral, Dna.Void, 0x14182A, 0.4f); _midtown = Z("Asteroid Belt", Dna.Mineral, Dna.Volt, 0x1A1A24, 0.6f); _downtown = Z("Little Worlds", Dna.Volt, Dna.Void, 0x241A30, 0.7f); _plaza = Z("The Sun", Dna.Volt, Dna.Toxin, 0x3A2410, 0.6f);
                    _park = Z("Rainbow Nebula", Dna.Void, Dna.Flora, 0x201030, 0.3f, true); _industrial = Z("Spiral Galaxy", Dna.Alloy, Dna.Volt, 0x202830, 0.7f); _base = Z("Star King's Court", Dna.Void, Dna.Volt, 0x180A24, 1f); _outskirts = Z("Deep Space", Dna.Void, Dna.Mineral, 0x05050A, 0.3f);
                    break;
                default:
                    _suburb = Z("Sunny Suburbs", Dna.Flesh, Dna.Flora, 0x2A3B2A, 0.3f); _midtown = Z("Midtown", Dna.Flesh, Dna.Mineral, 0x30303C, 0.5f); _downtown = Z("Downtown", Dna.Mineral, Dna.Flesh, 0x2C2C3A, 0.6f); _plaza = Z("Town Square", Dna.Flesh, Dna.Mineral, 0x3A3446, 0.4f);
                    _park = Z("Green Park", Dna.Flora, Dna.Flesh, 0x1C3A24, 0.2f, true); _industrial = Z("Factory Row", Dna.Volt, Dna.Alloy, 0x3A3024, 0.6f); _base = Z("Army Base", Dna.Alloy, Dna.Flesh, 0x2E3424, 1f); _outskirts = Z("Farmland", Dna.Flora, Dna.Flesh, 0x1A2418, 0.2f);
                    break;
            }
        }

        void BuildWorld()
        {
            switch (Layout)
            {
                case 3: BuildCity(); break;
                case 4: BuildPlanet(); break;
                case 5: BuildSpace(); break;
                default: BuildTown(); break;
            }
        }

        // ---------------------------------------------------------------- helpers

        uint Pick(uint[] set) => set[_rng.Range(0, set.Length)];
        string Pick(string[] set) => set[_rng.Range(0, set.Length)];
        static Vector2 V(float x, float z) => new Vector2(x, z);
        /// <summary>The four sides of a block: which way is out, and how to turn something so that its front faces the street.</summary>
        static readonly Vector2[] Out = { new Vector2(0, -1), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(1, 0) };
        static readonly float[] Turn = { 0, 90, 180, -90 };
        static Vector2 Along(int side) => new Vector2(-Out[side].y, Out[side].x);
        /// <summary>A spot on the pavement of one side of a block: how far along it, how far from the middle.</summary>
        static Vector2 Kerb(Vector2 o, int side, float along, float outward = 17.1f) => o + Out[side] * outward + Along(side) * along;

        const float Y1 = 0.10f, Y2 = 0.115f, Y3 = 0.13f, Y4 = 0.145f;

        // ================================================================ STAGE 2: HARROWGATE

        static readonly uint[] Walls = { 0xFFD9A0, 0x9AD0F0, 0xF4A6B8, 0xBFE3A8, 0xFFF3DC, 0xE8A07A, 0xD8C4F0, 0xFFE27A };
        static readonly uint[] Roofs = { 0xD8543C, 0x4A78B8, 0x7A5AA8, 0x3E8A78, 0xC8643A, 0x5E6A84 };
        static readonly uint[] CarPaint = { 0xFF3B3B, 0x2F7BFF, 0xF6F8FF, 0x3A4054, 0xFFB92E, 0x22C08A, 0xFF7AC0, 0x7AD3FF };
        static readonly uint[] Tulips = { 0xFF5A7A, 0xFFD23C, 0xFF8A3C, 0xC86AFF, 0xFFFFFF, 0xFF7AC8 };
        static readonly string[] Houses = { "house_a", "house_b", "house_c" }, Shops = { "shop_burger", "shop_donut", "shop_icecream" }, Cars = { "car_sedan", "car_mini", "car_pickup", "car_van" };

        void Car(Vector2 c, float turn) => Drop(Pick(Cars), c, turn, 2.1f, Pick(CarPaint), 0xFFFFFF, 0.08f + 1.0f);
        void Flowers(Vector2 c, float size = 1) => Drop("flowers", c, _rng.Range(0f, 360f), size, Pick(Tulips));

        void SuburbBlock(Vector2 o, GroundBuilder g)
        {
            g.Round(o, 32.8f, 32.8f, 1.6f, Y1, Ink.Lawn(0x8FD05C));
            for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                {
                    var c = o + V(a * 7.7f, b * 8.7f); float face = b < 0 ? 0 : 180;
                    if (_rng.Chance(0.6f)) for (int s = 0; s < 4; s++) g.Rect(o + V(a * (2.4f + s * 4f), b * 8.2f), 2f, 15.6f, Y2, Ink.Lawn(0xA4DE70));   // freshly mown
                    g.Rect(V(c.x, o.y + b * 14.8f), 1.3f, 3.4f, Y3, Ink.Hard(0xF4E6D0));
                    g.Rect(o + V(a * 14.4f, b * 11.2f), 2.1f, 11f, Y3, Ink.Hard(0xDDD3C8));
                    Put("house", Pick(Houses), c, face, _rng.Range(0.86f, 0.97f), _rng.Range(0.92f, 1.06f), Pick(Walls), Pick(Roofs), 1.7f, 34, Dna.Flesh, 5.5f);
                    if (_rng.Chance(0.65f)) Car(o + V(a * 14.4f, b * _rng.Range(9.5f, 13.5f)), b < 0 ? 180 : 0);
                    AddTree(o + V(a * 1.9f, b * 13.6f)); if (_rng.Chance(0.5f)) AddTree(o + V(a * 14.6f, b * 4.2f), 0.85f);
                    Drop("mailbox", V(c.x + 1.5f, o.y + b * 16.0f), face);
                    Drop("bush", V(c.x - 3.4f, o.y + b * 14.2f), _rng.Range(0f, 360f), _rng.Range(0.7f, 1f)); Flowers(V(c.x + 3.2f, o.y + b * 14.3f));
                }
            Yard(o + V(-8, 0), g); Yard(o + V(8, 0), g);
            bool hedge = _rng.Chance(0.4f); for (int k = -3; k <= 3; k++) if (k != 0) Drop(hedge ? "hedge" : "fence", o + V(0, k * 4.05f), 90);
            for (int s = 0; s < 4; s++) Drop("lamp", Kerb(o, s, s % 2 == 0 ? -9 : 9), Turn[s]);
            Drop("hydrant", Kerb(o, _rng.Range(0, 4), _rng.Range(3f, 6f), 17.4f)); if (_rng.Chance(0.4f)) { int s = _rng.Range(0, 4); Drop("busstop", Kerb(o, s, 2, 16.6f), Turn[s]); }
        }

        /// <summary>What the neighbours have out the back.</summary>
        void Yard(Vector2 o, GroundBuilder g)
        {
            switch (_rng.Range(0, 5))
            {
                case 0: g.Round(o + V(-1, 0), 8.2f, 5.6f, 1.2f, Y3, Ink.Hard(0xEADFD0)); Drop("pool", o + V(-1, 0), 0, 0.92f); Drop("parasol", o + V(4.6f, 0.4f), 0, 1, Pick(Tulips)); break;
                case 1: Drop("trampoline", o + V(-3.2f, 0)); Drop("swingset", o + V(2.8f, 0.4f)); Flowers(o + V(-5.8f, 2.4f)); break;
                case 2: g.Round(o, 6, 5.2f, 1.6f, Y3, Ink.Soil(0xF6E2B0)); Drop("slide", o + V(0, -0.2f), 0, 1); Drop("bush", o + V(5.2f, 1.4f)); Drop("bench", o + V(-4.8f, 0), -90); break;
                case 3:
                    for (int r = 0; r < 4; r++) { g.Rect(o + V(0, -2.4f + r * 1.6f), 9, 0.9f, Y3, Ink.Soil(0xA8744A)); for (int k = 0; k < 3; k++) { if (r % 2 == 0) Flowers(o + V(-3 + k * 3, -2.4f + r * 1.6f), 0.8f); else Drop("bush", o + V(-3 + k * 3, -2.4f + r * 1.6f), 0, 0.5f); } }
                    break;
                default: Drop("parasol", o + V(-2.6f, -0.6f), 0, 1, Pick(Tulips)); Drop("tent", o + V(2.6f, 0.6f), _rng.Range(-40f, 40f), 1, 0xFF8A3C); AddTree(o + V(5.4f, -1.8f)); break;
            }
        }

        /// <summary>A little car park: painted bays, half of them taken.</summary>
        void Bays(Vector2 c, int n, GroundBuilder g, uint tar, float full = 0.5f)
        {
            float w = n * 1.75f; g.Round(c, w + 1.4f, 7.4f, 0.8f, Y2, Ink.Hard(tar));
            for (int i = 0; i <= n; i++) g.Rect(c + V(-w / 2 + i * 1.75f, 1.9f), 0.12f, 2.8f, Y3, Ink.Hard(0xFFFFFF));
            for (int i = 0; i < n; i++) if (_rng.Chance(full)) Car(c + V(-w / 2 + (i + 0.5f) * 1.75f, 1.8f), _rng.Chance(0.5f) ? 0 : 180);
            g.Dashes(c + V(-w / 2, -1.9f), c + V(w / 2, -1.9f), 0.14f, 1.2f, 0.9f, Y3, Ink.Hard(0xFFE9A8));
        }

        void StreetTree(Vector2 c, GroundBuilder g) { g.Round(c, 1.9f, 1.9f, 0.4f, Y3, Ink.Soil(0x9A6E48)); AddTree(c, 0.85f); }

        void MidtownBlock(Vector2 o, GroundBuilder g)
        {
            g.Round(o, 33, 33, 1.6f, Y1, Ink.Hard(0xDDD2C8));
            g.Round(o + V(-8.9f, 0), 16.4f, 31.5f, 1.4f, Y2, Ink.Lawn(0x93D060));
            Put("apartments", "apartments", o + V(-8.9f, 0.4f), 0, _rng.Range(0.9f, 1.0f), _rng.Range(0.74f, 0.95f), Pick(Walls), Pick(Roofs), 2.5f, 110, Dna.Flesh, 13.5f);
            Bays(o + V(8.6f, 0.9f), 8, g, 0x8C8E9C);
            int s = _rng.Range(0, 3);
            Put("shop", Shops[s], o + V(8.8f, -10.0f), 0, _rng.Range(0.92f, 1.0f), 1, Pick(Walls), Pick(Roofs), 1.9f, 46, Dna.Flesh, 6.2f);
            Put("shop", Shops[(s + 1 + _rng.Range(0, 2)) % 3], o + V(8.8f, 10.6f), 0, _rng.Range(0.92f, 1.0f), 1, Pick(Walls), Pick(Roofs), 1.9f, 46, Dna.Mineral, 6.6f);
            for (int k = -1; k <= 1; k += 2) { StreetTree(o + V(-15.4f, k * 14.8f), g); StreetTree(o + V(-2.2f, k * 14.8f), g); }
            Drop("bench", Kerb(o, 0, 6, 15.9f), 0); Drop("umbrella_cart", Kerb(o, 0, -4, 16.2f), 0); Flowers(o + V(-13.2f, -14.4f)); Flowers(o + V(-4.6f, -14.4f)); Drop("bush", o + V(-9, -14.6f));
            for (int k = 0; k < 4; k++) { Drop("lamp", Kerb(o, k, -8), Turn[k]); Drop("lamp", Kerb(o, k, 8), Turn[k]); }
            Drop("trafficlight", o + V(16.9f, -17.1f)); Drop("hydrant", Kerb(o, 3, 3, 17.4f)); Drop("crate", o + V(2.6f, 14.6f), 12); Drop("crate", o + V(1.4f, 14.2f), 40, 0.8f);
            if (_rng.Chance(0.45f)) Drop("billboard", Kerb(o, 2, 5, 15.4f), 0); int bus = _rng.Range(0, 4); Drop("busstop", Kerb(o, bus, 0, 16.5f), Turn[bus]);
        }

        void DowntownBlock(Vector2 o, GroundBuilder g)
        {
            g.Round(o, 33, 33, 1.6f, Y1, Ink.Hard(0xE6DAD0));
            for (int x = -3; x <= 3; x++) for (int z = -3; z <= 3; z++) if (((x + z) & 1) == 0) g.Rect(o + V(x * 4.5f, z * 4.5f), 4.5f, 4.5f, Y2, Ink.Hard(0xD6C8C4));
            Put("tower", "tower_a", o + V(-8.0f, -7.4f), 0, _rng.Range(0.92f, 1.04f), _rng.Range(0.78f, 1.0f), Pick(Walls), Pick(Roofs), 3.3f, 240, Dna.Mineral, 28f);
            Put("tower", "tower_b", o + V(8.2f, 8.2f), 0, _rng.Range(0.88f, 1.0f), _rng.Range(0.62f, 0.9f), Pick(Walls), Pick(Roofs), 3.3f, 220, Dna.Mineral, 24f);
            Put("shop", Pick(Shops), o + V(9.0f, -9.6f), 0, 0.94f, 1, Pick(Walls), Pick(Roofs), 1.9f, 46, Dna.Flesh, 6f);
            // a lunch-break square in the last corner
            var c = o + V(-8.2f, 9.2f); g.Disc(c, 5.6f, Y3, Ink.Hard(0xF4E4CC), Ink.Hard(0xE8A48A)); g.Hoop(c, 3.4f, 3.0f, Y4, Ink.Hard(0xE8A48A));
            for (int k = 0; k < 4; k++) { float a = k * 1.571f + 0.6f; Drop("parasol", c + V(Mathf.Cos(a), Mathf.Sin(a)) * 3.6f, 0, 1, Pick(Tulips)); }
            Drop("umbrella_cart", c, 0); for (int k = 0; k < 4; k++) StreetTree(c + V(k % 2 == 0 ? -6 : 6, k < 2 ? -5.4f : 5.4f), g);
            for (int k = 0; k < 4; k++) { Drop("lamp", Kerb(o, k, 0), Turn[k]); StreetTree(Kerb(o, k, 8.5f, 16.4f), g); }
            Drop("trafficlight", o + V(16.9f, -17.1f)); Drop("trafficlight", o + V(-16.9f, 17.1f), 180); Drop("hydrant", Kerb(o, 0, -4, 17.4f)); Drop("bench", Kerb(o, 0, 3, 16.2f), 0);
        }

        void PlazaBlock(Vector2 o, GroundBuilder g)
        {
            g.Round(o, 33, 33, 2, Y1, Ink.Hard(0xF0DFC8)); var c = o + V(0, -5f);
            g.Hoop(c, 11.4f, 10.4f, Y2, Ink.Hard(0xE0977A)); g.Hoop(c, 7.6f, 7.2f, Y2, Ink.Hard(0xE0977A));
            for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4; var u = V(Mathf.Cos(a), Mathf.Sin(a)); g.Path(new[] { c + u * 7.6f, c + u * 10.4f }, 1.1f, Y2, Ink.Hard(0xE8B49A)); Flowers(c + u * 5.2f, 1.1f); if (k % 2 == 1) Drop("bench", c + u * 9f, 90 - a * Mathf.Rad2Deg); }
            Put("hall", "hall", o + V(0, 10.6f), 0, 1, 1, 0xFFF3DC, 0x3EA08A, 2.8f, 150, Dna.Mineral, 10);
            Drop("fountain", c); Drop("statue", o + V(-12, -12.4f), 18); Drop("umbrella_cart", o + V(12, -12), -20);
            for (int k = 0; k < 6; k++) StreetTree(o + V(k < 3 ? -14.4f : 14.4f, -6 + (k % 3) * 6.6f), g);
            for (int k = 0; k < 4; k++) { Drop("lamp", Kerb(o, k, -9), Turn[k]); Drop("lamp", Kerb(o, k, 9), Turn[k]); }
            Drop("parasol", o + V(8.8f, -14), 0, 1, 0xFF5A7A); Drop("parasol", o + V(-6.6f, -14.2f), 0, 1, 0xFFD23C); Drop("hydrant", Kerb(o, 0, 0, 17.4f));
        }

        /// <summary>A loop path that wobbles like a real one.</summary>
        List<Vector2> Loop(Vector2 c, float r, float wob, int n = 40)
        {
            var l = new List<Vector2>(n); float p1 = _rng.Range(0f, 6.28f), p2 = _rng.Range(0f, 6.28f);
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; l.Add(c + V(Mathf.Cos(a), Mathf.Sin(a)) * r * (1 + wob * Mathf.Sin(a * 2 + p1) + wob * 0.6f * Mathf.Sin(a * 3 + p2))); }
            return l;
        }

        void ParkBlock(Vector2 o, GroundBuilder g)
        {
            g.Round(o, 33, 33, 3, Y1, Ink.Lawn(0x7CC850), Ink.Lawn(0x9CDC66));
            var pond = o + V(_rng.Range(-3.5f, 3.5f), _rng.Range(-2.5f, 3.5f)); float r = _rng.Range(4.4f, 5.6f), p1 = _rng.Range(0f, 6.28f);
            g.Blob(pond, a => r * (1 + 0.16f * Mathf.Sin(a * 2 + p1) + 0.09f * Mathf.Sin(a * 3 - p1)), Y2, Ink.Lake(0x2FA8D8), Ink.Lake(0x8CE8F4, 0.72f), 0.9f, Ink.Soil(0xF2DFAE), Y2);
            var loop = Loop(o, 11.6f, 0.06f); g.Path(loop, 1.7f, Y2, Ink.Soil(0xF0DEB0), true, Ink.Soil(0xD8BE86));
            for (int s = 0; s < 4; s++) { g.Path(new[] { o + Out[s] * 11.6f, o + Out[s] * 16.6f }, 1.7f, Y3, Ink.Soil(0xF0DEB0)); Drop("lamp", o + Out[s] * 13.2f + Along(s) * 1.6f, Turn[s] + 90); Drop("bench", o + Out[s] * 9.6f + Along(s) * 3, Turn[s] + 180); }
            Drop("duck", pond + V(-1.2f, 0.6f), 40, 0.8f, 0xFFFFFF, 0xFFFFFF, 0.3f); Drop("duck", pond + V(1.4f, -0.7f), 200, 0.6f, 0xFFFFFF, 0xFFFFFF, 0.24f);
            var play = o + V(-11.8f, 11.8f); g.Round(play, 7, 7, 1.6f, Y3, Ink.Soil(0xF6E2B0)); Drop("swingset", play + V(-0.6f, 1.6f), 0, 0.95f); Drop("slide", play + V(0.8f, -1.4f), 0, 0.95f);
            Drop("umbrella_cart", o + V(12.2f, -12.2f), 0); Drop("parasol", o + V(12.6f, 12), 0, 1, 0xFF5A7A); Drop("parasol", o + V(9.6f, 13.6f), 0, 1, 0x4AC8F0);
            for (int k = 0, made = 0; k < 90 && made < 17; k++)
            {
                var c = o + V(_rng.Range(-15.4f, 15.4f), _rng.Range(-15.4f, 15.4f)); float d = (c - o).magnitude;
                if ((c - pond).magnitude < r + 2 || Mathf.Abs(d - 11.6f) < 1.7f || (c - play).magnitude < 5 || Mathf.Min(Mathf.Abs(c.x - o.x), Mathf.Abs(c.y - o.y)) < 1.4f && d > 11) continue;
                AddTree(c); made++; if (made % 3 == 0) Drop("bush", c + V(1.8f, -0.8f)); if (made % 4 == 0) Flowers(c + V(-1.7f, -1));
            }
        }

        void IndustrialBlock(Vector2 o, GroundBuilder g)
        {
            g.Round(o, 33, 33, 1.6f, Y1, Ink.Hard(0xBDB4B2));
            var f = Put("factory", "factory", o + V(-1.6f, -7.8f), 0, 1, 1, Pick(Walls), Pick(Roofs), 2.6f, 150, Dna.Alloy, 9);
            f.Smoke = 2.2f; f.Stack = new Vector3(8.2f, 14.4f, 3.4f); f.StackCol = new Color(0.94f, 0.92f, 0.94f, 0.55f);
            for (int k = -1; k <= 1; k++)
            {
                var c = o + V(k * 10, 10.4f); g.Frame(c, 7.8f, 7.8f, 0.6f, 0.34f, Y2, Ink.Hard(0xFFC62E));
                Put("substation", "substation", c, 0, 1, 1, 0xFFFFFF, 0xFFFFFF, 1.6f, 40, Dna.Volt, 4);
            }
            Put("water tower", "watertower", o + V(13.6f, -11.4f), 0, 0.92f, 1, 0xFFFFFF, 0xFFFFFF, 1.9f, 60, Dna.Mineral, 9);
            // a railway siding through the yard
            for (float x = -15.6f; x < 16; x += 1.1f) g.Rect(o + V(x, 2.6f), 0.4f, 2.2f, Y2, Ink.Hard(0x7A5A44));
            g.Rect(o + V(0, 2.05f), 32, 0.16f, Y3, Ink.Hard(0x5E6274)); g.Rect(o + V(0, 3.15f), 32, 0.16f, Y3, Ink.Hard(0x5E6274));
            Drop("truck", o + V(-12.4f, 5.4f), 90, 3f, Pick(CarPaint), 0xFFFFFF, 1.5f); Drop("truck", o + V(12.4f, -3.4f), 0, 3f, Pick(CarPaint), 0xFFFFFF, 1.5f);
            for (int k = 0; k < 7; k++) Drop("crate", o + V(_rng.Range(10.6f, 15.6f), _rng.Range(-1f, 1.2f)), _rng.Range(0f, 90f), _rng.Range(0.8f, 1.3f));
            for (int k = 0; k < 3; k++) Drop("barrier", o + V(-13.4f + k * 3, 0.2f)); for (int s = 0; s < 4; s++) Drop("lamp", Kerb(o, s, 8), Turn[s]);
            Drop("hydrant", Kerb(o, 0, 12, 17.4f)); if (_rng.Chance(0.5f)) Drop("billboard", Kerb(o, 0, -11, 15.8f), 0);
        }

        void BaseBlock(Vector2 o, GroundBuilder g)
        {
            g.Round(o, 33, 33, 1.6f, Y1, Ink.Soil(0xCDBB84)); g.Rect(o + V(0, -2.6f), 7, 14, Y2, Ink.Hard(0xA6A498)); g.Dashes(o + V(0, 3.8f), o + V(0, -4.6f), 0.24f, 1.3f, 1, Y3, Ink.Hard(0xFFD23C));
            var pad = o + V(0, -10.2f); g.Disc(pad, 5.2f, Y3, Ink.Hard(0x9A9C96)); g.Hoop(pad, 4.6f, 4.15f, Y4, Ink.Hard(0xFFFFFF)); g.Rect(pad + V(-1.2f, 0), 0.55f, 3.4f, Y4, Ink.Hard(0xFFFFFF)); g.Rect(pad + V(1.2f, 0), 0.55f, 3.4f, Y4, Ink.Hard(0xFFFFFF)); g.Rect(pad, 2f, 0.55f, Y4, Ink.Hard(0xFFFFFF));
            Put("hangar", "hangar", o + V(0, 9.2f), 0, 1, 1, 0xFFFFFF, 0xFFFFFF, 2.8f, 170, Dna.Alloy, 8);
            Put("bunker", "bunker", o + V(-11, -10.4f), 0, 1, 1, 0xFFFFFF, 0xFFFFFF, 1.8f, 50, Dna.Alloy, 3.8f); Put("bunker", "bunker", o + V(11, -10.4f), 0, 1, 1, 0xFFFFFF, 0xFFFFFF, 1.8f, 50, Dna.Alloy, 3.8f);
            for (int k = 0; k < 3; k++) { Drop("tent", o + V(-13.6f + k * 3.1f, -1.4f), 0, 1.1f, 0x9AA85A); Drop("tent", o + V(7.4f + k * 3.1f, -1.4f), 0, 1.1f, 0x9AA85A); }
            for (int k = 0; k < 6; k++) Drop("crate", o + V(_rng.Range(-15f, -5f), _rng.Range(-5.4f, -3.8f)), _rng.Range(0f, 90f), _rng.Range(0.8f, 1.2f));
            for (int s = 0; s < 4; s++) { for (int k = -1; k <= 1; k++) if (k != 0) Drop("barrier", Kerb(o, s, k * 5.2f, 17.0f), Turn[s]); Drop("lamp", Kerb(o, s, 12), Turn[s]); }
        }

        // ================================================================ STAGE 3: KESSLER METROPOLIS

        static readonly uint[] Neon = { 0xFF3AE0, 0x3AF0FF, 0xFFE03A, 0x8A5AFF, 0x3AFF9A };
        static readonly uint[] NightWalls = { 0x4A3F7A, 0x2F5A8A, 0x6A3A6E, 0x35406E, 0x3A4A9A };
        static readonly string[] Arcades = { "arcade_a", "arcade_b" };

        void NeonLamp(Vector2 c, float turn, uint col)
        {
            var b = Drop("lamp_neon", c, turn, 1, col); var glow = GlowDisc(b.T, Palette.Hex(col), 5.2f, 0.55f); glow.localPosition = new Vector3(0, Y4 + 0.03f - b.Base.y, -1.4f);
        }

        void NeonBlockFloor(Vector2 o, GroundBuilder g, uint floor, uint line)
        {
            g.Round(o, 33, 33, 1.6f, Y1, Ink.Hard(floor, 0.75f)); g.Frame(o, 33, 33, 1.6f, 0.2f, Y2, Ink.Neon(line, 0.9f));
        }

        void OldKesslerBlock(Vector2 o, GroundBuilder g)
        {
            uint line = Pick(Neon); NeonBlockFloor(o, g, 0x57508A, line);
            g.Path(new[] { o + V(0, -16.2f), o + V(0, 16.2f) }, 4.4f, Y2, Ink.Hard(0x6A62A4, 0.9f)); g.Path(new[] { o + V(-16.2f, 0), o + V(16.2f, 0) }, 4.4f, Y2, Ink.Hard(0x6A62A4, 0.9f));
            for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                    Put("walk-up", "walkup", o + V(a * 9.2f, b * 9.2f), b < 0 ? 0 : (a < 0 ? 90 : -90), _rng.Range(0.92f, 1.04f), _rng.Range(0.7f, 1.0f), Pick(NightWalls), Pick(Neon), 2.2f, 70, Dna.Flesh, 11.5f);
            g.Disc(o, 2.6f, Y3, Ink.Neon(line, 0.5f), Ink.Hard(0x6A62A4)); Drop("holotree", o, 0, 1.1f, Pick(Neon));
            for (int k = 0; k < 4; k++) { Drop("vending", o + Out[k] * 5.6f + Along(k) * 1.6f, Turn[(k + 3) % 4], 1, Pick(Neon)); if (_rng.Chance(0.7f)) Drop("crate", o + Out[k] * 9 + Along(k) * 1.6f, 20); if (_rng.Chance(0.5f)) Drop("umbrella_cart", o + Out[k] * 12.4f - Along(k) * 1.2f, Turn[k]); }
            for (int s = 0; s < 4; s++) { NeonLamp(Kerb(o, s, 0), Turn[s], line); Drop("neonsign", Kerb(o, s, _rng.Chance(0.5f) ? 7 : -7, 16.6f), 0, 1, Pick(Neon)); }
        }

        void HoverBays(Vector2 c, int n, GroundBuilder g)
        {
            float w = n * 1.9f; g.Round(c, w + 1.2f, 6.6f, 0.8f, Y2, Ink.Hard(0x3A3866, 1));
            for (int i = 0; i <= n; i++) g.Rect(c + V(-w / 2 + i * 1.9f, 1.4f), 0.14f, 2.9f, Y3, Ink.Neon(0x7AF0FF, 0.8f));
            for (int i = 0; i < n; i++) if (_rng.Chance(0.55f)) Drop("hovercar", c + V(-w / 2 + (i + 0.5f) * 1.9f, 1.3f), _rng.Chance(0.5f) ? 0 : 180, 2.1f, Pick(Neon), 0xFFFFFF, 1.25f);
        }

        void NeonRowBlock(Vector2 o, GroundBuilder g)
        {
            uint line = Pick(Neon); NeonBlockFloor(o, g, 0x5A4C8E, line);
            Put("capsule hotel", "capsule", o + V(-9, 0.2f), 0, _rng.Range(0.96f, 1.06f), _rng.Range(0.9f, 1.2f), Pick(NightWalls), Pick(Neon), 2.9f, 170, Dna.Flesh, 22);
            int s = _rng.Range(0, 2); Put("arcade", Arcades[s], o + V(8.9f, -9.8f), 0, _rng.Range(0.94f, 1.0f), 1, Pick(NightWalls), Pick(Neon), 2.0f, 70, Dna.Volt, 8);
            Put("arcade", Arcades[1 - s], o + V(8.9f, 10.0f), 0, _rng.Range(0.94f, 1.0f), 1, Pick(NightWalls), Pick(Neon), 2.0f, 70, Dna.Volt, 8.5f);
            HoverBays(o + V(8.7f, 0.3f), 6, g);
            for (int k = 0; k < 4; k++) { NeonLamp(Kerb(o, k, -8), Turn[k], line); NeonLamp(Kerb(o, k, 8), Turn[k], Pick(Neon)); Drop("neonsign", Kerb(o, k, 0, 16.4f), 0, 1.1f, Pick(Neon)); }
            Drop("vending", o + V(15.8f, -3.4f), -90, 1, Pick(Neon)); Drop("vending", o + V(15.8f, 4.2f), -90, 1, Pick(Neon)); Drop("umbrella_cart", Kerb(o, 0, 4, 16.3f)); Drop("trafficlight", o + V(16.9f, -17.1f)); Drop("holotree", o + V(0.4f, -14.6f), 0, 0.9f, Pick(Neon)); Drop("holotree", o + V(0.4f, 15), 0, 0.9f, Pick(Neon));
            if (_rng.Chance(0.5f)) Drop("billboard", Kerb(o, 2, 6, 15.6f), 0);
        }

        void FinancialBlock(Vector2 o, GroundBuilder g)
        {
            uint line = Pick(Neon); NeonBlockFloor(o, g, 0x4E5494, line);
            for (int k = -3; k <= 3; k++) { g.Rect(o + V(k * 4.8f, 0), 0.12f, 31, Y2, Ink.Neon(line, 0.28f)); g.Rect(o + V(0, k * 4.8f), 31, 0.12f, Y2, Ink.Neon(line, 0.28f)); }
            Put("megatower", "megatower", o + V(-7.4f, -7.0f), 0, _rng.Range(0.94f, 1.04f), _rng.Range(1.1f, 1.45f), Pick(NightWalls), line, 3.9f, 300, Dna.Mineral, 58);
            Put("tower", "neotower", o + V(8.4f, 8.4f), 0, _rng.Range(0.88f, 1.0f), _rng.Range(0.95f, 1.25f), Pick(NightWalls), Pick(Neon), 3.2f, 260, Dna.Mineral, 34);
            Put("arcade", Pick(Arcades), o + V(9.8f, -10), 0, 0.88f, 1, Pick(NightWalls), Pick(Neon), 2.0f, 70, Dna.Volt, 8);
            var c = o + V(-8.4f, 9.4f); g.Disc(c, 5.4f, Y3, Ink.Hard(0x6E74C0, 1)); g.Hoop(c, 5.4f, 5.1f, Y4, Ink.Neon(line)); g.Hoop(c, 3, 2.8f, Y4, Ink.Neon(Pick(Neon)));
            Drop("holotree", c, 0, 1.4f, Pick(Neon)); for (int k = 0; k < 5; k++) { float a = k * 1.257f; Drop(k % 2 == 0 ? "holotree" : "vending", c + V(Mathf.Cos(a), Mathf.Sin(a)) * 4.2f, 0, 0.9f, Pick(Neon)); }
            for (int k = 0; k < 4; k++) { NeonLamp(Kerb(o, k, -6), Turn[k], line); NeonLamp(Kerb(o, k, 9), Turn[k], line); }
            Drop("trafficlight", o + V(16.9f, -17.1f)); Drop("bench", Kerb(o, 0, 1, 16.2f), 0); Drop("neonsign", Kerb(o, 1, 2, 16.4f), 0, 1.1f, Pick(Neon));
        }

        void HubBlock(Vector2 o, GroundBuilder g)
        {
            NeonBlockFloor(o, g, 0x5C54A0, 0x3AF0FF); g.Hoop(o, 15.6f, 15.2f, Y2, Ink.Neon(0xFF3AE0)); g.Hoop(o, 14.4f, 14.2f, Y2, Ink.Neon(0x3AF0FF));
            Put("arcology", "arcology", o, 0, 1.0f, 1.35f, 0x3A4A9A, 0x3AF0FF, 4.3f, 420, Dna.Alloy, 80);
            for (int k = 0; k < 4; k++) { var c = o + V(k % 2 == 0 ? -14 : 14, k < 2 ? -14 : 14); Drop("holotree", c, 0, 1.3f, Pick(Neon)); NeonLamp(Kerb(o, k, -7), Turn[k], 0x3AF0FF); NeonLamp(Kerb(o, k, 7), Turn[k], 0xFF3AE0); Drop("vending", Kerb(o, k, 0, 15.9f), Turn[k], 1, Pick(Neon)); }
        }

        void GardensBlock(Vector2 o, GroundBuilder g)
        {
            g.Round(o, 33, 33, 3, Y1, Ink.Lawn(0x3FA88A), Ink.Lawn(0x5CD0A0)); g.Frame(o, 33, 33, 3, 0.2f, Y2, Ink.Neon(0x3AFF9A, 0.9f));
            Put("greenhouse", "greenhouse", o + V(0, 9.6f), 0, 1, 1, 0xFFFFFF, 0x3AFF9A, 1.9f, 60, Dna.Flora, 6);
            var pond = o + V(_rng.Range(-4f, 4f), -5.5f); float r = 4.8f, p1 = _rng.Range(0f, 6.28f);
            g.Blob(pond, a => r * (1 + 0.14f * Mathf.Sin(a * 2 + p1) + 0.08f * Mathf.Sin(a * 3 - p1)), Y2, Ink.Lake(0x2A5AE0), Ink.Lake(0x7AE0FF, 0.7f), 0.5f, Ink.Neon(0x7AF0FF, 0.7f), Y2);
            var loop = Loop(o + V(0, -5), 9.4f, 0.05f); g.Path(loop, 1.3f, Y2, Ink.Hard(0x6E74C0, 0.8f), true, Ink.Neon(0xFF8AF0, 0.7f));
            for (int k = 0, made = 0; k < 70 && made < 14; k++)
            {
                var c = o + V(_rng.Range(-15f, 15f), _rng.Range(-15f, 3f)); if ((c - pond).magnitude < r + 1.6f || Mathf.Abs((c - o - V(0, -5)).magnitude - 9.4f) < 1.5f) continue;
                if (_rng.Chance(0.55f)) Drop("holotree", c, _rng.Range(0f, 360f), _rng.Range(0.8f, 1.2f), Pick(Neon)); else AddTree(c); made++; if (made % 3 == 0) Drop("flowers", c + V(1.6f, -0.8f), 0, 1.1f, Pick(Neon));
            }
            for (int s = 0; s < 4; s++) { NeonLamp(Kerb(o, s, 6), Turn[s], 0x3AFF9A); Drop("bench", Kerb(o, s, -3, 15.6f), Turn[s] + 180); }
        }

        void DocksBlock(Vector2 o, GroundBuilder g)
        {
            NeonBlockFloor(o, g, 0x4C4C78, 0xFFC62E); for (int k = 0; k < 9; k++) g.Rect(o + V(-14 + k * 3.5f, 0.4f), 0.9f, 2.6f, Y2, Ink.Neon(0xFFC62E, 0.35f), 40);
            Put("cargo crane", "crane", o + V(-10.4f, -7.6f), 0, 1, 1.05f, 0xC8A03A, 0xFFE03A, 2.8f, 120, Dna.Alloy, 14);
            Put("container stack", "containers", o + V(6.2f, -10.4f), 0, 1, 1, 0xFFFFFF, 0xFFFFFF, 2.0f, 80, Dna.Alloy, 7);
            var f = Put("fusion plant", "fusion", o + V(0, 9.6f), 0, 1, 1, 0x4A5AB0, 0xFF5AE0, 3.0f, 260, Dna.Volt, 12); f.Smoke = 2; f.Stack = new Vector3(-8.2f, 9.6f, 0); f.StackCol = new Color(0.8f, 0.75f, 1f, 0.5f);
            for (int k = 0; k < 8; k++) Drop("crate", o + V(_rng.Range(-3f, 14f), _rng.Range(-4.6f, -2.4f)), _rng.Range(0f, 90f), _rng.Range(0.9f, 1.4f));
            Drop("truck", o + V(12.4f, 1.6f), 90, 3f, Pick(Neon), 0xFFFFFF, 1.5f); Drop("hovercar", o + V(-13, 1.8f), 70, 2.1f, Pick(Neon), 0xFFFFFF, 1.25f); for (int s = 0; s < 4; s++) { NeonLamp(Kerb(o, s, 7), Turn[s], 0xFFC62E); Drop("barrier", Kerb(o, s, -7, 16.8f), Turn[s]); }
        }

        void AegisBlock(Vector2 o, GroundBuilder g)
        {
            NeonBlockFloor(o, g, 0x3E5088, 0x3AF0FF); var pad = o + V(0, -8.6f); g.Disc(pad, 5.8f, Y2, Ink.Hard(0x5A74B8, 0.6f)); g.Hoop(pad, 5.4f, 5.0f, Y3, Ink.Neon(0x3AF0FF)); for (int k = 0; k < 4; k++) { float a = k * 1.571f; g.Path(new[] { pad + V(Mathf.Cos(a), Mathf.Sin(a)) * 1.6f, pad + V(Mathf.Cos(a), Mathf.Sin(a)) * 4.2f }, 0.5f, Y3, Ink.Neon(0xFFFFFF, 0.8f)); }
            Put("mech hangar", "mechhangar", o + V(0, 8.8f), 0, 0.98f, 0.9f, 0x2F5A8A, 0x3AF0FF, 3.2f, 300, Dna.Alloy, 12);
            Put("shield pylon", "pylon", o + V(-11, -9.4f), 0, 1, 1.1f, 0x4A7AD0, 0x3AF0FF, 2.4f, 110, Dna.Volt, 22); Put("shield pylon", "pylon", o + V(11, -9.4f), 0, 1, 1.1f, 0x4A7AD0, 0x3AF0FF, 2.4f, 110, Dna.Volt, 22);
            for (int s = 0; s < 4; s++) { for (int k = -1; k <= 1; k += 2) Drop("barrier", Kerb(o, s, k * 4.4f, 16.9f), Turn[s]); NeonLamp(Kerb(o, s, 10), Turn[s], 0x3AF0FF); }
            for (int k = 0; k < 6; k++) Drop("crate", o + V(_rng.Range(-15f, 15f), _rng.Range(-2.4f, -0.6f)), _rng.Range(0f, 90f), 1.1f);
        }
    }
}
