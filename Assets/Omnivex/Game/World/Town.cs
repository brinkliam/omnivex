using System;
using System.Collections.Generic;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    public sealed class Building
    {
        public string Kind;
        public Transform T;
        /// <summary>The sculpted body (a tower, a tree, a planet) and an optional extra (a planet's ring, a lamp's pool of light).</summary>
        public LifePart P, Ring;
        /// <summary>Its largest side in world units: decides which version of the model is drawn (Town.Dress).</summary>
        public float Across;
        public Vector2 C, Half;
        public float H, Hp, MaxHp, Req, Value;
        public Dna Dna;
        public int Stage;            // 0 intact, 1 cracked, 2 failing, 3 gone
        public float CollapseT = -1, ChewFx, Tilt;
        public Vector3 TiltAxis = Vector3.right;
        public bool Tree;            // swallowed whole on touch instead of chewed
        public bool Orb;             // Stage 5 moons and asteroids: swallowed whole like trees, but solid until you are big enough
        public bool KilledByPlayer;  // credited to the player (see StructureCredit): only then does it count or drop biomass
        public StructureCredit Credit;
        public bool Standing => Stage < 3 && CollapseT < 0;

        // ---- looks
        /// <summary>Where it rests when nobody is bothering it.</summary>
        public Vector3 Base, Size; public Quaternion Rot = Quaternion.identity;
        /// <summary>1 = standing tall, less = ducking out of the camera's way.</summary>
        public float Duck = 1, DuckV, Squash, SquashV, Spin, Turned, Smoke, SmokeT;
        public Vector3 Stack; public Color StackCol;
        public Snack Snack;
        public bool Awake;
        /// <summary>Clouds and galaxies: they shrink out of the way instead of ducking, and shrink as they are eaten.</summary>
        public bool Airy;
        public float Drift;
        /// <summary>Moons: what they circle, how far out, where on the circle, how fast.</summary>
        public Building Host; public float OrbitR, OrbitA, OrbitW;
        /// <summary>Volcanoes, suns and black holes light up their surroundings.</summary>
        public Color Lamp; public float LampR, LampI;
    }

    /// <summary>Something small you swallow just by walking over it.</summary>
    public sealed class Snack
    {
        public string Name; public float Req, Value; public Dna Dna; public Color Burst; public bool Wet, Leafy, Electric; public string Sound = "crunch";
    }

    /// <summary>
    /// STAGE 2 — HARROWGATE. A seeded town at golden hour: suburbs, midtown, downtown towers, an industrial quarter, parks
    /// to hide in, and a military base. Every building can be chewed apart once you're big enough, everything in the street
    /// can be swallowed, and whatever stands between you and the camera ducks. Stages 3-5 are built on the same engine.
    /// </summary>
    public sealed partial class Town : WorldBase
    {
        public const float Pitch = 46f, BlockSize = 36f;
        public override float Bound => 158f;
        public readonly List<Building> Buildings = new List<Building>();
        readonly List<Building> _solid = new List<Building>();
        public PlayerCreature Player; public Ecosystem Eco; public CameraRig Rig; public AudioDirector Audio;
        public event Action<Building> OnDestroyed;
        public Vector3 BaseCenter { get; private set; }
        /// <summary>The storm drain you crawl out of: always on the far side of town from Fort Harrow.</summary>
        public Vector3 PlayerStart => -BaseCenter.normalized * (Bound - 16);

        enum BlockType { Suburb, Midtown, Downtown, Plaza, Park, Industrial, Base }
        readonly Dictionary<(int, int), BlockType> _blocks = new Dictionary<(int, int), BlockType>();
        Zone _suburb, _midtown, _downtown, _plaza, _park, _industrial, _base, _outskirts;
        float _tooSmallToast;
        Transform _decor;

        // pooled falling debris
        sealed class Chunk { public LifePart p; public Vector3 v, spin; public float life; }
        readonly List<Chunk> _chunks = new List<Chunk>();
        readonly List<LifePart> _ruins = new List<LifePart>();

        /// <summary>Things smaller than this are only ever a finger wide on the screen: their light models will do. (You walk in 2.4 units wide, seen from 44 away.)</summary>
        public override void Build(int seed)
        {
            Seed = seed; _tuned = 44; _few = CameraRig.UnitsFor(125, _tuned);
            _rng = new Rng(seed ^ 0x2A2A);
            Buildings.Clear(); _solid.Clear(); _blocks.Clear();
            SetupZones();
            _decor = new GameObject("Decor").transform; _decor.SetParent(transform, false);

            // lay out the grid: downtown core, a plaza, a midtown ring, parks, an industrial side and a base opposite it
            int side = _rng.Range(0, 4);
            var dirs = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) };
            var ind = dirs[side]; var bas = dirs[(side + 1) % 4];
            for (int i = -3; i <= 3; i++)
                for (int j = -3; j <= 3; j++)
                {
                    var c = new Vector2(i, j) * Pitch;
                    if (c.magnitude > Bound - 12) continue;
                    int ring = Mathf.Max(Mathf.Abs(i), Mathf.Abs(j));
                    BlockType t = ring <= 1 ? BlockType.Downtown : ring == 2 ? BlockType.Midtown : BlockType.Suburb;
                    if (i == 0 && j == 0) t = BlockType.Plaza;
                    if (ring >= 2 && (i * ind.Item1 + j * ind.Item2) >= 2 && Mathf.Abs(i * ind.Item2 + j * ind.Item1) <= 1) t = BlockType.Industrial;
                    if (ring == 3 && (i * bas.Item1 + j * bas.Item2) == 3 && Mathf.Abs(i * bas.Item2 + j * bas.Item1) <= 1) t = BlockType.Base;
                    _blocks[(i, j)] = t;
                }
            // three parks among the suburbs/midtown
            var candidates = new List<(int, int)>();
            foreach (var kv in _blocks) if (kv.Value == BlockType.Suburb || kv.Value == BlockType.Midtown) candidates.Add(kv.Key);
            for (int k = 0; k < 3 && candidates.Count > 0; k++) { int idx = _rng.Range(0, candidates.Count); _blocks[candidates[idx]] = BlockType.Park; candidates.RemoveAt(idx); }
            BaseCenter = new Vector3(bas.Item1, 0, bas.Item2) * Pitch * 3;
            BuildWorld();
        }

        public override float HeightAt(float x, float z)
        {
            // flat where you can walk; around Harrowgate the hills start right behind the last hedge
            if (Layout != 2) return 0;
            float d = Mathf.Sqrt(x * x + z * z) - Rim;
            return d <= 0 ? 0 : 0.62f * d * d / (d + 16) * (0.6f + 0.8f * Mathf.PerlinNoise(x * 0.02f + 7, z * 0.02f + 3));
        }

        public override Zone ZoneAt(Vector3 p)
        {
            if (new Vector2(p.x, p.z).magnitude > Bound - 8) return _outskirts;
            int i = Mathf.RoundToInt(p.x / Pitch), j = Mathf.RoundToInt(p.z / Pitch);
            if (!_blocks.TryGetValue((i, j), out var t)) return _outskirts;
            return t switch
            {
                BlockType.Suburb => _suburb, BlockType.Midtown => _midtown, BlockType.Downtown => _downtown, BlockType.Plaza => _plaza,
                BlockType.Park => _park, BlockType.Industrial => _industrial, _ => _base,
            };
        }

        public string ZoneName(Vector3 p) => ZoneAt(p).Name;

        // ------------------------------------------------------------------ construction

        /// <summary>A block of sixty little towers needs its full model for longer than a plain cloud of the same size.</summary>
        static float Grain(string model) => model == "megacity" || model == "citysprawl" ? 0.4f : 1;

        /// <summary>The right version of the model for how large it is on the screen, and a shadow only where one can be seen.</summary>
        void Dress(Building b)
        {
            if (b.P == null) return; float seen = b.Across * Grain(b.P.Model);
            b.P.Detail = seen < _few * 0.42f ? 2 : seen < _few ? 1 : 0; b.P.Shadow = b.Across > _few * 0.26f;
        }

        float _few, _tuned;
        /// <summary>You grow and the camera backs away: everything else gets smaller on the screen, and may be drawn more simply.</summary>
        void Retune()
        {
            if (Rig == null || Rig.Distance < 5 || Mathf.Abs(Rig.Distance / _tuned - 1) < 0.18f) return;
            _tuned = Rig.Distance; _few = CameraRig.UnitsFor(Fx.I != null && Fx.I.Quality < 0.6f ? 180 : 125, _tuned); foreach (var b in Buildings) if (b.Standing) Dress(b);
        }

        /// <summary>A building you chew apart. The footprint comes from the model itself, so what you bump into is what you see.</summary>
        /// <param name="turn">0 = its front faces the camera (south), 90 west, 180 north, -90 east</param>
        /// <param name="mass">how tall it counts as for toughness (its real height includes flags and antennas)</param>
        Building Put(string kind, string model, Vector2 c, float turn, float size, float tall, uint wall, uint roof, float req, float value, Dna dna, float mass)
        {
            var nb = ModelPack.GetRaw(model).B; var rot = Quaternion.Euler(0, turn, 0); var s = new Vector3(size, size * tall, size);
            var off = rot * new Vector3(nb.center.x * size, 0, nb.center.z * size); var ex = rot * new Vector3(nb.extents.x * size, 0, nb.extents.z * size);
            float hx = Mathf.Abs(ex.x), hz = Mathf.Abs(ex.z); if (Mathf.Abs(Mathf.Sin(turn * Mathf.Deg2Rad * 2)) > 0.2f) hx = hz = Mathf.Max(nb.extents.x, nb.extents.z) * size;
            float hp = Mathf.Max(30, hx * hz * 4 * mass * 0.14f);
            var p = new LifePart(transform, model, Palette.Hex(wall), Palette.Hex(roof));
            var b = new Building { Kind = kind, P = p, T = p.T, C = c + new Vector2(off.x, off.z), Half = new Vector2(hx, hz) * 0.94f, H = nb.max.y * size * tall, Hp = hp, MaxHp = hp, Req = req, Value = value, Dna = dna, Credit = new StructureCredit(hp), Base = new Vector3(c.x, 0.08f, c.y), Size = s, Rot = rot, Across = Mathf.Max(nb.size.x, nb.size.z, nb.size.y * tall) * size };
            Dress(b); Pose(b); Buildings.Add(b); _solid.Add(b);
            if (Layout == 4) _dry.Add(new Vector3(b.C.x, b.C.y, Mathf.Max(hx, hz) * 1.15f + 1.2f));
            return b;
        }

        static Snack S(string name, float req, float value, Dna dna, uint burst, string sound = "crunch", bool wet = false, bool leafy = false, bool electric = false) =>
            new Snack { Name = name, Req = req, Value = value, Dna = dna, Burst = Palette.Hex(burst), Sound = sound, Wet = wet, Leafy = leafy, Electric = electric };

        /// <summary>Everything small enough to swallow whole.</summary>
        static readonly Dictionary<string, Snack> Snacks = new Dictionary<string, Snack>
        {
            { "tree_a", S("tree", 0.6f, 6, Dna.Flora, 0x8AE05A, "leaf", leafy: true) }, { "tree_b", S("fir tree", 0.6f, 6, Dna.Flora, 0x5AC86A, "leaf", leafy: true) }, { "tree_c", S("cherry tree", 0.6f, 6, Dna.Flora, 0xFFB0D8, "leaf", leafy: true) }, { "palm", S("palm tree", 0.6f, 6, Dna.Flora, 0x8AE05A, "leaf", leafy: true) },
            { "holotree", S("glow tree", 0.6f, 6, Dna.Flora, 0xB48AFF, "leaf", leafy: true) }, { "forest_a", S("forest", 0.6f, 6, Dna.Flora, 0x5AC86A, "leaf", leafy: true) }, { "forest_b", S("forest", 0.6f, 6, Dna.Flora, 0x8AE05A, "leaf", leafy: true) },
            { "bush", S("bush", 0.5f, 1, Dna.Flora, 0x8AE05A, "leaf", leafy: true) }, { "flowers", S("flower bed", 0.4f, 1, Dna.Flora, 0xFF8AC0, "leaf", leafy: true) }, { "hedge", S("hedge", 0.7f, 1.5f, Dna.Flora, 0x6AC85A, "leaf", leafy: true) },
            { "fence", S("fence", 0.5f, 0.6f, Dna.Flora, 0xFFF4E0) }, { "bench", S("bench", 0.5f, 1, Dna.Mineral, 0xD8A060) }, { "hydrant", S("hydrant", 0.5f, 1, Dna.Alloy, 0x9AE8FF, "splash", wet: true) }, { "mailbox", S("mailbox", 0.5f, 1, Dna.Alloy, 0xFFFFFF, "clank") },
            { "lamp", S("street lamp", 0.8f, 2, Dna.Volt, 0xFFE08A, "zap", electric: true) }, { "lamp_neon", S("street lamp", 0.8f, 2, Dna.Volt, 0xFF8AF0, "zap", electric: true) }, { "trafficlight", S("traffic light", 0.8f, 2, Dna.Volt, 0xFFD24A, "zap", electric: true) }, { "neonsign", S("neon sign", 0.9f, 3, Dna.Volt, 0x7AF0FF, "zap", electric: true) },
            { "vending", S("vending machine", 0.8f, 3, Dna.Volt, 0xFF7AB0, "clank", electric: true) }, { "busstop", S("bus stop", 1.1f, 4, Dna.Alloy, 0xBFE8FF, "clank") }, { "billboard", S("billboard", 1.5f, 8, Dna.Alloy, 0xFF7AC0, "clank", electric: true) }, { "umbrella_cart", S("food cart", 0.8f, 3, Dna.Flesh, 0xFFD23C) },
            { "parasol", S("picnic table", 0.7f, 2, Dna.Flesh, 0xFF9AB0) }, { "pool", S("swimming pool", 1.2f, 4, Dna.Flesh, 0x7AE8FF, "splash", wet: true) }, { "trampoline", S("trampoline", 1f, 3, Dna.Alloy, 0x5AA0FF, "boing") }, { "swingset", S("swing set", 1f, 3, Dna.Alloy, 0xFF7A7A, "clank") }, { "slide", S("slide", 0.9f, 3, Dna.Alloy, 0x5AA0FF, "boing") },
            { "fountain", S("fountain", 1.7f, 12, Dna.Mineral, 0x9AF0FF, "splash", wet: true) }, { "statue", S("golden hot dog", 1.8f, 18, Dna.Mineral, 0xFFD84A, "clank") }, { "tent", S("tent", 0.8f, 3, Dna.Flesh, 0xD8C890) }, { "crate", S("crate", 0.5f, 1, Dna.Alloy, 0xE0B070) }, { "barrier", S("barrier", 0.6f, 1, Dna.Mineral, 0xFFD23C, "clank") },
            { "car_sedan", S("parked car", 1.15f, 6, Dna.Alloy, 0xFFFFFF, "clank") }, { "car_mini", S("parked car", 1.1f, 6, Dna.Alloy, 0xFFFFFF, "clank") }, { "car_pickup", S("parked car", 1.15f, 6, Dna.Alloy, 0xFFFFFF, "clank") }, { "car_van", S("parked car", 1.15f, 6, Dna.Alloy, 0xFFFFFF, "clank") }, { "hovercar", S("parked hovercar", 1.15f, 6, Dna.Alloy, 0x7AF0FF, "clank", electric: true) }, { "truck", S("parked truck", 1.5f, 12, Dna.Alloy, 0xFFFFFF, "clank") },
            { "farm", S("farm", 1f, 9, Dna.Flora, 0xFFE07A, "leaf", leafy: true) }, { "island", S("island", 1.1f, 8, Dna.Flora, 0xFFE8A0, "splash", wet: true) }, { "boat", S("ship", 0.8f, 6, Dna.Alloy, 0xFFFFFF, "splash", wet: true) }, { "cloud", S("cloud", 1.2f, 5, Dna.Volt, 0xFFFFFF, "puff") },
            { "duck", S("rubber duck", 0.6f, 4, Dna.Flesh, 0xFFE03A, "squeak") },
        };

        /// <summary>A snack: something you swallow just by walking over it. Outside the playable circle it is only scenery.</summary>
        Building Drop(string model, Vector2 c, float turn = 0, float size = 1, uint a = 0xFFFFFF, uint b = 0xFFFFFF, float y = 0.08f)
        {
            var s = Snacks[model]; var nb = ModelPack.GetRaw(model).B;
            var mat = s.Leafy ? Mats.Life("leafy", 0.7f, 1, 0.09f, 0, true) : null;
            var p = new LifePart(transform, model, Palette.Hex(a), Palette.Hex(b), mat);
            float across = Mathf.Max(nb.size.x, nb.size.y, nb.size.z) * size;
            float h = nb.max.y * size, r = Mathf.Clamp(Mathf.Max(nb.extents.x, nb.extents.z) * size * 0.6f, 0.3f, 2.6f);
            var o = new Building { Kind = s.Name, P = p, T = p.T, C = c, Half = new Vector2(r, r), H = h, Hp = 1, MaxHp = 1, Req = s.Req, Value = s.Value, Dna = s.Dna, Tree = true, Snack = s, Base = new Vector3(c.x, y, c.y), Size = Vector3.one * size, Rot = Quaternion.Euler(0, turn, 0), Across = across };
            Dress(o); Pose(o);
            if (c.magnitude < Bound - 1) Buildings.Add(o);
            return o;
        }

        static readonly uint[] Leaves = { 0x7ACB52, 0x8FD85A, 0x5FBF5A, 0xA6D84E, 0xFFB03C, 0xFF9AC8 };
        /// <summary>A tree in one of the town's colours; blossom and autumn are treats, not the rule.</summary>
        Building AddTree(Vector2 c, float size = 1, string model = null)
        {
            if (model == null) { float u = _rng.Value; model = u < 0.62f ? "tree_a" : u < 0.82f ? "tree_b" : "tree_c"; }
            uint leaf = model == "tree_c" ? (_rng.Chance(0.75f) ? 0xFFA8D0u : 0xFFE08Au) : model == "tree_b" ? (_rng.Chance(0.5f) ? 0x4FB86Au : 0x3FA05Eu) : _rng.Chance(0.86f) ? Leaves[_rng.Range(0, 4)] : Leaves[_rng.Range(4, 6)];
            return Drop(model, c, _rng.Range(0f, 360f), size * _rng.Range(0.85f, 1.25f), leaf);
        }

        /// <summary>A round body. Small ones (value 20 or less) are swallowed whole like trees; big ones are chewed like buildings.</summary>
        Building AddOrb(string kind, string model, Vector2 c, float r, uint a, uint b, float req, float value, Dna dna, float spin = 0, float size = 1.8f)
        {
            bool swallow = value <= 20f;   // instant food must stay tree-sized: everything is worth x55 out here
            float hp = swallow ? 1f : Mathf.Max(30f, r * r * r * 1.6f);
            var p = new LifePart(transform, model, Palette.Hex(a), Palette.Hex(b));
            var o = new Building { Kind = kind, P = p, T = p.T, C = c, Half = new Vector2(r, r) * 0.8f, H = r * 2, Hp = hp, MaxHp = hp, Req = req, Value = value, Dna = dna, Tree = swallow, Orb = true, Credit = swallow ? null : new StructureCredit(hp), Base = new Vector3(c.x, 0.3f + r, c.y), Size = Vector3.one * r * size, Spin = spin, Rot = Quaternion.Euler(_rng.Range(-18f, 18f), 0, _rng.Range(-18f, 18f)), Turned = _rng.Range(0f, 360f), Across = r * size };
            Dress(o); Pose(o); Buildings.Add(o); _solid.Add(o);
            return o;
        }

        // ------------------------------------------------------------------ collision

        static Vector2 Closest(Building b, Vector2 p) => new Vector2(Mathf.Clamp(p.x, b.C.x - b.Half.x, b.C.x + b.Half.x), Mathf.Clamp(p.y, b.C.y - b.Half.y, b.C.y + b.Half.y));

        public override Vector3 Resolve(Vector3 pos, float r)
        {
            pos = base.Resolve(pos, r);
            var p = new Vector2(pos.x, pos.z);
            foreach (var b in _solid)
            {
                if (!b.Standing || (b.Tree && !(b.Orb && r < b.Req))) continue;   // orbs are solid until you can swallow them
                if (Mathf.Abs(p.x - b.C.x) > b.Half.x + r || Mathf.Abs(p.y - b.C.y) > b.Half.y + r) continue;
                var q = Closest(b, p);
                var d = p - q;
                float min = r * 0.75f;
                if (d.sqrMagnitude < min * min)
                {
                    if (d.sqrMagnitude < 1e-5f)
                    {
                        // centre is inside the footprint: push out along the shallowest axis
                        float dx = b.Half.x - Mathf.Abs(p.x - b.C.x), dy = b.Half.y - Mathf.Abs(p.y - b.C.y);
                        if (dx < dy) p.x = b.C.x + Mathf.Sign(p.x - b.C.x) * (b.Half.x + min); else p.y = b.C.y + Mathf.Sign(p.y - b.C.y) * (b.Half.y + min);
                    }
                    else p = q + d.normalized * min;
                }
            }
            return new Vector3(p.x, pos.y, p.y);
        }

        // ------------------------------------------------------------------ destruction

        public override void DamageStructures(Vector3 at, float radius, float dmg, Instigator by)
        {
            var p = new Vector2(at.x, at.z);
            foreach (var b in Buildings)
            {
                if (!b.Standing) continue;
                if ((Closest(b, p) - p).sqrMagnitude > radius * radius) continue;
                if (b.Orb) continue;   // moons shrug off everything but the player
                if (b.Tree) { Fell(b, false, TownRules.TreeSpills(by)); continue; }   // trees the Bastion tramples leave no food
                Damage(b, dmg, by);
            }
        }

        public override bool HitStructure(Vector3 at, float r, float dmg, Instigator by)
        {
            var p = new Vector2(at.x, at.z);
            foreach (var b in _solid)
            {
                if (!b.Standing || b.Tree || at.y > b.H * Mathf.Clamp01(b.Duck) + 1) continue;
                if (Mathf.Abs(p.x - b.C.x) > b.Half.x + r || Mathf.Abs(p.y - b.C.y) > b.Half.y + r) continue;
                if (dmg > 0) Damage(b, dmg, by);
                return true;
            }
            return false;
        }

        void Damage(Building b, float dmg, Instigator by)
        {
            if (!b.Standing) return;
            if (b.Credit == null) b.Credit = new StructureCredit(b.MaxHp);
            bool collapsed = b.Credit.Damage(dmg, by);
            b.Hp = b.Credit.Hp;
            float f = b.Hp / b.MaxHp;
            int stage = f > 0.66f ? 0 : f > 0.33f ? 1 : 2;
            float hurt = Mathf.Clamp01(1 - f);
            if (Mathf.Abs(hurt - b.P.Fx.z) > 0.02f) { b.P.Fx.z = hurt; b.P.Push(); }
            if (stage > b.Stage)
            {
                b.Stage = stage;
                b.TiltAxis = new Vector3(_rng.Range(-1f, 1f), 0, _rng.Range(-1f, 1f)).normalized;
                b.Tilt = stage * 2.5f; b.SquashV -= 3.2f; b.Awake = true;
                Burst(b, 10 + stage * 8);
                Audio?.At("crack", b.Base, 0.6f + b.H * 0.01f);
            }
            if (collapsed) { b.KilledByPlayer = b.Credit.CreditPlayer; Collapse(b); }
        }

        const float FallTime = 0.95f;

        void Collapse(Building b)
        {
            b.CollapseT = 0;
            Burst(b, 26);
            float size = Mathf.Clamp01(b.H / 30f), half = Mathf.Max(b.Half.x, b.Half.y);
            if (!b.Orb) Fx.I.Dust(b.Base + Vector3.up * 0.4f, half * 1.1f, new Color(0.93f, 0.87f, 0.80f, 0.95f), 14 + (int)(size * 10), 1.9f);
            Rig?.Shake(0.25f + size * 0.45f);
            Audio?.At(b.Orb ? "boom" : "slam", b.Base, 0.6f + size * 0.4f);
        }

        void Fell(Building b, bool eaten, bool spill = true)
        {
            b.Stage = 3;
            b.T.gameObject.SetActive(false);
            var at = b.Base + Vector3.up * b.H * (b.Orb ? 0 : 0.45f); var s = b.Snack;
            if (eaten) Player.Consume(b.Value, b.Dna, at, 0.6f);
            else if (spill) Eco.SpawnMorsel(b.Base + Vector3.up, b.Value, b.Dna);
            var col = s != null ? s.Burst : b.P.A; float r = Mathf.Clamp(Mathf.Max(b.Half.x, b.H * 0.3f), 0.4f, 3f);
            if (s != null && s.Wet) { Fx.I.Burst(at, Palette.Hdr(col, 1.1f), 16, 5 + r * 2, r * 0.5f, 0.8f); Fx.I.Ring(b.Base + Vector3.up * 0.15f, Palette.Hdr(col, 1.2f), r * 0.4f, r * 2.2f, 0.5f); }
            else if (s != null && s.Electric) { Fx.I.Burst(at, Palette.Hdr(col, 2.6f), 12, 6 + r * 2, r * 0.3f, 0.4f); Look.Flash(at, col, 7 + r * 3, 1.6f, 0.25f); }
            else if (s != null && s.Leafy) Fx.I.Chips(at, col, Color.Lerp(col, Color.white, 0.25f), 16, 3 + r * 2f, r * 0.30f, 1.1f);
            else { Fx.I.Chips(at, b.P.A, col, 12, 4 + r * 1.5f, r * 0.24f); if (b.Orb) Fx.I.Burst(at, Palette.Hdr(col, 1.8f), 8, 4 + r, r * 0.4f, 0.6f); }
            if (eaten && s != null) Audio?.At(s.Sound, at, 0.5f);
        }

        /// <summary>Dust and pieces in the building's own colours.</summary>
        void Burst(Building b, int n)
        {
            var top = new Vector3(b.C.x, b.Orb ? b.Base.y : b.H * Mathf.Clamp(b.Duck, 0.1f, 1) * 0.7f, b.C.y);
            if (b.Orb) Fx.I.Burst(top, Palette.Hdr(Color.Lerp(Palette.Of(b.Dna), Color.white, 0.3f), 2.2f), n / 2, 5 + b.H, 0.6f + b.H * 0.08f, 0.8f);
            else { Fx.I.Burst(top, new Color(0.86f, 0.80f, 0.78f, 0.9f), n / 3, 3 + b.H * 0.15f, 1.2f + b.H * 0.05f, 1.6f, true); Fx.I.Chips(top, b.P.A, b.P.B, n / 2, 7 + b.H * 0.3f, 0.5f + b.H * 0.02f, 1.2f); }
            for (int i = 0; i < n / 3; i++) Throw(top + new Vector3(_rng.Range(-b.Half.x, b.Half.x), 0, _rng.Range(-b.Half.y, b.Half.y)), 0.5f + Mathf.Min(1.6f, b.H * 0.035f), b);
        }

        void Throw(Vector3 at, float size, Building from)
        {
            Chunk ch = null;
            foreach (var c in _chunks) if (c.life <= 0) { ch = c; break; }
            if (ch == null)
            {
                if (_chunks.Count > (Bootstrap.CurrentQuality == 0 ? 50 : 120)) return;
                ch = new Chunk { p = new LifePart(transform, "rubble_a", Color.white, Color.white, null, false) };
                _chunks.Add(ch);
            }
            string model = from.Orb ? "asteroid_a" : _rng.Chance(0.6f) ? "rubble_a" : "rubble_b";
            ch.p.SetModel(model); ch.p.A = from.P.A; ch.p.Push(); ch.p.T.gameObject.SetActive(true);
            ch.p.T.position = at; ch.p.T.localScale = Vector3.one * size * _rng.Range(0.6f, 1.4f); ch.p.T.rotation = Quaternion.Euler(_rng.Range(0f, 360f), _rng.Range(0f, 360f), 0);
            ch.v = new Vector3(_rng.Range(-1f, 1f), _rng.Range(0.6f, 1.6f), _rng.Range(-1f, 1f)) * (6 + size * 4);
            ch.spin = new Vector3(_rng.Range(-400f, 400f), _rng.Range(-400f, 400f), _rng.Range(-400f, 400f));
            ch.life = 1.8f;
        }

        // ------------------------------------------------------------------ every frame

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0 || Player == null) return;
            var pp = Player.transform.position;
            var p2 = new Vector2(pp.x, pp.z);
            float pr = Player.Radius;
            var s = Player.Genome != null ? Player.Genome.Current : Stats.Base;
            _tooSmallToast -= dt;
            float view = Rig != null ? Rig.Distance * 1.5f + 20 : 90;
            SightLine(); Retune();

            foreach (var b in Buildings)
            {
                if (b.CollapseT >= 0) { Fall(b, dt); continue; }
                if (b.Stage >= 3) continue;
                float gx = Mathf.Abs(p2.x - b.C.x) - b.Half.x, gy = Mathf.Abs(p2.y - b.C.y) - b.Half.y;
                if (gx > view || gy > view) { if (b.Awake) { b.Awake = false; b.Duck = 1; b.DuckV = b.Squash = b.SquashV = b.ChewFx = 0; Pose(b); } continue; }
                if (b.OrbitW != 0 && b.Host != null)
                {
                    if (!b.Host.Standing) { b.OrbitR += dt * 5; if (b.OrbitR > 60) b.OrbitW = 0; }   // the sun is gone: off they fly
                    b.OrbitA += b.OrbitW * dt; b.C = b.Host.C + new Vector2(Mathf.Cos(b.OrbitA), Mathf.Sin(b.OrbitA)) * b.OrbitR; if (b.C.magnitude > Bound - 2) b.C = b.C.normalized * (Bound - 2); b.Base = new Vector3(b.C.x, b.Base.y, b.C.y); b.Awake = true;
                }
                if (b.LampI > 0) Look.Glow(b.Base + Vector3.up * (b.Orb ? 0 : b.H), b.Lamp, b.LampR, b.LampI);
                if (!b.Tree || b.Airy || b.H > pr * 2.2f) Crouch(b, dt);
                if (b.ChewFx > 0 || b.Squash != 0 || b.SquashV != 0)
                {
                    b.ChewFx = Mathf.MoveTowards(b.ChewFx, 0, dt * 3); Spring.Step(ref b.Squash, ref b.SquashV, 0, 260, 11, dt, -0.3f, 0.3f); b.Awake = true;
                    if (b.ChewFx <= 0 && Mathf.Abs(b.Squash) < 0.002f && Mathf.Abs(b.SquashV) < 0.02f) b.Squash = b.SquashV = 0;
                }
                if (b.Spin != 0) b.Turned += b.Spin * dt;
                if (b.Awake || b.Spin != 0) Pose(b);
                if (b.Smoke > 0 && (b.SmokeT -= dt) <= 0) { b.SmokeT = 1 / b.Smoke; Fx.I.Burst(b.T.TransformPoint(b.Stack), b.StackCol, 1, 0.6f, b.StackCol.a > 1 ? 0.8f : 2.2f, 2.4f, b.StackCol.a <= 1); }

                if (!Player.IsAlive || !Player.Controllable) continue;
                if (gx > pr + 0.5f || gy > pr + 0.5f) continue;
                float dist = (Closest(b, p2) - p2).magnitude;
                if (dist > pr * 0.95f + 0.3f) continue;
                if (pr < b.Req)
                {
                    if (_tooSmallToast <= 0 && (!b.Tree || b.Orb)) { _tooSmallToast = 1.5f; b.SquashV -= 2.2f; b.Awake = true; TooBig?.Invoke(b); }
                    continue;
                }
                if (b.Tree) { Fell(b, true); continue; }
                float dps = 26f * s.Bite * (1 + s.Demolish) * Mathf.Pow(pr, 1.2f);
                Damage(b, dps * dt, Instigator.Player);
                b.ChewFx = 1;
                if (_rng.Chance(dt * 9)) b.SquashV += _rng.Chance(0.5f) ? 2.4f : -2.4f;
                if (_rng.Chance(dt * 8)) { var q = Closest(b, p2); Throw(new Vector3(q.x, Mathf.Min(b.H, pr * 2), q.y), 0.35f + pr * 0.1f, b); Player.Body.Swallow(0.15f); }
                if (_rng.Chance(dt * 4)) Audio?.Gulp(0.9f, true);
            }

            foreach (var c in _chunks)
            {
                if (c.life <= 0) continue;
                c.life -= dt;
                if (c.life <= 0) { c.p.T.gameObject.SetActive(false); continue; }
                c.v.y -= (Layout == 5 ? 4 : 22) * dt;
                var np = c.p.T.position + c.v * dt;
                if (np.y < 0.3f && Layout != 5) { np.y = 0.3f; c.v.y *= -0.35f; c.v.x *= 0.6f; c.v.z *= 0.6f; c.spin *= 0.5f; }
                c.p.T.position = np;
                c.p.T.Rotate(c.spin * dt);
                if (c.life < 0.4f) c.p.T.localScale *= 1 - dt * 3;
            }
            UpdateSky(dt, pp, pr);
        }

        /// <summary>Down it comes: squashed flat in a ball of dust (or, out in space, imploding), and the meat spills out.</summary>
        void Fall(Building b, float dt)
        {
            b.CollapseT += dt;
            float u = Mathf.Clamp01(b.CollapseT / FallTime), e = u * u;
            if (b.Orb)
            {
                float puff = u < 0.35f ? 1 + 0.16f * Mathf.Sin(u / 0.35f * Mathf.PI * 0.5f) : Mathf.Lerp(1.16f, 0.02f, (u - 0.35f) / 0.65f);
                b.T.localScale = b.Size * puff; b.T.rotation = Quaternion.AngleAxis(b.Turned + e * 260, Vector3.up) * b.Rot; b.P.Fx = new Vector4(u < 0.35f ? 0.25f : 0, 0, 1, 2 + u * 5); b.P.Push();
                if (b.Ring != null) b.Ring.T.localScale *= 1 + dt * 1.6f;
                if (_rng.Chance(dt * 30)) Fx.I.Burst(b.Base, Palette.Hdr(Palette.Of(b.Dna), 2.4f), 3, 6 + b.H, 0.8f + b.H * 0.05f, 0.6f);
            }
            else
            {
                float d = Mathf.Clamp(b.Duck, 0.1f, 1);
                b.T.position = b.Base + Vector3.down * b.H * 0.22f * e * d;
                b.T.localScale = new Vector3(b.Size.x * (1 + e * 0.22f), b.Size.y * Mathf.Lerp(Mathf.Max(0.42f, d), 0.08f, e), b.Size.z * (1 + e * 0.22f));
                b.T.rotation = Quaternion.AngleAxis(b.Tilt + e * 12, b.TiltAxis) * b.Rot;
                if (_rng.Chance(dt * 26)) Throw(new Vector3(b.C.x + _rng.Range(-b.Half.x, b.Half.x), b.H * d * (1 - e), b.C.y + _rng.Range(-b.Half.y, b.Half.y)), 0.5f + Mathf.Min(1.4f, b.H * 0.03f), b);
                if (_rng.Chance(dt * 22)) Fx.I.Burst(new Vector3(b.C.x + _rng.Range(-b.Half.x, b.Half.x), 0.5f, b.C.y + _rng.Range(-b.Half.y, b.Half.y)), new Color(0.88f, 0.83f, 0.80f, 0.85f), 3, 5, 2.2f + b.H * 0.05f, 1.5f, true);
            }
            if (u < 1) return;

            b.CollapseT = -1; b.Stage = 3;
            b.T.gameObject.SetActive(false); if (b.Ring != null) b.Ring.T.gameObject.SetActive(false);
            float half = Mathf.Max(b.Half.x, b.Half.y);
            if (!b.Orb) Ruin(b);
            // only the player's own demolition spills biomass; what the Bastion or artillery levels is just rubble
            // (this stopped boss fights from flooding the player with biomass and chaining Evolve screens)
            int n = b.KilledByPlayer ? Mathf.Clamp(2 + (int)(b.Value / 30), 2, 9) : 0;
            for (int i = 0; i < n; i++)
                Eco.SpawnMorsel(new Vector3(b.C.x + _rng.Range(-b.Half.x, b.Half.x) * 0.7f, 1, b.C.y + _rng.Range(-b.Half.y, b.Half.y) * 0.7f), b.Value / n, b.Dna);
            var ring = b.Orb ? Color.Lerp(Palette.Of(b.Dna), Color.white, 0.4f) : Palette.Hex(0xFFE0B0);
            Fx.I.Ring(new Vector3(b.C.x, 0.3f, b.C.y), Palette.Hdr(ring, b.Orb ? 2.4f : 1.1f), half, half * 3, 0.7f);
            if (b.Orb) { Look.Flash(b.Base, ring, 10 + half * 5, 3f, 0.5f); Fx.I.Burst(b.Base, Palette.Hdr(ring, 3f), 26, 10 + half * 2, 0.8f + half * 0.15f, 0.9f); }
            OnDestroyed?.Invoke(b);
        }

        void Ruin(Building b)
        {
            var p = new LifePart(_decor, "ruin", b.P.A, Color.white, null, false);
            p.T.position = new Vector3(b.C.x, 0.05f, b.C.y); p.T.localScale = new Vector3(b.Half.x * 2.1f, Mathf.Clamp(Mathf.Min(b.Half.x, b.Half.y) * 1.5f, 2f, 9f), b.Half.y * 2.1f); p.T.rotation = Quaternion.Euler(0, _rng.Chance(0.5f) ? 0 : 180, 0);
            _ruins.Add(p);
        }

        // ---------------------------------------------------------------- ducking

        struct Sight { public Vector3 P; public Vector2 ToCam; public float R, Slope; }
        readonly Sight[] _sight = new Sight[2]; int _sights;

        /// <summary>The lines from you (and from the boss, while it is framed with you) up to the camera.</summary>
        void SightLine()
        {
            _sights = 0; if (Rig == null || Rig.Cam == null) return;
            See(Player.transform.position, Player.Radius);
            if (Rig.FrameAlso.HasValue) See(Rig.FrameAlso.Value, Rig.FrameAlsoRadius * 0.6f);
            else if (Rig.Posing.HasValue) { var b = Rig.Posing.Value; float r = b.extents.x; See(new Vector3(b.center.x, Mathf.Max(0, b.min.y) + b.size.y * 0.1f + r * 0.55f, b.center.z), r); }   // the boss walks in: nothing hides it, down to its feet
        }

        void See(Vector3 p, float r)
        {
            var c = Rig.Cam.transform.position - p; var flat = new Vector2(c.x, c.z); float d = Mathf.Max(0.5f, flat.magnitude);
            _sight[_sights++] = new Sight { P = p, R = r, ToCam = flat / d, Slope = Mathf.Min(6, c.y / d) };
        }

        /// <summary>
        /// Nothing may hide you: whatever stands between you and the camera squashes down until your line of sight clears it,
        /// springs back up behind you, and wobbles. It costs no transparency, and the town looks as if it is cowering.
        /// </summary>
        void Crouch(Building b, float dt)
        {
            float want = 1;
            for (int i = 0; i < _sights; i++)
            {
                var g = _sight[i]; float rx = b.C.x - g.P.x, ry = b.C.y - g.P.z, along = rx * g.ToCam.x + ry * g.ToCam.y, side = Mathf.Abs(rx * g.ToCam.y - ry * g.ToCam.x);
                float ax = Mathf.Abs(g.ToCam.x), ay = Mathf.Abs(g.ToCam.y), deep = ax * b.Half.x + ay * b.Half.y, wide = ay * b.Half.x + ax * b.Half.y, over = wide + g.R * 0.6f - side;
                if (along + deep <= 0 || over <= 0) continue;
                float top = g.P.y - g.R * 0.55f + Mathf.Max(0, along - deep) * g.Slope;
                float tall = b.Airy ? b.Base.y + b.H : b.H; if (tall <= top) continue;
                want = Mathf.Min(want, Mathf.Lerp(1, Mathf.Max(0.03f, top / tall), Mathf.Clamp01(over / Mathf.Max(0.8f, g.R * 0.5f))));
            }
            if (want >= 1 && b.Duck == 1 && b.DuckV == 0) return;
            b.Awake = true; Spring.Step(ref b.Duck, ref b.DuckV, want, 150, 17, dt, 0.02f, 1.12f);
            if (want >= 1 && Mathf.Abs(b.Duck - 1) < 0.002f && Mathf.Abs(b.DuckV) < 0.01f) { b.Duck = 1; b.DuckV = 0; }
        }

        /// <summary>Puts a body where its springs say it is: ducked, squashed, leaning, shivering while you chew on it.</summary>
        void Pose(Building b)
        {
            float duck = b.Duck, sy = 1, sx = 1, down = 0;
            if (b.Airy) sy = sx = Mathf.Clamp(duck, 0.12f, 1.1f) * (1 - 0.45f * b.P.Fx.z); else if (b.Orb) down = (1 - Mathf.Min(1, duck)) * b.H; else { sy = duck < 1 ? Mathf.Max(0.42f, duck) : duck; sx = 1 + (1 - Mathf.Min(1, sy)) * 0.10f; down = Mathf.Max(0, sy - duck) * b.H; }
            sy *= 1 + b.Squash; sx *= 1 - b.Squash * 0.5f;
            var at = b.Base + Vector3.down * down;
            if (b.ChewFx > 0) at += new Vector3(Mathf.Sin(Time.time * 47), 0, Mathf.Cos(Time.time * 39)) * b.ChewFx * 0.07f;
            b.T.position = at; b.T.localScale = new Vector3(b.Size.x * sx, b.Size.y * sy, b.Size.z * sx);
            var r = b.Spin != 0 || b.Turned != 0 ? b.Rot * Quaternion.AngleAxis(b.Turned, Vector3.up) : b.Rot;
            b.T.rotation = b.Tilt > 0 ? Quaternion.AngleAxis(b.Tilt + Mathf.Sin(Time.time * 30) * b.ChewFx * 0.6f, b.TiltAxis) * r : r;
            if (b.Duck == 1 && b.DuckV == 0 && b.ChewFx <= 0 && b.Squash == 0 && b.SquashV == 0) b.Awake = false;
        }

        /// <summary>Raised when the player bumps something it's too small to break (UI shows a hint).</summary>
        public Action<Building> TooBig;

        public int Remaining { get { int n = 0; foreach (var b in Buildings) if (b.Standing && !b.Tree) n++; return n; } }

        public override void Clear()
        {
            base.Clear();
            Buildings.Clear(); _solid.Clear(); _chunks.Clear(); _ruins.Clear(); ClearSky();
        }
    }
}
