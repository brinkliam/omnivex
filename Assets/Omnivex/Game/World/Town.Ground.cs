using System.Collections.Generic;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>What the blocks of stages 2 and 3 stand on: streets, crossings, the farmland around Harrowgate and the floodwall around Kessler.</summary>
    public sealed partial class Town
    {
        /// <summary>A block together with its pavement; the streets take the rest of the pitch.</summary>
        const float Walk = 37f;
        /// <summary>Where the playable circle ends and the scenery begins.</summary>
        float Rim => Bound + 3;
        bool Has(int i, int j) => _blocks.ContainsKey((i, j));

        /// <summary>The asphalt around one block, with lane dashes and crossings wherever the street goes on.</summary>
        void Street(GroundBuilder g, int i, int j, Ink tar, Ink dash, Ink zebra)
        {
            var o = V(i, j) * Pitch; g.Rect(o, Pitch, Pitch, 0, tar);
            for (int s = 0; s < 4; s++)
            {
                bool on = Has(i + (int)Out[s].x, j + (int)Out[s].y), upright = s % 2 == 1; var mid = o + Out[s] * Pitch * 0.5f; var al = Along(s);
                if (!on)
                {
                    if (mid.magnitude > Bound - 2) continue;
                    var c = mid + Out[s] * 2.25f; if (upright) g.Rect(c, 4.5f, Pitch + 9, 0, tar); else g.Rect(c, Pitch + 9, 4.5f, 0, tar);
                }
                if (on && s < 2) continue;   // the neighbour paints this one
                g.Dashes(mid - al * 15.4f, mid + al * 15.4f, 0.26f, 2.2f, 1.9f, 0.02f, dash);
                for (int e = -1; e <= 1; e += 2)
                    for (int k = 0; k < 6; k++) { var c = mid + al * e * 17.1f + Out[s] * ((k - 2.5f) * 1.45f); if (upright) g.Rect(c, 0.7f, 2.0f, 0.02f, zebra); else g.Rect(c, 2.0f, 0.7f, 0.02f, zebra); }
            }
        }

        /// <summary>Light on the ground under a lamp, a lure, a landing pad. It belongs to its owner, so it goes out when the owner is eaten.</summary>
        static Transform GlowDisc(Transform parent, Color c, float r, float strength)
        {
            var go = new GameObject("light"); go.transform.SetParent(parent, false); go.transform.localScale = new Vector3(r * 2, 1, r * 2);
            go.AddComponent<MeshFilter>().sharedMesh = MeshKit.QuadXZ(); var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = Mats.Glow(Palette.Hdr(c, strength));
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false; mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            return go.transform;
        }

        // ================================================================ HARROWGATE

        void BuildTown()
        {
            var mat = Mats.Ground("town", 0.55f, 0.55f, 1f); var g = new GroundBuilder();
            foreach (var kv in _blocks)
            {
                var o = V(kv.Key.Item1, kv.Key.Item2) * Pitch;
                Street(g, kv.Key.Item1, kv.Key.Item2, Ink.Hard(0x767A8C), Ink.Hard(0xFFE9A8), Ink.Hard(0xF6F2E8));
                g.Slab(o, Walk, Walk, 3.2f, 0, 0.08f, Ink.Hard(0xE4D9CC), Ink.Hard(0xB0A69E), 0.24f);
                switch (kv.Value)
                {
                    case BlockType.Suburb: SuburbBlock(o, g); break;
                    case BlockType.Midtown: MidtownBlock(o, g); break;
                    case BlockType.Downtown: DowntownBlock(o, g); break;
                    case BlockType.Plaza: PlazaBlock(o, g); break;
                    case BlockType.Park: ParkBlock(o, g); break;
                    case BlockType.Industrial: IndustrialBlock(o, g); break;
                    default: BaseBlock(o, g); break;
                }
                g.Flush(_decor, "block", mat);
            }
            Farms(g, mat); Countryside(g, mat);
        }

        /// <summary>The corners the town never reached: barns, crops and cows, right inside the playable circle.</summary>
        void Farms(GroundBuilder g, Material mat)
        {
            for (int k = 0; k < 8; k++)
            {
                float sx = k % 2 == 0 ? 1 : -1, sz = (k / 2) % 2 == 0 ? 1 : -1; bool swap = k >= 4; var c = swap ? V(80.5f * sx, 126.5f * sz) : V(126.5f * sx, 80.5f * sz);
                if (k % 3 == 0) { var b = Put("barn", "barn", c, 0, 0.95f, 1, 0xFFFFFF, 0xFFFFFF, 1.8f, 44, Dna.Flora, 5.6f); b.Smoke = 0; Drop("crate", c + V(-6.4f, -5), 20, 1.2f); }
                else for (int r = 0; r < 5; r++) { var row = c + V(0, (r - 2) * 1.9f); g.Rect(row, 11, 1.2f, 0.03f, Ink.Soil(r % 2 == 0 ? 0xF0CC5Au : 0xB8743Cu)); for (int q = 0; q < 4; q++) Drop(r % 2 == 0 ? "bush" : "flowers", row + V(-4.2f + q * 2.8f, 0), _rng.Range(0f, 360f), 0.6f, Pick(Tulips), 0xFFFFFF, 0.02f); }
                for (int q = 0; q < 3; q++) { var t = c + V(_rng.Range(-9f, 9f), sz * _rng.Range(7f, 9.5f)); if (t.magnitude < Bound - 3) AddTree(t); }
            }
            g.Flush(_decor, "farms", mat);
        }

        /// <summary>A patchwork of fields climbing the hills around the town, with hedgerow trees along the seams.</summary>
        void Countryside(GroundBuilder g, Material mat)
        {
            uint[] crop = { 0x9AD45E, 0xBCE066, 0xF6D668, 0x84C654, 0xD99C5E, 0xAEDC5E, 0xECE47E, 0x8ECC58, 0x74BC4E };
            float[] ring = { 96, 132, 150, 161, 171, 184, 200, 220, 246 }; const int N = 44; var leaf = Mats.Plant(0.08f); var sc = new Scenery(_decor, "hills", 70) { Rough = true };
            Vector3 On(float a, float r) { float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r; return new Vector3(x, HeightAt(x, z) - 0.06f, z); }
            Vector3 Up(float a, float r) { float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r; return new Vector3(HeightAt(x - 1, z) - HeightAt(x + 1, z), 2, HeightAt(x, z - 1) - HeightAt(x, z + 1)).normalized; }
            for (int k = 0; k + 1 < ring.Length; k++)
            {
                float r0 = ring[k], r1 = ring[k + 1], shift = (k % 2) * 0.5f;
                for (int n = 0; n < N; n++)
                {
                    float a0 = (n + shift) * Mathf.PI * 2 / N, a1 = (n + 1 + shift) * Mathf.PI * 2 / N; uint hex = crop[_rng.Range(0, crop.Length)]; bool soil = hex == 0xF6D668 || hex == 0xD99C5E || hex == 0xECE47E;
                    var ink = soil ? Ink.Soil(hex) : Ink.Lawn(hex); var lane = Ink.Lawn(0x5E9E44); const int C = 4; int f = g.Count;
                    for (int y = 0; y <= C; y++) for (int x = 0; x <= C; x++) { float a = Mathf.Lerp(a0, a1, x / (float)C), r = Mathf.Lerp(r0, r1, y / (float)C); bool edge = x == 0 || y == 0 || x == C || y == C; g.Vert(On(a, r), Up(a, r), edge ? lane : ink.Shade(0.94f + 0.12f * ((x + y) & 1))); }
                    for (int y = 0; y < C; y++) for (int x = 0; x < C; x++) { int p = f + y * (C + 1) + x; g.Tri(p, p + 1, p + C + 1); g.Tri(p + 1, p + C + 2, p + C + 1); }
                    if (r1 < Rim) continue;
                    int trees = r0 < 180 ? _rng.Range(1, 5) : r0 < 200 ? _rng.Range(0, 3) : 0;
                    for (int t = 0; t < trees; t++)
                    {
                        float a = _rng.Chance(0.5f) ? a0 : Mathf.Lerp(a0, a1, _rng.Value), r = Mathf.Lerp(Mathf.Max(r0, Rim + 1.5f), r1, _rng.Value); bool fir = _rng.Chance(0.35f);
                        sc.Add(fir ? "tree_b" : "tree_a", On(a, r), Quaternion.Euler(0, _rng.Range(0f, 360f), 0), _rng.Range(1.0f, 1.7f), Palette.Hex(fir ? 0x4FB86A : Leaves[_rng.Chance(0.88f) ? _rng.Range(0, 4) : _rng.Range(4, 6)]), leaf, false);
                    }
                    if (k >= 4 && _rng.Chance(0.05f)) { float a = (a0 + a1) / 2, r = (r0 + r1) / 2; sc.Add(_rng.Chance(0.5f) ? "barn" : "house_c", On(a, r), Quaternion.Euler(0, 90 - a * Mathf.Rad2Deg, 0), new Vector3(1, 1, 1), Palette.Hex(Pick(Walls)), Palette.Hex(Pick(Roofs)), Mats.Static()); }
                }
                g.Flush(_decor, "fields", mat);
            }
            // a hedge all the way round says "this is as far as you go" without a wall
            for (int n = 0; n < 250; n++) { float a = n * Mathf.PI * 2 / 250; var p = On(a, Rim + 0.6f); sc.Add("hedge", p, Quaternion.Euler(0, 90 - a * Mathf.Rad2Deg, 0), new Vector3(1.06f, 1.25f, 1.3f), Color.white, Color.white, leaf); }
            sc.Flush(); Debug.Log("[OMX] Town scenery: " + sc.Verts + " vertices, " + Buildings.Count + " things to eat");
        }

        // ================================================================ KESSLER METROPOLIS

        void BuildCity()
        {
            var mat = Mats.Ground("city", 0.55f, 0.5f, 0.9f, Palette.Hex(0x6E1E5C), Palette.Hex(0x12566A)); var g = new GroundBuilder();
            g.Disc(Vector2.zero, Rim + 0.5f, -0.06f, Ink.Hard(0x3A3768, 1), null, 72); g.Flush(_decor, "yard", mat);
            foreach (var kv in _blocks)
            {
                var o = V(kv.Key.Item1, kv.Key.Item2) * Pitch;
                Street(g, kv.Key.Item1, kv.Key.Item2, Ink.Hard(0x45427A, 1), Ink.Neon(0xFFD84A, 0.8f), Ink.Neon(0xA8DCFF, 0.35f));
                g.Slab(o, Walk, Walk, 3.2f, 0, 0.08f, Ink.Hard(0x6E68A8, 0.6f), Ink.Hard(0x4A4680), 0.24f);
                switch (kv.Value)
                {
                    case BlockType.Suburb: OldKesslerBlock(o, g); break;
                    case BlockType.Midtown: NeonRowBlock(o, g); break;
                    case BlockType.Downtown: FinancialBlock(o, g); break;
                    case BlockType.Plaza: HubBlock(o, g); break;
                    case BlockType.Park: GardensBlock(o, g); break;
                    case BlockType.Industrial: DocksBlock(o, g); break;
                    default: AegisBlock(o, g); break;
                }
                g.Flush(_decor, "block", mat);
            }
            // cargo yards in the corners by the wall
            for (int k = 0; k < 8; k++)
            {
                float sx = k % 2 == 0 ? 1 : -1, sz = (k / 2) % 2 == 0 ? 1 : -1; var c = k >= 4 ? V(80.5f * sx, 127 * sz) : V(127 * sx, 80.5f * sz);
                if (k % 2 == 0) Put("container stack", "containers", c, k >= 4 ? 0 : 90, 1, 1, 0xFFFFFF, 0xFFFFFF, 2.0f, 80, Dna.Alloy, 7); else for (int q = 0; q < 5; q++) Drop(q % 2 == 0 ? "holotree" : "vending", c + V(_rng.Range(-6f, 6f), _rng.Range(-5f, 5f)), 0, 1.1f, Pick(Neon));
            }
            Floodwall(g, mat);
        }

        /// <summary>The sea wall: a lit concrete ring with the black harbour behind it.</summary>
        void Floodwall(GroundBuilder g, Material mat)
        {
            const int N = 96; float r0 = Rim, r1 = Rim + 4.5f; const float H = 3.2f;
            void Band(float ra, float ya, Ink ka, float rb, float yb, Ink kb, Vector3 tilt)   // tilt: x = outwards part of the normal, y = upwards part
            {
                int f = g.Count;
                for (int i = 0; i <= N; i++) { float a = i * Mathf.PI * 2 / N; var u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var n = (u * tilt.x + Vector3.up * tilt.y).normalized; g.Vert(u * ra + Vector3.up * ya, n, ka); g.Vert(u * rb + Vector3.up * yb, n, kb); }
                for (int i = 0; i < N; i++) { int p = f + i * 2, q = p + 2; g.Tri(q, q + 1, p + 1); g.Tri(q, p + 1, p); }
            }
            var dark = Ink.Hard(0x3E3A78); var pale = Ink.Hard(0x7A74BC);
            Band(r0, -0.1f, dark, r0 + 0.25f, 0.9f, Ink.Hard(0x5A559A), new Vector3(-1, 0.2f)); Band(r0 + 0.25f, 0.9f, Ink.Neon(0xFF3AE0), r0 + 0.3f, 1.15f, Ink.Neon(0xFF3AE0), new Vector3(-1, 0.2f)); Band(r0 + 0.3f, 1.15f, Ink.Hard(0x5A559A), r0 + 0.8f, H, pale, new Vector3(-1, 0.25f));
            Band(r0 + 0.8f, H, pale, r1, H, pale, new Vector3(0, 1)); Band(r1 - 0.5f, H + 0.02f, Ink.Neon(0x3AF0FF), r1 - 0.2f, H + 0.02f, Ink.Neon(0x3AF0FF), new Vector3(0, 1)); Band(r1, H, pale, r1 + 0.6f, -3, dark, new Vector3(1, 0.2f));
            Band(r1 + 0.6f, -2.4f, Ink.Lake(0x3A4AC8, 0.8f), r1 + 6, -2.4f, Ink.Lake(0x2A34A0), new Vector3(0, 1)); Band(r1 + 6, -2.4f, Ink.Lake(0x2A34A0), 330, -2.4f, Ink.Lake(0x1E2270), new Vector3(0, 1));
            g.Flush(_decor, "floodwall", mat);
            var sc = new Scenery(_decor, "harbour", 90) { Fine = _few }; var solid = Mats.Static();
            for (int n = 0; n < 40; n++) { float a = n * Mathf.PI * 2 / 40; var u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var c = Palette.Hex(Neon[n % Neon.Length]); sc.Add("lamp_neon", u * (r0 + 2.6f) + Vector3.up * H, Quaternion.Euler(0, 90 - a * Mathf.Rad2Deg, 0), 1f, c, solid); sc.Pool(u * (r0 + 2.2f) + Vector3.up * (H + 0.06f), 3.2f, c, 0.5f); sc.Pool(u * _rng.Range(180f, 215f) + Vector3.up * -2.3f, _rng.Range(5f, 13f), c, 0.32f, 18); }
            // the skyline across the water
            for (int n = 0; n < 34; n++) { float a = (n + _rng.Value * 0.6f) * Mathf.PI * 2 / 34, r = _rng.Range(196f, 232f); sc.Add(_rng.Chance(0.5f) ? "neotower" : "walkup", new Vector3(Mathf.Cos(a) * r, -3, Mathf.Sin(a) * r), Quaternion.Euler(0, _rng.Range(0, 4) * 90, 0), new Vector3(1.1f, _rng.Range(0.7f, 1.4f), 1.1f), Palette.Hex(Pick(NightWalls)), Palette.Hex(Pick(Neon)), solid, false); }
            sc.Flush();
        }
    }
}
