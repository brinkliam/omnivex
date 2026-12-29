using System.Collections.Generic;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    public sealed class Zone
    {
        public string Name;
        public Dna Primary, Secondary;
        public Color Tint;
        public float Danger;   // 0..1, scales predator density
        public bool Cover;     // dense enough to hide in (kelp, town parks)
        public bool Mixed;     // a bit of everything lives here (the first minute should be colourful)
    }

    public struct Obstacle { public Vector2 p; public float r; }

    /// <summary>
    /// Seeded tide-pool generator. Five feeding grounds around a central trench; the zone you hunt in decides your diet,
    /// so geography is an evolutionary choice. It looks like a sunlit rock pool: warm sand in the middle, five gardens of
    /// different colours around it, cliffs at the edge, and a few things people dropped, to show how small you still are.
    /// </summary>
    public sealed class Arena : WorldBase
    {
        public const float Radius = 82f;
        public override float Bound => Radius - 4;
        readonly Zone[] _zones = new Zone[5];
        float _zoneRot;
        public Zone Shallows { get; private set; }
        public Zone Abyss { get; private set; }

        public static readonly Zone[] Templates =
        {
            new Zone { Name = "Seaweed Forest", Primary = Dna.Flora, Secondary = Dna.Flesh, Tint = Palette.Hex(0x1E4A3A), Danger = 0.35f, Cover = true },
            new Zone { Name = "Crystal Cove", Primary = Dna.Mineral, Secondary = Dna.Volt, Tint = Palette.Hex(0x1C3656), Danger = 0.45f },
            new Zone { Name = "Hot Springs", Primary = Dna.Volt, Secondary = Dna.Toxin, Tint = Palette.Hex(0x3A2A2A), Danger = 0.7f },
            new Zone { Name = "Coral Reef", Primary = Dna.Flesh, Secondary = Dna.Flora, Tint = Palette.Hex(0x3A2140), Danger = 0.5f },
            new Zone { Name = "Mushroom Garden", Primary = Dna.Toxin, Secondary = Dna.Flesh, Tint = Palette.Hex(0x2A1E44), Danger = 0.55f },
        };

        // ------------------------------------------------------------------ what people dropped

        /// <summary>The duck, the coins, the marbles, the bottle: solid landmarks, until you have outgrown them.</summary>
        public readonly List<Lost> Things = new List<Lost>();
        public PlayerCreature Player;
        public System.Action<Lost> Swallowed, Bumped, Ripened;
        /// <summary>The one you have only just outgrown: an arrow on the screen leads to it for a while.</summary>
        public Lost Calling { get; private set; }
        float _callT;

        /// <summary>A new run: everything lies in its place again.</summary>
        public void Restock()
        {
            Calling = null;
            foreach (var t in Things) { if (t.Gone) Obstacles.Add(new Obstacle { p = new Vector2(t.At.x, t.At.z), r = t.R }); t.Restore(); }
        }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0 || Player == null) return;
            var me = Player.transform.position; float r = Player.Radius; bool plays = Player.IsAlive && Player.Controllable; var mouth = Player.MouthPoint;
            if (Calling != null && ((_callT -= dt) <= 0 || Calling.Gone)) Calling = null;
            foreach (var t in Things)
            {
                t.Tick(dt, mouth); if (t.Gone || !plays) continue;
                if (!t.Ripe && r >= t.Req) { t.Ripe = true; Calling = t; _callT = 30; Ripened?.Invoke(t); }
                var to = new Vector2(t.At.x - me.x, t.At.z - me.z); if (to.magnitude - t.R - r * 0.7f > 0.3f) continue;
                if (r >= t.Req) { t.Gone = true; Obstacles.RemoveAll(o => (o.p - new Vector2(t.At.x, t.At.z)).sqrMagnitude < 0.01f); Swallowed?.Invoke(t); }
                else if (t.BumpT <= 0) { t.BumpT = 1.2f; t.Axis = new Vector3(to.y, 0, -to.x).normalized; t.WobV += 9; Bumped?.Invoke(t); }
            }
        }

        public override bool IsHot(Vector3 p) { foreach (var v in VentSpots) if ((v - new Vector2(p.x, p.z)).sqrMagnitude < 5.5f) return true; return false; }

        public override void Build(int seed)
        {
            Seed = seed; Things.Clear(); Calling = null;
            _rng = new Rng(seed);
            // shuffle zone order and rotate the compass so every seed lays out differently
            var order = new List<int> { 0, 1, 2, 3, 4 };
            for (int i = order.Count - 1; i > 0; i--) { int j = _rng.Range(0, i + 1); (order[i], order[j]) = (order[j], order[i]); }
            for (int i = 0; i < 5; i++) _zones[i] = Templates[order[i]];
            _zoneRot = _rng.Range(0f, 360f);
            Shallows = new Zone { Name = "The Shallows", Primary = Dna.Flora, Secondary = Dna.Flesh, Tint = Palette.SiltLight, Danger = 0.2f, Mixed = true };
            Abyss = new Zone { Name = "The Deep", Primary = Dna.Flesh, Secondary = Dna.Void, Tint = Palette.Abyss, Danger = 1f };

            BuildFloor();
            BuildScenery();
        }

        public override Zone ZoneAt(Vector3 p)
        {
            float d = new Vector2(p.x, p.z).magnitude;
            if (d < 20) return Shallows;
            if (d > 68) return Abyss;
            return ZoneOf(p);
        }

        /// <summary>The garden in this direction, all the way out to the cliffs.</summary>
        Zone ZoneOf(Vector3 p) => _zones[Mathf.Clamp((int)(Mathf.Repeat(Mathf.Atan2(p.z, p.x) * Mathf.Rad2Deg - _zoneRot, 360f) / 72f), 0, 4)];

        /// <summary>Centre direction of a named zone (for the HUD compass and spawning landmarks).</summary>
        public Vector3 ZoneCenter(int i) { float a = (_zoneRot + 36 + i * 72) * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 44f; }
        public Zone ZoneByIndex(int i) => _zones[i];

        public override float HeightAt(float x, float z)
        {
            float d = Mathf.Sqrt(x * x + z * z);
            float h = (Mathf.PerlinNoise(x * 0.045f + Seed * 0.13f, z * 0.045f) - 0.5f) * 1.25f;
            h += (Mathf.PerlinNoise(x * 0.16f, z * 0.16f + Seed) - 0.5f) * 0.25f;
            h -= Mathf.Exp(-d * d / 90f) * 1.2f;                     // central trench (the Matriarch's nest)
            if (d > Radius - 6) h += Mathf.Pow((d - (Radius - 6)) * Mathf.Lerp(0.42f, 0.17f, CameraSide(x, z)), 2);   // rim rises into the cliffs
            return h;
        }

        /// <summary>0..1: how much of the camera's side of the pond this is. The cliffs stay low there: behind steep ones the camera would lose you whenever you swim along the near edge.</summary>
        static float CameraSide(float x, float z) => Mathf.Clamp01(-z / Mathf.Max(1, Mathf.Sqrt(x * x + z * z)) * 1.5f - 0.25f);

        // ------------------------------------------------------------------ the floor

        static Color H(uint c) => Palette.Hex(c);

        /// <summary>Sand colours (low, high) and moss of each garden, by the food it grows.</summary>
        static (Color lo, Color hi, Color moss, float grass) Sand(Dna d) => d switch
        {
            Dna.Flora => (H(0xB4AC6E), H(0xE0D69C), H(0x56AC5C), 0.95f),
            Dna.Mineral => (H(0x8A9CD2), H(0xC8D4F6), H(0x6496DC), 0.35f),
            Dna.Volt => (H(0x6E4A58), H(0xA87470), H(0x563648), 0.2f),
            Dna.Flesh => (H(0xE09A88), H(0xFFD0B4), H(0xE87E9C), 0.45f),
            _ => (H(0x8A6CBE), H(0xBC9CE4), H(0x6450AC), 0.6f),
        };

        /// <summary>How much of garden i there is at this spot: gardens melt into each other instead of meeting at a ruler line.</summary>
        void Blend(float x, float z, float[] w)
        {
            float ang = Mathf.Atan2(z, x) * Mathf.Rad2Deg - _zoneRot + (Mathf.PerlinNoise(x * 0.06f + 7, z * 0.06f + Seed * 0.01f) - 0.5f) * 34, sum = 0;
            for (int i = 0; i < 5; i++) { float off = Mathf.Abs(Mathf.DeltaAngle(ang, 36 + i * 72)); w[i] = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(42, 30, off)); sum += w[i]; }
            for (int i = 0; i < 5; i++) w[i] /= Mathf.Max(0.001f, sum);
        }

        void BuildFloor()
        {
            const float step = 1.6f; const int blocks = 5; float R = Radius + 30; int half = Mathf.CeilToInt(R / step), side = half * 2; var w = new float[5];
            var mat = Mats.Ground("pond", 1.25f, 0.85f, 1.25f, gravel: 1);
            var pos = new Vector3[(side + 1) * (side + 1)]; var col = new Color32[pos.Length]; var att = new Color32[pos.Length];
            var shallowLo = H(0xC8A274); var shallowHi = H(0xF6DCAE); var deep = H(0x2C6A94);
            for (int j = 0; j <= side; j++)
                for (int i = 0; i <= side; i++)
                {
                    float x = (i - half) * step, z = (j - half) * step, d = Mathf.Sqrt(x * x + z * z); int k = j * (side + 1) + i;
                    pos[k] = new Vector3(x, HeightAt(x, z), z);
                    float n = Mathf.PerlinNoise(x * 0.09f + 40, z * 0.09f), n2 = Mathf.PerlinNoise(x * 0.21f + 11, z * 0.21f + 3), dune = Mathf.Clamp01(n * 0.7f + n2 * 0.4f);
                    Blend(x, z, w); Color lo = Color.black, hi = Color.black, moss = Color.black; float grass = 0;
                    for (int q = 0; q < 5; q++) { var g = Sand(_zones[q].Primary); lo += g.lo * w[q]; hi += g.hi * w[q]; moss += g.moss * w[q]; grass += g.grass * w[q]; }
                    float centre = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(15, 25, d + (n - 0.5f) * 9));
                    lo = Color.Lerp(lo, shallowLo, centre); hi = Color.Lerp(hi, shallowHi, centre); moss = Color.Lerp(moss, H(0x5FA468), centre); grass = Mathf.Lerp(grass, 0.6f, centre);
                    var c = Color.Lerp(lo, hi, dune); float patch = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.57f, 0.68f, Mathf.PerlinNoise(x * 0.075f + 90, z * 0.075f + Seed * 0.02f))) * grass;
                    c = Color.Lerp(c, moss, patch * 0.9f);
                    float edge = Mathf.InverseLerp(66, Radius + 4, d); c = Color.Lerp(c, deep, edge * 0.85f); patch *= 1 - edge;
                    float nest = Mathf.Clamp01(1 - d / 10f); c = Color.Lerp(c, H(0x7A5AA8), nest * nest * 0.75f);   // the Matriarch's hollow
                    c = Color.Lerp(c, c * new Color(0.60f, 0.84f, 0.92f), Mathf.InverseLerp(0.25f, -0.75f, pos[k].y));     // hollows hold deeper, bluer water
                    c *= 0.90f + 0.20f * n2; c.a = 0;
                    col[k] = c; att[k] = new Color32((byte)(patch * 255), 0, 0, 0);
                }
            int per = side / blocks;
            for (int bj = 0; bj < blocks; bj++)
                for (int bi = 0; bi < blocks; bi++)
                {
                    int i0 = bi * per, j0 = bj * per, i1 = bi == blocks - 1 ? side : i0 + per, j1 = bj == blocks - 1 ? side : j0 + per, nx = i1 - i0 + 1, nz = j1 - j0 + 1;
                    var v = new Vector3[nx * nz]; var nr = new Vector3[nx * nz]; var c = new Color32[nx * nz]; var a = new List<Color32>(nx * nz); var t = new List<int>(nx * nz * 6);
                    for (int j = 0; j < nz; j++)
                        for (int i = 0; i < nx; i++)
                        {
                            int src = (j0 + j) * (side + 1) + i0 + i, k = j * nx + i; v[k] = pos[src]; c[k] = col[src]; a.Add(att[src]);
                            float x = pos[src].x, z = pos[src].z; nr[k] = new Vector3(HeightAt(x - 0.8f, z) - HeightAt(x + 0.8f, z), 1.6f, HeightAt(x, z - 0.8f) - HeightAt(x, z + 0.8f)).normalized;
                            if (i == nx - 1 || j == nz - 1 || x * x + z * z > R * R) continue;
                            t.Add(k); t.Add(k + nx); t.Add(k + 1); t.Add(k + 1); t.Add(k + nx); t.Add(k + nx + 1);
                        }
                    GroundPatch("Seabed", v, nr, c, a, t, mat);
                }
        }

        void GroundPatch(string name, Vector3[] v, Vector3[] n, Color32[] c, List<Color32> att, List<int> t, Material mat)
        {
            var m = new Mesh { name = name }; m.SetVertices(v); m.SetNormals(n); m.SetColors(c); var uv = new List<Vector4>(att.Count); foreach (var q in att) uv.Add(new Vector4(q.r, q.g, q.b, q.a) / 255f); m.SetUVs(0, uv);
            m.SetTriangles(t, 0); m.RecalculateBounds(); m.UploadMeshData(true);
            var go = new GameObject(name); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<OwnedMesh>();
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ------------------------------------------------------------------ everything that grows, and what people dropped

        /// <summary>One kind of plant or prop in a garden: how common, how big, whether it bends in the water.</summary>
        readonly struct Grow
        {
            public readonly string M; public readonly float W, S0, S1; public readonly bool Plant, Shadow, Tinted;
            public Grow(string m, float w, float s0, float s1, bool plant = false, bool shadow = true, bool tinted = false) { M = m; W = w; S0 = s0; S1 = s1; Plant = plant; Shadow = shadow; Tinted = tinted; }
        }

        static readonly Grow[] Beach = { new Grow("seagrass", 30, 0.5f, 1.0f, true, false), new Grow("pebbles", 14, 0.5f, 1.1f, false, false), new Grow("starfish", 5, 0.5f, 0.8f, false, false, true), new Grow("conch", 2.5f, 0.45f, 0.8f), new Grow("ribbonweed", 8, 0.6f, 1.1f, true, false), new Grow("coral_branch", 3, 0.6f, 1.0f, false, true, true), new Grow("anemone", 1.5f, 0.5f, 0.8f, true, false, true), new Grow("rock_c", 3, 0.6f, 1.2f) };
        static readonly Dictionary<Dna, Grow[]> Gardens = new Dictionary<Dna, Grow[]>
        {
            { Dna.Flora, new[] { new Grow("kelp", 34, 3.4f, 7.2f, true), new Grow("ribbonweed", 18, 1.1f, 2.3f, true, false), new Grow("seagrass", 30, 0.8f, 1.7f, true, false), new Grow("lilypad", 4, 1.6f, 3.0f, true), new Grow("spiral_fern", 4, 0.9f, 1.7f, true), new Grow("pebbles", 5, 0.8f, 1.4f, false, false), new Grow("starfish", 2, 0.6f, 0.9f, false, false, true) } },
            { Dna.Mineral, new[] { new Grow("crystal", 24, 0.8f, 3.1f), new Grow("crystal_pink", 12, 0.7f, 2.4f), new Grow("pebbles", 12, 0.7f, 1.5f, false, false), new Grow("rock_c", 8, 0.8f, 2.0f), new Grow("starfish", 3, 0.6f, 1.0f, false, false, true), new Grow("seagrass", 7, 0.7f, 1.2f, true, false), new Grow("coral_fan", 3, 0.8f, 1.5f, true, true, true) } },
            { Dna.Volt, new[] { new Grow("pebbles", 16, 0.8f, 1.7f, false, false), new Grow("rock_c", 13, 0.8f, 2.2f), new Grow("coral_tubes", 9, 0.8f, 1.7f, false, true, true), new Grow("anemone", 7, 0.8f, 1.4f, true, false, true), new Grow("crystal_pink", 3, 0.6f, 1.3f), new Grow("ribbonweed", 4, 0.8f, 1.4f, true, false) } },
            { Dna.Flesh, new[] { new Grow("coral_branch", 22, 0.9f, 2.3f, false, true, true), new Grow("coral_tubes", 13, 0.9f, 2.1f, false, true, true), new Grow("coral_brain", 12, 0.8f, 2.0f, false, true, true), new Grow("coral_fan", 13, 0.9f, 2.2f, true, true, true), new Grow("anemone", 9, 0.7f, 1.5f, true, false, true), new Grow("seagrass", 9, 0.7f, 1.2f, true, false), new Grow("starfish", 4, 0.6f, 1.0f, false, false, true), new Grow("pearlclam", 1.6f, 0.9f, 1.6f), new Grow("pebbles", 5, 0.7f, 1.3f, false, false) } },
            { Dna.Toxin, new[] { new Grow("mushroom", 17, 0.8f, 2.6f, false, true, true), new Grow("spiral_fern", 20, 1.0f, 2.6f, true), new Grow("ribbonweed", 11, 0.9f, 1.8f, true, false), new Grow("seagrass", 10, 0.8f, 1.4f, true, false), new Grow("pebbles", 5, 0.8f, 1.4f, false, false), new Grow("crystal_pink", 3, 0.6f, 1.4f), new Grow("lilypad", 2.5f, 1.4f, 2.6f, true) } },
        };
        static readonly uint[] CoralPaint = { 0xFF6E5E, 0xFF8FC4, 0xFFC04A, 0xB483FF, 0xFF5E93, 0xFF9A4A, 0x5AD8E8 }, SporePaint = { 0xC86AFF, 0xFF7AD0, 0x7A8AFF, 0x8AE05A }, WarmPaint = { 0xFF7A3A, 0xFFB03A, 0xFF5A4A, 0xE85AA0 };

        Color PaintFor(Dna d) { var set = d == Dna.Toxin ? SporePaint : d == Dna.Volt ? WarmPaint : CoralPaint; return H(set[_rng.Range(0, set.Length)]); }

        void BuildScenery()
        {
            var sc = new Scenery(transform, "Reef", 14) { Ground = HeightAt, Fine = CameraRig.UnitsFor(125, 11), Far = new[] { new Scenery.Level(13f, 0.42f, 2.0f, 1.3f), new Scenery.Level(20f, 0.66f, 3.2f, 2.2f), new Scenery.Level(40f, 0.86f, 6f, 4f) } }; var solid = Mats.Static(); var plant = Mats.Plant(0.16f); var w = new float[5];
            // big rocks wear the growth of their garden
            Material Rock(Dna d) => d == Dna.Volt ? Mats.Stone("ember", H(0x5A3448), H(0xC8643C), 0.34f) : d == Dna.Mineral ? Mats.Stone("frost", H(0x3A62B8), H(0x8CD4F4), 0.42f) : d == Dna.Toxin ? Mats.Stone("spore", H(0x54389A), H(0xC07AE8), 0.5f) : Mats.Stone("moss", H(0x2E8068), H(0x9CCB52), 0.55f);
            Quaternion Turn(float lean = 8) => Quaternion.Euler(_rng.Range(-lean, lean), _rng.Range(0f, 360f), _rng.Range(-lean, lean));
            Color Dark(float k) => new Color(k, k, k, 1);

            // cliffs all around, two rows deep, with boulders at their feet
            for (int i = 0; i < 132; i++)
            {
                float a = i / 132f * Mathf.PI * 2 + _rng.Range(-0.02f, 0.02f), d = Radius + (i % 2 == 0 ? _rng.Range(-1f, 2f) : _rng.Range(6f, 12f)), s = _rng.Range(7f, 12f) * (i % 2 == 0 ? 1 : 1.5f);
                var p = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); s *= Mathf.Lerp(1, 0.36f, CameraSide(p.x, p.z)); p.y = HeightAt(p.x, p.z) - s * 0.15f;   // no shadows: from up there they would lie across a third of the pond
                sc.Add(i % 4 == 0 ? "boulder_b" : i % 4 == 1 ? "cliff_b" : "cliff", p, Quaternion.Euler(0, _rng.Range(0, 360f), 0), new Vector3(s, s * _rng.Range(0.8f, 1.35f), s), Color.white, Color.white, Rock(ZoneOf(p).Primary), false, Color.Lerp(Color.white, H(0x8FC4E8), _rng.Range(0.1f, 0.6f)));
            }
            // boulders you swim around; each wears the colour of its garden and grows a few friends
            for (int i = 0; i < 46; i++)
            {
                var p2 = RandomPoint(14, Radius - 10); float s = _rng.Range(1.6f, 5.5f); var p = new Vector3(p2.x, HeightAt(p2.x, p2.y) - s * 0.06f, p2.y); var z = ZoneAt(p);
                sc.Add(i % 3 == 0 ? "boulder_a" : i % 3 == 1 ? "boulder_b" : "boulder_c", p, Quaternion.Euler(0, _rng.Range(0, 360f), 0), new Vector3(s, s * 0.9f, s), Color.white, Color.white, Rock(z.Primary), true, z.Primary == Dna.Volt ? H(0x9A7A82) : z.Primary == Dna.Mineral ? H(0xC8D4FF) : z.Primary == Dna.Toxin ? H(0xC0A8E8) : H(0xF4E4D0));
                Obstacles.Add(new Obstacle { p = p2, r = s * 0.42f });
                for (int k = 0; k < 3; k++)
                {
                    float a = _rng.Range(0f, Mathf.PI * 2), r = s * _rng.Range(0.42f, 0.62f); var q = new Vector3(p2.x + Mathf.Cos(a) * r, 0, p2.y + Mathf.Sin(a) * r); q.y = HeightAt(q.x, q.z);
                    if (k == 0) sc.Add("seagrass", q, Turn(), _rng.Range(0.8f, 1.4f), plant, false); else sc.Add(k == 1 ? "pebbles" : z.Primary == Dna.Flesh ? "coral_branch" : "anemone", q, Turn(), _rng.Range(0.6f, 1.2f), PaintFor(z.Primary), k == 1 ? solid : plant, false);
                }
            }
            // hot vents first, well apart, so nothing else grows on them
            for (int i = 0; i < 900 && VentSpots.Count < 14; i++)
            {
                var p2 = RandomPoint(25, Radius - 10); var p = new Vector3(p2.x, HeightAt(p2.x, p2.y), p2.y); if (ZoneAt(p).Primary != Dna.Volt || BlockedByRock(p2, 1.4f)) continue;
                bool close = false; foreach (var o in VentSpots) if ((o - p2).sqrMagnitude < 46) close = true; if (close) continue;
                float h = _rng.Range(1.6f, 2.6f); sc.Add("vent", p + Vector3.up * h * 0.32f, Quaternion.Euler(0, _rng.Range(0, 360f), 0), h, solid); VentSpots.Add(p2);
                sc.Pool(p + Vector3.up * 0.09f, 3.4f, H(0xFF7A2A), 0.5f);
                for (int c = 0; c < 4; c++) { var pts = new List<Vector3>(); float a = c * 1.57f + _rng.Range(-0.5f, 0.5f); var q = p; for (int k = 0; k < 7; k++) { q.y = HeightAt(q.x, q.z) + 0.07f; pts.Add(q); a += _rng.Range(-0.6f, 0.6f); q += new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * _rng.Range(0.6f, 1.1f); } sc.Vein(pts, 0.32f, H(0xFF8A2A), 1.5f); }
            }
            // things people dropped: a hatchling's landmarks, and later its snacks' hiding places
            string[] lost = { "duck", "marble", "coin", "bottle", "marble", "coin" }; float[] size = { 4.2f, 3.0f, 2.6f, 5.4f, 2.2f, 2.2f };
            for (int i = 0; i < lost.Length; i++)
                for (int tries = 0; tries < 40; tries++)
                {
                    // the duck waits up to the left or right of where you hatch; below you it would be a yellow blob in front of the camera
                    float a = (i == 0 ? (_rng.Chance(0.5f) ? -36 : -144) + _rng.Range(-8f, 8f) : _zoneRot + i * 60 + _rng.Range(-22f, 22f)) * Mathf.Deg2Rad, d = i == 0 ? 15.5f : _rng.Range(26f, 58f); var p2 = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d; float s = size[i]; if (BlockedByRock(p2, s * 0.6f)) continue;
                    // the coin stands half buried on its edge, the duck has sunk in up to its belly
                    bool coin = lost[i] == "coin"; var p = new Vector3(p2.x, HeightAt(p2.x, p2.y) + s * (coin ? 0.22f : lost[i] == "duck" ? -0.12f : -0.1f), p2.y); float yaw = 180 + _rng.Range(-55f, 55f);   // faces and labels toward the camera
                    var t = Lost.Make(lost[i], s); t.At = p; t.R = s * (lost[i] == "bottle" ? 0.34f : 0.42f); t.Rot = coin ? Quaternion.Euler(0, _rng.Range(-40f, 40f), 0) * Quaternion.Euler(-58, 0, 0) * Quaternion.Euler(0, yaw, 0) : Quaternion.Euler(14, yaw, -9);
                    t.P = new LifePart(transform, lost[i], i == 4 ? H(0xFFD84A) : Color.white, Color.white); Things.Add(t); Obstacles.Add(new Obstacle { p = p2, r = t.R }); t.Restore();
                    break;
                }

            // between the camera of the home screen and your creature nothing grows: a leaf across its face spoils the first picture of the game
            bool InPicture(Vector2 q) { q.y += 12; float far = q.magnitude; return far < 1.5f || far < 6 && q.y < -far * 0.72f; }   // the camera sways 30 degrees to either side

            // the gardens: clumps, not an even sprinkle, with bare sand left to swim on
            for (int i = 0; i < 2100; i++)
            {
                var p2 = RandomPoint(5.5f, Radius - 3); float d = p2.magnitude;
                if (Mathf.PerlinNoise(p2.x * 0.11f + Seed * 0.03f, p2.y * 0.11f + 21) < _rng.Range(0.32f, 0.56f) || BlockedByRock(p2, 0.4f) || InPicture(p2)) continue;
                bool hot = false; foreach (var o in VentSpots) if ((o - p2).sqrMagnitude < 7) hot = true; if (hot) continue;
                Dna kind; Grow[] set;
                if (d < 20) { set = Beach; kind = Dna.Flesh; if (_rng.Chance(0.3f)) continue; }
                else
                {
                    Blend(p2.x, p2.y, w); float roll = _rng.Value; int zi = 4; for (int q = 0; q < 5; q++) if ((roll -= w[q]) <= 0) { zi = q; break; }
                    kind = _zones[zi].Primary; set = Gardens[kind]; if (d > 68 && _rng.Chance(0.55f)) continue;
                }
                float total = 0; foreach (var g in set) total += g.W; float pick = _rng.Value * total; var e = set[set.Length - 1]; foreach (var g in set) if ((pick -= g.W) <= 0) { e = g; break; }
                float s = Mathf.Lerp(e.S0, e.S1, _rng.Value * _rng.Value * 0.6f + _rng.Value * 0.4f); var p = new Vector3(p2.x, HeightAt(p2.x, p2.y) - s * 0.03f, p2.y);
                float shade = _rng.Range(0.86f, 1.08f); var tone = e.Plant && kind == Dna.Toxin && !e.Tinted ? H(0xD8A8FF) : e.Plant && kind == Dna.Mineral && !e.Tinted ? H(0xB8E0FF) : e.Plant && kind == Dna.Volt && !e.Tinted ? H(0xFFC08A) : kind == Dna.Volt && !e.Tinted ? H(0xA88890) : Color.white;
                sc.Add(e.M, p, Turn(e.M == "kelp" ? 4 : 9), new Vector3(s, s, s), e.Tinted ? PaintFor(kind) : Color.white, Color.white, e.Plant ? plant : solid, e.Shadow, tone * Dark(shade), 1);
                if (e.M == "mushroom" && s > 1.6f) sc.Pool(p + Vector3.up * 0.08f, s * 1.5f, H(0xB46AFF), 0.22f); else if (e.M.StartsWith("crystal") && s > 1.7f) sc.Pool(p + Vector3.up * 0.08f, s * 1.3f, e.M == "crystal" ? H(0x5AC8FF) : H(0xFF7AE8), 0.2f);
            }
            // small change between the gardens: tufts, stones and shells, so no stretch of sand is ever empty
            for (int i = 0; i < 1500; i++)
            {
                var p2 = RandomPoint(3, Radius - 5); if (BlockedByRock(p2, 0.2f) || InPicture(p2)) continue; bool hot = false; foreach (var o in VentSpots) if ((o - p2).sqrMagnitude < 5) hot = true; if (hot) continue;
                var p = new Vector3(p2.x, HeightAt(p2.x, p2.y), p2.y); var kind = p2.magnitude < 20 ? Dna.Flesh : ZoneAt(p).Primary; float roll = _rng.Value;
                if (roll < 0.52f) sc.Add("seagrass", p, Turn(), Vector3.one * _rng.Range(0.35f, 0.8f), Color.white, Color.white, plant, false, (kind == Dna.Toxin ? H(0xC8A0F0) : kind == Dna.Mineral ? H(0xA8D4F8) : kind == Dna.Volt ? H(0xE8A880) : Color.white) * Dark(_rng.Range(0.8f, 1.05f)));
                else if (roll < 0.72f) sc.Add("ribbonweed", p, Turn(), Vector3.one * _rng.Range(0.4f, 0.9f), Color.white, Color.white, plant, false, Dark(_rng.Range(0.8f, 1f)));
                else if (roll < 0.90f) sc.Add("pebbles", p, Turn(4), _rng.Range(0.35f, 0.8f), solid, false);
                else sc.Add(roll < 0.95f ? "starfish" : "scallop", p, Turn(5), _rng.Range(0.35f, 0.6f), PaintFor(Dna.Flesh), solid, false);
            }
            // the hollow in the middle glows faintly: something sleeps there
            var nest = new Vector3(0, HeightAt(0, 0) + 0.25f, 0); sc.Pool(nest, 9, H(0xC86AFF), 0.3f, 24); sc.Pool(nest, 2.9f, H(0xE6A0FF), 0.55f, 18);
            for (int c = 0; c < 9; c++) { var pts = new List<Vector3>(); float a = c / 9f * Mathf.PI * 2, bend = _rng.Range(-1f, 1f); for (int k = 0; k < 22; k++) { float r = 1.4f + k * 0.33f; var q = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); q.y = HeightAt(q.x, q.z) + 0.08f; pts.Add(q); a += (bend + Mathf.Sin(k * 0.55f + c * 2)) * 0.028f; } sc.Vein(pts, 0.42f, H(0xD070FF), 0.42f); }
            sc.Flush(new Vector2(0, -8), 48);
            Debug.Log("[OMX] Pond scenery: " + sc.Verts + " vertices to begin with");
        }
    }
}
