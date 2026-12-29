using System.Collections.Generic;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// STAGE 4 - PLANET DEVOURER. A whole sunny planet seen from low orbit: oceans with foaming coasts, rivers, jungles,
    /// deserts, ice caps, little towns with their roads, and clouds you can swallow. The coast is a soft field stored per
    /// ground vertex; the ground shader turns it into a crisp shoreline, a beach and shallows (see OMX_Ground _Coast).
    /// </summary>
    public sealed partial class Town
    {
        const float SeaCell = 3f; const int SeaN = 151;   // covers 225 units each way
        float[] _sea;
        /// <summary>Spots that must stay dry (x, z, radius): everything that has been built.</summary>
        readonly List<Vector3> _dry = new List<Vector3>();
        /// <summary>Harbours: spots that must be under water.</summary>
        readonly List<Vector3> _wet = new List<Vector3>();
        readonly List<Building> _clouds = new List<Building>();

        static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }

        /// <summary>0 far inland, 0.5 on the shoreline, 1 open ocean.</summary>
        float Sea(float x, float z)
        {
            float u = Mathf.Clamp(x / SeaCell + (SeaN - 1) * 0.5f, 0, SeaN - 1.001f), w = Mathf.Clamp(z / SeaCell + (SeaN - 1) * 0.5f, 0, SeaN - 1.001f); int i = (int)u, j = (int)w; u -= i; w -= j;
            int k = j * SeaN + i; return Mathf.Lerp(Mathf.Lerp(_sea[k], _sea[k + 1], u), Mathf.Lerp(_sea[k + SeaN], _sea[k + SeaN + 1], u), w);
        }

        public override bool IsWater(float x, float z) => Layout == 4 && _sea != null && Sea(x, z) > 0.53f;

        void BuildPlanet()
        {
            foreach (var kv in _blocks)
            {
                var o = V(kv.Key.Item1, kv.Key.Item2) * Pitch;
                switch (kv.Value)
                {
                    case BlockType.Suburb: Countryfolk(o); break;
                    case BlockType.Midtown: Seaside(o); break;
                    case BlockType.Downtown: Megacity(o); break;
                    case BlockType.Plaza: Spire(o); break;
                    case BlockType.Park: Jungle(o); break;
                    case BlockType.Industrial: Highlands(o); break;
                    default: DefenceGrid(o); break;
                }
            }
            Oceans(); Terrain(); Roads(); Wilds(); Clouds();
            Debug.Log("[OMX] Planet: " + Buildings.Count + " things to eat");
        }

        // ---------------------------------------------------------------- what people built

        Building Town4(Vector2 c, float size, float req, float value) => Put("town", "village", c, _rng.Range(0, 4) * 90, size, 1.15f, 0xFFFFFF, 0xFFFFFF, req, value, Dna.Flesh, 2.4f);

        void Countryfolk(Vector2 o)
        {
            for (int k = 0; k < 5; k++) { float a = k * 1.2566f + _rng.Range(-0.2f, 0.2f); var c = k == 0 ? o + V(_rng.Range(-2f, 2f), _rng.Range(-2f, 2f)) : o + V(Mathf.Cos(a), Mathf.Sin(a)) * _rng.Range(12f, 15f); Town4(c, _rng.Range(0.8f, 1.05f), 1.6f, 45); Fields(c, 3); }
        }

        void Fields(Vector2 c, int n)
        {
            for (int k = 0; k < n; k++) { float a = _rng.Range(0f, 6.28f); var p = c + V(Mathf.Cos(a), Mathf.Sin(a)) * _rng.Range(5.6f, 7.6f); if (Clear4(p, 2)) { Drop("farm", p, _rng.Range(0, 4) * 90, _rng.Range(0.9f, 1.2f), 0xFFFFFF, 0xFFFFFF, 0.02f); _dry.Add(new Vector3(p.x, p.y, 2.6f)); } }
        }

        void Seaside(Vector2 o)
        {
            Put("city sprawl", "citysprawl", o + V(-7.4f, 1), 0, _rng.Range(0.9f, 1.02f), 1.15f, 0xFFFFFF, 0xFFFFFF, 2.4f, 190, Dna.Flesh, 5); Put("suburbs", "village", o + V(9, 11), 90, 1.35f, 1.1f, 0xFFFFFF, 0xFFFFFF, 2.2f, 110, Dna.Flesh, 4);
            Put("port", "port", o + V(10, -9.5f), 0, 1, 1.2f, 0xFFFFFF, 0xFFFFFF, 1.9f, 80, Dna.Alloy, 3); _dry[_dry.Count - 1] = new Vector3(o.x + 9, o.y - 8.6f, 3.6f);
            _wet.Add(new Vector3(o.x + 19.5f, o.y - 14, 5)); _wet.Add(new Vector3(o.x + 11, o.y - 20, 5)); Fields(o + V(9, 2), 3); Boat(o + V(19, -12)); Boat(o + V(12, -19.5f));
        }

        void Boat(Vector2 c) => Drop("boat", c, _rng.Range(0f, 360f), _rng.Range(0.8f, 1.1f), 0xFFFFFF, 0xFFFFFF, -0.25f);

        void Megacity(Vector2 o)
        {
            Put("megacity", "megacity", o, _rng.Range(0, 2) * 180, _rng.Range(0.96f, 1.05f), _rng.Range(0.95f, 1.15f), 0xFFFFFF, 0xFFFFFF, 3.4f, 360, Dna.Mineral, 10);
            for (int k = 0; k < 4; k++) { var c = o + V(k % 2 == 0 ? -18.5f : 18.5f, k < 2 ? -18 : 18); Drop(_rng.Chance(0.5f) ? "farm" : "forest_b", c, 0, 1.1f, 0x5FBF5A); _dry.Add(new Vector3(c.x, c.y, 3)); }
        }

        void Spire(Vector2 o)
        {
            Put("space elevator", "elevator", o, 0, 1, 1.6f, 0xFFFFFF, 0xFFFFFF, 4.2f, 400, Dna.Volt, 90);
            for (int k = 0; k < 4; k++) { float a = k * 1.571f + 0.785f; Town4(o + V(Mathf.Cos(a), Mathf.Sin(a)) * 15.5f, 0.9f, 1.6f, 45); } for (int k = 0; k < 8; k++) { float a = k * 0.785f; Drop("palm", o + V(Mathf.Cos(a), Mathf.Sin(a)) * 9.4f, k * 50, 0.5f, 0xFFFFFF, 0xFFFFFF, 0.02f); }
        }

        void Jungle(Vector2 o)
        {
            Put("pyramid", "pyramid", o + V(_rng.Range(-6f, 6f), _rng.Range(-4f, 6f)), 0, 1.05f, 1.1f, 0xFFFFFF, 0xFFFFFF, 2.2f, 90, Dna.Mineral, 5);
            for (int k = 0; k < 70; k++) { var c = o + V(_rng.Range(-19f, 19f), _rng.Range(-19f, 19f)); if (Clear4(c, 1.6f)) { Drop(_rng.Chance(0.6f) ? "forest_a" : "forest_b", c, _rng.Range(0f, 360f), _rng.Range(0.9f, 1.35f), Pick(Wood), 0xFFFFFF, 0); if (k % 6 == 0) _dry.Add(new Vector3(c.x, c.y, 3)); } }
        }

        void Highlands(Vector2 o)
        {
            for (int k = 0; k < 3; k++)
            {
                float a = k * 2.094f + _rng.Range(-0.3f, 0.3f); var c = o + V(Mathf.Cos(a), Mathf.Sin(a)) * 11; float tall = _rng.Range(1.1f, 1.7f), s = _rng.Range(0.8f, 0.98f); bool fire = k == 0; string model = fire ? "volcano" : _rng.Chance(0.5f) ? "mountain_a" : "mountain_b"; float mass = 11 * tall * 1.5f;
                var m = Put(fire ? "volcano" : "mountain", model, c, _rng.Range(0, 4) * 90, s, fire ? tall * 0.8f : tall, 0xFFFFFF, 0xFFFFFF, Mathf.Min(3.7f, 2.4f + mass * 0.045f), 180 + mass * 6, fire ? Dna.Volt : Dna.Mineral, mass);
                if (fire) { m.Smoke = 3; m.Stack = new Vector3(0, 13.2f, 0); m.StackCol = Palette.Hdr(Palette.Hex(0xFF7A2A), 2.2f); m.Lamp = Palette.Hex(0xFF6A2A); m.LampR = 13; m.LampI = 1.5f; }
            }
            for (int k = 0; k < 10; k++) { var c = o + V(_rng.Range(-19f, 19f), _rng.Range(-19f, 19f)); if (Clear4(c, 1.6f)) Drop("forest_a", c, 0, _rng.Range(0.7f, 1f), 0x3F9A6A, 0xFFFFFF, 0); }
        }

        void DefenceGrid(Vector2 o)
        {
            Put("defence silo", "silo", o + V(-9.5f, 8.6f), 0, 1, 1.2f, 0xFFFFFF, 0xFFFFFF, 2.6f, 140, Dna.Alloy, 14); Put("defence silo", "silo", o + V(9.5f, 8.6f), 0, 1, 1.2f, 0xFFFFFF, 0xFFFFFF, 2.6f, 140, Dna.Alloy, 14);
            Put("command bunker", "command", o + V(0, -7.6f), 0, 1, 1, 0xFFFFFF, 0xFFFFFF, 2.2f, 120, Dna.Alloy, 5); for (int k = 0; k < 6; k++) Drop("barrier", o + V(-12.5f + k * 5, -15.4f), 0, 1.2f);
        }

        /// <summary>Is there room for something this wide here?</summary>
        bool Clear4(Vector2 p, float r)
        {
            foreach (var b in _solid) if (Mathf.Abs(p.x - b.C.x) < b.Half.x + r && Mathf.Abs(p.y - b.C.y) < b.Half.y + r) return false;
            return true;
        }

        // ---------------------------------------------------------------- water and land

        void Oceans()
        {
            _sea ??= new float[SeaN * SeaN]; float s1 = _rng.Range(0f, 200f), s2 = _rng.Range(0f, 200f);
            for (int j = 0; j < SeaN; j++)
                for (int i = 0; i < SeaN; i++)
                {
                    float x = (i - (SeaN - 1) * 0.5f) * SeaCell, z = (j - (SeaN - 1) * 0.5f) * SeaCell, d = Mathf.Sqrt(x * x + z * z);
                    float n = 0.62f * Mathf.PerlinNoise(x * 0.0125f + s1, z * 0.0125f + s2) + 0.28f * Mathf.PerlinNoise(x * 0.031f + s2, z * 0.031f + s1) + 0.10f * Mathf.PerlinNoise(x * 0.07f + s1, z * 0.07f - s2 + 400);
                    float f = 0.5f + (n - 0.51f) * 2.4f - 0.10f * (1 - Smooth(40, 130, d)) + 0.75f * Smooth(Bound - 34, Bound + 12, d);
                    float river = Mathf.Abs(Mathf.PerlinNoise(x * 0.015f + s2 + 50, z * 0.015f + s1 + 90) - 0.5f); f = Mathf.Max(f, 0.66f - river * 6.5f);
                    _sea[j * SeaN + i] = Mathf.Clamp(f, 0.12f, 0.95f);
                }
            foreach (var p in _wet)
            {
                float R = p.z; int i0 = Cell(p.x - R - 9), i1 = Cell(p.x + R + 9), j0 = Cell(p.y - R - 9), j1 = Cell(p.y + R + 9);
                for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { float x = (i - (SeaN - 1) * 0.5f) * SeaCell - p.x, z = (j - (SeaN - 1) * 0.5f) * SeaCell - p.y, t = Smooth(R, R + 8, Mathf.Sqrt(x * x + z * z)); int k = j * SeaN + i; _sea[k] = Mathf.Max(_sea[k], Mathf.Lerp(0.74f, Mathf.Min(0.74f, _sea[k]), t)); }
            }
            foreach (var p in _dry)
            {
                float R = p.z; int i0 = Cell(p.x - R - 9), i1 = Cell(p.x + R + 9), j0 = Cell(p.y - R - 9), j1 = Cell(p.y + R + 9);
                for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { float x = (i - (SeaN - 1) * 0.5f) * SeaCell - p.x, z = (j - (SeaN - 1) * 0.5f) * SeaCell - p.y, t = Smooth(R + 0.5f, R + 8, Mathf.Sqrt(x * x + z * z)); int k = j * SeaN + i; _sea[k] = Mathf.Min(_sea[k], Mathf.Lerp(0.30f, Mathf.Max(0.30f, _sea[k]), t)); }
            }
        }

        static int Cell(float x) => Mathf.Clamp(Mathf.RoundToInt(x / SeaCell + (SeaN - 1) * 0.5f), 0, SeaN - 1);

        static readonly uint[] Wood = { 0x3FA85A, 0x5FBF5A, 0x2F9A6A, 0x7ACB52 };

        static Color Biome(BlockType? t) => t switch
        {
            BlockType.Suburb => Palette.Hex(0x92D85E), BlockType.Midtown => Palette.Hex(0xB4DC6A), BlockType.Downtown => Palette.Hex(0xC4D27C), BlockType.Plaza => Palette.Hex(0xF6D27A), BlockType.Park => Palette.Hex(0x4CB860),
            BlockType.Industrial => Palette.Hex(0xD8955E), BlockType.Base => Palette.Hex(0xC2BE84), _ => Palette.Hex(0x7ED06A),
        };

        Color BiomeAt(int i, int j) => Biome(_blocks.TryGetValue((i, j), out var t) ? t : (BlockType?)null);

        void Terrain()
        {
            var mat = Mats.Ground("planet", 0.42f, 0.5f, 1.1f, default, default, 0.8f); mat.SetFloat("_Coast", 1); mat.SetColor("_Beach", Palette.Hex(0xFFEBB4)); mat.SetColor("_Shallow", Palette.Hex(0x62E4E0)); mat.SetColor("_Deep", Palette.Hex(0x1C78DC));
            var g = new GroundBuilder(); const int Chunk = 30; float half = (SeaN - 1) * 0.5f; var ice = Palette.Hex(0xF4FAFF); float off = _rng.Range(0f, 90f);
            float Y(int i, int j) => -0.34f * Smooth(0.45f, 0.60f, _sea[Mathf.Clamp(j, 0, SeaN - 1) * SeaN + Mathf.Clamp(i, 0, SeaN - 1)]);
            for (int cj = 0; cj < SeaN - 1; cj += Chunk)
                for (int ci = 0; ci < SeaN - 1; ci += Chunk)
                {
                    int w = Mathf.Min(Chunk, SeaN - 1 - ci), h = Mathf.Min(Chunk, SeaN - 1 - cj), f = g.Count;
                    for (int j = cj; j <= cj + h; j++)
                        for (int i = ci; i <= ci + w; i++)
                        {
                            float x = (i - half) * SeaCell, z = (j - half) * SeaCell, f0 = _sea[j * SeaN + i];
                            // every district colours the land around it; the borders wander and melt into each other
                            float u = x / Pitch + (Mathf.PerlinNoise(x * 0.05f + off, z * 0.05f) - 0.5f) * 0.9f, v = z / Pitch + (Mathf.PerlinNoise(x * 0.05f, z * 0.05f + off) - 0.5f) * 0.9f; int bi = Mathf.FloorToInt(u), bj = Mathf.FloorToInt(v); u = Smooth(0.25f, 0.75f, u - bi); v = Smooth(0.25f, 0.75f, v - bj);
                            var c = Color.Lerp(Color.Lerp(BiomeAt(bi, bj), BiomeAt(bi + 1, bj), u), Color.Lerp(BiomeAt(bi, bj + 1), BiomeAt(bi + 1, bj + 1), u), v); c *= 0.92f + 0.2f * Mathf.PerlinNoise(x * 0.11f, z * 0.11f + off);
                            float cap = Smooth(118, 136, Mathf.Abs(z) + (Mathf.PerlinNoise(x * 0.06f + off, z * 0.06f) - 0.5f) * 34); c = Color.Lerp(c, ice, cap);
                            var ink = new Ink { C = c, Grass = 1 - cap, Water = f0, HardK = 0, Wet = 0 };
                            g.Vert(new Vector3(x, Y(i, j), z), new Vector3((Y(i - 1, j) - Y(i + 1, j)) * 2.4f, SeaCell, (Y(i, j - 1) - Y(i, j + 1)) * 2.4f).normalized, ink);
                        }
                    for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) { int p = f + j * (w + 1) + i, q = p + w + 1; g.Tri(p, q, q + 1); g.Tri(p, q + 1, p + 1); }
                    g.Flush(_decor, "land", mat);
                }
        }

        /// <summary>Thin pale roads from district to district; over water they become bridges.</summary>
        void Roads()
        {
            var g = new GroundBuilder(); var mat = Mats.Ground("roads", 0.42f, 0.4f, 0.8f); var line = new List<Vector2>();
            foreach (var kv in _blocks)
                for (int s = 2; s < 4; s++)
                {
                    if (!Has(kv.Key.Item1 + (int)Out[s].x, kv.Key.Item2 + (int)Out[s].y) || _rng.Chance(0.2f)) continue;
                    var a = V(kv.Key.Item1, kv.Key.Item2) * Pitch; var b = a + Out[s] * Pitch; float p1 = _rng.Range(-5f, 5f), p2 = _rng.Range(-3f, 3f); line.Clear();
                    for (int k = 0; k <= 22; k++) { float t = k / 22f; line.Add(Vector2.Lerp(a, b, t) + Along(s) * (p1 * Mathf.Sin(t * Mathf.PI) + p2 * Mathf.Sin(t * Mathf.PI * 2))); }
                    g.Path(line, 1.1f, 0.03f, Ink.Hard(0xF8ECD0), false, Ink.Hard(0xC8B490));
                }
            g.Flush(_decor, "roads", mat);
        }

        /// <summary>Whatever nature puts between the cities: woods, palms on the beaches, ships and islands at sea.</summary>
        void Wilds()
        {
            for (int k = 0, made = 0; k < 900 && made < 230; k++)
            {
                var p = RandomPoint(0, Bound - 4); float f = Sea(p.x, p.y); int i = Mathf.RoundToInt(p.x / Pitch), j = Mathf.RoundToInt(p.y / Pitch); bool ash = _blocks.TryGetValue((i, j), out var t) && t == BlockType.Industrial, cold = Mathf.Abs(p.y) > 122;
                if (f < 0.40f && Clear4(p, 1.8f) && !ash) { if (Mathf.PerlinNoise(p.x * 0.045f + 9, p.y * 0.045f) < 0.42f) continue; Drop(cold ? "tree_b" : _rng.Chance(0.55f) ? "forest_a" : "forest_b", p, _rng.Range(0f, 360f), cold ? 0.45f : _rng.Range(0.75f, 1.2f), cold ? 0xBFE8E0u : Pick(Wood), 0xFFFFFF, 0); made++; }
                else if (f > 0.435f && f < 0.49f) { if (cold) continue; Drop("palm", p, _rng.Range(0f, 360f), _rng.Range(0.34f, 0.5f), 0xFFFFFF, 0xFFFFFF, 0); made++; }
                else if (f > 0.66f) { if (_rng.Chance(0.55f)) continue; if (_rng.Chance(0.55f)) Boat(p); else Drop("island", p, _rng.Range(0f, 360f), _rng.Range(0.7f, 1.1f), 0xFFFFFF, 0xFFFFFF, -0.3f); made++; }
            }
        }

        void Clouds()
        {
            _clouds.Clear();
            for (int k = 0; k < 26; k++) { var p = RandomPoint(18, Bound - 6); var b = Drop("cloud", p, _rng.Range(-14f, 14f), _rng.Range(0.9f, 1.7f), 0xFFFFFF, 0xFFFFFF, _rng.Range(3.2f, 5.2f)); b.Airy = true; b.Drift = _rng.Range(0.5f, 1.3f); _clouds.Add(b); }
            // a bank of cloud is the edge of the map
            var sc = new Scenery(_decor, "cloud bank", 90) { Fine = _few }; var mat = Mats.Static();
            for (int k = 0; k < 120; k++) { float a = k * Mathf.PI * 2 / 120 + _rng.Range(-0.02f, 0.02f), r = Rim + _rng.Range(2f, 26f); sc.Add("cloud", new Vector3(Mathf.Cos(a) * r, _rng.Range(-0.6f, 2.2f), Mathf.Sin(a) * r), Quaternion.Euler(0, _rng.Range(0f, 360f), 0), _rng.Range(2.2f, 4.2f), mat, false); }
            sc.Flush();
        }

        /// <summary>Clouds sail east and come round again; ones above you thin out so you are never lost under them.</summary>
        void DriftClouds(float dt)
        {
            foreach (var b in _clouds)
            {
                if (!b.Standing) continue;
                b.C.x += b.Drift * dt; if (b.C.x > Bound - 4) b.C.x = -(Bound - 4); b.Base.x = b.C.x; b.Awake = true;
            }
        }
    }
}
