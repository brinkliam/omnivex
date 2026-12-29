using System.Collections.Generic;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// The player's visible body: a sculpted form that changes with its size (hatchling, tadpole, brute, kaiju, mountain
    /// back, star manta), wearing one real part for every mutation it has taken. Everything is alive: eyes follow the next
    /// meal and blink, the jaw opens for food and snaps shut on it, the tail and legs move at the pace it travels.
    /// Body units: 1 = the creature's diameter, +z forward, the ground is at y = -0.425.
    /// </summary>
    public sealed class CreatureBody : MonoBehaviour
    {
        // ---------------------------------------------------------------- the six forms

        struct Form { public Vector3 Eye, Look; public float EyeR; public Vector2 Hinge; public float Tail, Legs, Flap, Shoulder; }
        static readonly Form[] Forms =
        {
            new Form { Eye = new Vector3(0.165f, 0.225f, 0.235f), EyeR = 0.135f, Look = new Vector3(0.10f, 0.62f, 1), Hinge = new Vector2(-0.10f, 0.02f), Tail = 0.20f, Legs = 0, Flap = 0.09f },
            new Form { Eye = new Vector3(0.185f, 0.225f, 0.300f), EyeR = 0.125f, Look = new Vector3(0.14f, 0.62f, 1), Hinge = new Vector2(-0.08f, 0.05f), Tail = 0.19f, Legs = 0.16f, Flap = 0.05f },
            new Form { Eye = new Vector3(0.175f, 0.265f, 0.330f), EyeR = 0.108f, Look = new Vector3(0.14f, 0.62f, 1), Hinge = new Vector2(-0.06f, 0.10f), Tail = 0.18f, Legs = 0.19f, Flap = 0 },
            new Form { Eye = new Vector3(0.150f, 0.335f, 0.390f), EyeR = 0.088f, Look = new Vector3(0.16f, 0.60f, 1), Hinge = new Vector2(0.02f, 0.16f), Tail = 0.20f, Legs = 0.20f, Flap = 0.05f },
            new Form { Eye = new Vector3(0.170f, 0.235f, 0.430f), EyeR = 0.092f, Look = new Vector3(0.16f, 0.60f, 1), Hinge = new Vector2(-0.04f, 0.16f), Tail = 0.12f, Legs = 0.17f, Flap = 0 },
            new Form { Eye = new Vector3(0.165f, 0.200f, 0.420f), EyeR = 0.100f, Look = new Vector3(0.14f, 0.60f, 1), Hinge = new Vector2(-0.06f, 0.14f), Tail = 0.17f, Legs = 0, Flap = 0.16f },
        };
        /// <summary>Which body a size tier wears: a new one every three tiers, and always a new one in a new kind of world.</summary>
        public static int FormFor(int tier) => Mathf.Clamp(tier / 3, 0, 5);
        const float GroundY = -0.425f;

        // ---------------------------------------------------------------- mutation parts

        enum Fit { Skin, Jaw, Rail, Foot, Skirt, Crown, Disc }
        sealed class Organ
        {
            public LifePart P; public Transform T; public string Kind; public Fit Fit; public Vector3 From, Dir; public float Size, Sink, Roll, Born, Phase; public bool Flip, Hidden; public int Index;
            public Vector3 Pos; public Quaternion Rot;
        }

        Transform _pivot, _jawT;
        LifePart _body, _eyeL, _eyeR, _lidL, _lidR, _hat;
        readonly List<Organ> _organs = new List<Organ>();
        readonly Dictionary<string, int> _haveLevels = new Dictionary<string, int>();
        Material _mat, _ringMat; SkinDef _skinDef; Color _a, _b;
        int _form = -1; string _hatId;

        // ---------------------------------------------------------------- state fed by the player

        public Vector3 Velocity;
        public float Speed01;
        /// <summary>Metres per second and the drawn diameter: the feet use them to match the ground.</summary>
        public float GroundSpeed, Diameter = 1;
        public float ChargeVolt { set => _charge = value; }
        /// <summary>What the eyes follow (nearest meal or danger), if anything.</summary>
        public Vector3? LookAt;
        /// <summary>0..1: food is within reach, open wide.</summary>
        public float Appetite;
        /// <summary>0..1: a bigger hunter is close (wide worried eyes) and how hurt it is.</summary>
        public float Fear, Weak;
        /// <summary>0..1 golden glow while a feast is on.</summary>
        public float Feast;
        public bool Dashing, Dead;
        public int FormIndex => Mathf.Max(0, _form);
        public Color Paint => _a; public Color Trim => _b;
        public Color GlowColor => Palette.Hex(_skinDef.Glow);

        float _t, _phase, _step, _charge, _jaw, _jawV, _chomp, _squash, _squashV, _flash, _molt, _blink = 2, _blinkT = 1, _joy, _dead;
        Vector2 _gaze; float _turn, _lastYaw;

        public void Init(SkinDef skin)
        {
            _mat = Mats.Hero();
            _pivot = new GameObject("Pivot").transform; _pivot.SetParent(transform, false);
            _body = new LifePart(_pivot, "hero0", Color.white, Color.white, _mat);
            _jawT = new GameObject("Jaw").transform; _jawT.SetParent(_pivot, false);
            _eyeR = new LifePart(_pivot, "hero_eye", Color.white, Color.white, _mat, false); _eyeL = new LifePart(_pivot, "hero_eye", Color.white, Color.white, _mat, false);
            _lidR = new LifePart(_pivot, "hero_lid", Color.white, Color.white, _mat, false); _lidL = new LifePart(_pivot, "hero_lid", Color.white, Color.white, _mat, false);
            ApplySkin(skin);
            SetForm(0);
        }

        // ---------------------------------------------------------------- skins and hats

        public void ApplySkin(SkinDef skin)
        {
            _skinDef = skin;
            _a = Palette.Hex(skin.Main); _b = Palette.Hex(skin.Trim);
            _mat.SetVector("_Skin", new Vector4((int)skin.Pattern, skin.MarkScale, skin.MarkGlow, 1)); _mat.SetColor("_SkinCol", Palette.Hex(skin.Mark));
            CritterFactory.Spawn1 = _a; CritterFactory.Spawn2 = _b;
            foreach (var p in All()) { p.A = _a; p.B = _b; p.Push(); }
        }

        IEnumerable<LifePart> All()
        {
            if (_body == null) yield break;
            yield return _body; yield return _eyeL; yield return _eyeR; yield return _lidL; yield return _lidR;
            if (_hat != null) yield return _hat;
            foreach (var o in _organs) if (o.P != null) yield return o.P;
        }

        /// <param name="id">a hat model ("hat_party") or null for none</param>
        public void SetHat(string id)
        {
            _hatId = id;
            if (string.IsNullOrEmpty(id) || !ModelPack.Has(id)) { if (_hat != null) _hat.T.gameObject.SetActive(false); return; }
            _hat ??= new LifePart(_pivot, id, Palette.Hex(0xFF4F7B), Palette.Hex(0xFFE04A));
            _hat.T.gameObject.SetActive(true); _hat.SetModel(id); _hat.Push(); SeatHat();
        }

        void SeatHat()
        {
            if (_hat == null || !_hat.T.gameObject.activeSelf) return;
            var f = Forms[_form]; bool crowned = _haveLevels.ContainsKey("crown");
            ModelPack.Surface(_body.Model, new Vector3(0, 0, f.Eye.z - f.EyeR * 1.1f), Vector3.up, out var p, out var n);
            float size = f.EyeR * 3.1f + 0.05f;
            _hat.T.localPosition = new Vector3(0, p.y - 0.035f + (crowned ? 0.1f : 0), p.z); _hat.T.localScale = Vector3.one * size;
            _hat.T.localRotation = Quaternion.Euler(-6, 0, 7) * Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, new Vector3(0, n.y, n.z).normalized), 0.4f);
        }

        // ---------------------------------------------------------------- forms

        /// <summary>Changes the whole body. Every part moves to its place on the new one.</summary>
        public void SetForm(int f)
        {
            if (f == _form) return;
            bool first = _form < 0; _form = f;
            var F = Forms[f];
            _body.SetModel("hero" + f);
            _jawT.localPosition = new Vector3(0, F.Hinge.x, F.Hinge.y);
            _eyeR.T.localPosition = _lidR.T.localPosition = F.Eye; _eyeL.T.localPosition = _lidL.T.localPosition = new Vector3(-F.Eye.x, F.Eye.y, F.Eye.z);
            foreach (var e in new[] { _eyeL, _eyeR, _lidL, _lidR }) e.T.localScale = Vector3.one * F.EyeR;
            foreach (var o in _organs) Seat(o);
            SeatHat();
            if (!first) { _molt = 1; _flash = 1; _squashV -= 9; }
        }

        // ---------------------------------------------------------------- growing parts

        /// <summary>Adds parts for any mutation levels not yet represented. Existing parts stay, so growth is cumulative.</summary>
        public void Sync(Genome g, bool animate)
        {
            SetForm(FormFor(g.Tier));
            foreach (var kv in g.Levels)
            {
                var def = MutationCatalog.Get(kv.Key);
                int have = _haveLevels.TryGetValue(kv.Key, out var h) ? h : 0;
                if (kv.Value > have) Wear(def.Part);
                for (int lvl = have + 1; lvl <= kv.Value; lvl++) Grow(def.Part, lvl);
                _haveLevels[kv.Key] = kv.Value;
            }
            if (!animate) foreach (var o in _organs) o.Born = -9;
            else { _molt = 1; _squashV -= 7; _joy = 1.6f; }
            SeatHat();
        }

        public void Clear()
        {
            foreach (var o in _organs) if (o.T != null) Destroy(o.T.gameObject);
            _organs.Clear(); _haveLevels.Clear(); _worn.Clear(); _flash = 0; _molt = 0;
            SetForm(0); SeatHat();
        }

        // ---------------------------------------------------------------- one showpiece per place

        /// <summary>
        /// Twenty powers at once made a ball of spikes without a face. Every power still shows the moment you pick it, but each part of the body wears one
        /// at a time: a new one on the back takes over from the old one there, which has been absorbed (it works on, of course).
        /// </summary>
        static string Place(string part) => part switch
        {
            "eyes" or "lure" or "crown" => "head", "maw" or "crusher" => "mouth", "siphons" or "acid" or "membrane" or "hull" => "sides", "cilia" or "stomp" or "tentacles" => "feet", "chameleon" => "skin", "gravity" => "air", _ => "back",
        };
        readonly Dictionary<string, string> _worn = new Dictionary<string, string>();

        void Wear(string part)
        {
            var place = Place(part); if (_worn.TryGetValue(place, out var old) && old == part) return;
            _worn[place] = part;
            foreach (var o in _organs) { if (o.Kind == old) { o.Hidden = true; o.T.gameObject.SetActive(false); } else if (o.Kind == part && o.Hidden) { o.Hidden = false; o.Born = _t; o.T.gameObject.SetActive(true); } }
        }

        Organ Add(string kind, string model, Vector3 from, Vector3 dir, float size, Fit fit = Fit.Skin, float roll = 0, float sink = 0.05f, bool flip = false, bool shadow = false)
        {
            var parent = fit == Fit.Jaw ? _jawT : _pivot;
            var o = new Organ { Kind = kind, From = from, Dir = dir.normalized, Size = size, Fit = fit, Roll = roll, Sink = sink, Flip = flip, Born = _t, Phase = _organs.Count * 1.7f, Index = _organs.Count };
            o.P = new LifePart(parent, model, _a, _b, _mat, shadow); o.T = o.P.T;
            _organs.Add(o); Seat(o);
            return o;
        }

        void Both(string kind, string model, Vector3 from, Vector3 dir, float size, Fit fit = Fit.Skin, float roll = 0, float sink = 0.05f, bool shadow = false)
        {
            Add(kind, model, from, dir, size, fit, roll, sink, false, shadow);
            Add(kind, model, new Vector3(-from.x, from.y, from.z), new Vector3(-dir.x, dir.y, dir.z), size, fit, -roll, sink, true, shadow);
        }

        void Seat(Organ o)
        {
            var model = _body.Model; var t = o.T; Vector3 p, n;
            switch (o.Fit)
            {
                case Fit.Rail:
                    ModelPack.Surface(model, new Vector3(o.From.x, 0, o.From.z), Vector3.up, out p, out n);
                    o.Pos = p - Vector3.up * o.Sink * o.Size; o.Rot = Quaternion.Euler(-4, 0, -o.From.x * 90);
                    break;
                case Fit.Foot:
                    ModelPack.Surface(model, new Vector3(0, -0.2f, o.From.z), new Vector3(o.Dir.x, -0.35f, 0), out p, out n);
                    o.Pos = new Vector3(p.x * 0.96f, GroundY, o.From.z); o.Rot = Quaternion.Euler(0, Mathf.Sign(o.Dir.x) * 16, 0);
                    break;
                case Fit.Skirt:
                    ModelPack.Surface(model, new Vector3(0, -0.06f, 0), Vector3.right, out p, out n);
                    o.Pos = new Vector3(0, -0.05f, -0.03f); o.Rot = Quaternion.identity; t.localScale = Vector3.one * (o.Size = Mathf.Clamp(p.x / 0.4f, 0.8f, 1.5f) * o.Sink);
                    break;
                case Fit.Crown:
                    ModelPack.Surface(model, new Vector3(0, 0, Forms[_form].Eye.z - Forms[_form].EyeR * 1.2f), Vector3.up, out p, out n);
                    o.Pos = new Vector3(0, p.y - 0.03f, p.z); o.Rot = Quaternion.Euler(-8, 0, 0);
                    break;
                case Fit.Disc:
                    o.Pos = new Vector3(0, GroundY + 0.06f, 0); o.Rot = Quaternion.identity;
                    break;
                default:
                    ModelPack.Surface(model, o.From, o.Dir, out p, out n);
                    n = Vector3.Slerp(n, o.Dir, 0.45f).normalized;
                    o.Pos = p - n * o.Sink * o.Size; o.Rot = Quaternion.LookRotation(n, Mathf.Abs(n.y) > 0.93f ? Vector3.forward : Vector3.up) * Quaternion.Euler(0, 0, o.Roll);
                    if (o.Fit == Fit.Jaw) o.Pos -= _jawT.localPosition;
                    break;
            }
            t.localPosition = o.Pos; t.localRotation = o.Rot; t.localScale = new Vector3(o.Flip && Mirrored(o.Kind) ? -o.Size : o.Size, o.Size, o.Size);
        }

        static bool Mirrored(string kind) => kind == "crusher";

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        void Grow(string part, int level)
        {
            var mid = V(0, 0, -0.05f); float big = 1 + (level - 1) * 0.14f;
            switch (part)
            {
                case "tentacles":
                    if (level == 1) { Both(part, "p_tentacle", V(0, -0.12f, 0.05f), V(1, -0.12f, 0.1f), 0.62f); Both(part, "p_tentacle", V(0, -0.12f, -0.12f), V(1, -0.1f, -0.7f), 0.66f); }
                    else if (level == 2) Both(part, "p_tentacle", V(0, 0.02f, -0.1f), V(1, 0.35f, -0.25f), 0.7f);
                    else Both(part, "p_tentacle", V(0, -0.1f, 0.12f), V(1, -0.05f, 0.75f), 0.74f);
                    break;
                case "spines":
                    if (level == 1) { Both(part, "p_spine", mid, V(0.75f, 0.8f, 0.05f), 0.27f); Both(part, "p_spine", V(0, 0, -0.18f), V(0.7f, 0.75f, -0.3f), 0.25f); }
                    else if (level == 2) { Both(part, "p_spine", mid, V(1, 0.3f, -0.1f), 0.3f); Both(part, "p_spine", V(0, 0, 0.06f), V(1, 0.45f, 0.3f), 0.27f); }
                    else { Both(part, "p_spine", V(0, 0, -0.15f), V(1, 0.05f, -0.55f), 0.34f); Both(part, "p_spine", mid, V(0.35f, 1, -0.1f), 0.33f); }
                    break;
                case "plates":
                    if (level == 1) { Add(part, "p_plate", V(0, 0, -0.1f), V(0, 1, -0.25f), 0.36f, sink: 0.12f, shadow: true); Both(part, "p_plate", V(0, 0, -0.12f), V(0.8f, 0.75f, -0.3f), 0.32f, sink: 0.12f); }
                    else if (level == 2) { Both(part, "p_plate", V(0, 0, 0), V(1, 0.35f, 0.12f), 0.33f, sink: 0.12f); Add(part, "p_plate", V(0, 0, -0.3f), V(0, 1, -0.7f), 0.3f, sink: 0.12f); }
                    else { Both(part, "p_plate", V(0, -0.02f, -0.2f), V(1, 0.05f, -0.5f), 0.36f, sink: 0.12f); Add(part, "p_plate", V(0, 0, 0.08f), V(0, 1, 0.1f), 0.33f, sink: 0.12f); }
                    break;
                case "siphons":
                    Both(part, "p_siphon", V(0.12f, level == 2 ? 0.12f : 0, -0.1f), level == 1 ? V(0.55f, 0.05f, -1) : level == 2 ? V(0.7f, 0.6f, -0.9f) : V(1, -0.1f, -0.6f), 0.25f * big, sink: 0.1f);
                    break;
                case "lure":
                    Add(part, "p_lure", V((level - 2) * (level == 1 ? 0 : 0.12f), 0, 0.12f), V((level == 1 ? 0 : level == 2 ? 0.35f : -0.35f), 1, 0.75f), 0.58f);
                    break;
                case "eyes":
                    if (level == 1) Both(part, "p_eyestalk", V(0, 0.05f, 0.1f), V(0.75f, 1, 0.15f), 0.42f); else Both(part, "p_eyestalk", V(0, 0.05f, -0.1f), V(0.9f, 0.9f, -0.35f), 0.36f);
                    break;
                case "maw":
                    if (level == 1) Both(part, "p_fang", V(0.1f, -0.14f, 0.2f), V(0.75f, 0.05f, 1), 0.3f, Fit.Jaw); else if (level == 2) Both(part, "p_fang", V(0.1f, -0.14f, 0.1f), V(1, 0.05f, 0.55f), 0.27f, Fit.Jaw); else Both(part, "p_fang", V(0.02f, -0.16f, 0.2f), V(0.3f, 0, 1), 0.24f, Fit.Jaw);
                    break;
                case "bulk":
                    if (level == 1) Add(part, "p_hump", V(0, 0, -0.14f), V(0, 1, -0.5f), 0.52f, sink: 0.12f, shadow: true); else Both(part, "p_hump", V(0, 0, -0.1f), level == 2 ? V(0.9f, 0.6f, -0.35f) : V(1, 0, -0.1f), 0.4f, sink: 0.12f, shadow: true);
                    break;
                case "acid":
                    if (level == 1) Both(part, "p_acid", V(0, 0, 0), V(1, 0.3f, -0.12f), 0.27f); else if (level == 2) Both(part, "p_acid", V(0, 0, -0.15f), V(0.8f, 0.75f, -0.45f), 0.25f); else Both(part, "p_acid", V(0, 0, 0.1f), V(1, 0.05f, 0.35f), 0.23f);
                    break;
                case "membrane":
                    if (level == 1) Both(part, "p_frill", V(0, 0.02f, -0.05f), V(1, 0.45f, -0.35f), 0.6f, roll: 18); else if (level == 2) Add(part, "p_frill", V(0, 0, -0.1f), V(0, 1, -0.45f), 0.62f, roll: 90); else Both(part, "p_frill", V(0, 0, -0.2f), V(1, 0.15f, -0.9f), 0.56f, roll: 8);
                    break;
                case "volt":
                    if (level == 1) Add(part, "p_volt", V(0, 0, -0.08f), V(0, 1, -0.35f), 0.38f); else Both(part, "p_volt", V(0, 0, -0.08f), level == 2 ? V(0.8f, 0.8f, -0.2f) : V(1, 0.3f, -0.5f), 0.31f);
                    break;
                case "cilia": Add(part, "p_cilia", mid, Vector3.up, 1, Fit.Skirt, 0, 0.94f + level * 0.09f); break;
                case "spores":
                    if (level == 1) { Both(part, "p_spore", V(0, 0, -0.05f), V(0.7f, 0.9f, -0.15f), 0.27f); Add(part, "p_spore", V(0, 0, -0.2f), V(0.15f, 1, -0.6f), 0.33f); }
                    else { Both(part, "p_spore", V(0, 0, -0.15f), V(1, 0.4f, -0.4f), 0.28f); Add(part, "p_spore", V(0, 0, 0.05f), V(-0.15f, 1, 0.05f), 0.24f); }
                    break;
                case "gravity":
                    Add(part, "p_gravity", V(0, 0, -0.05f), V(0, 1, -0.2f), 0.44f + level * 0.08f);
                    if (level == 1)
                    {
                        var go = new GameObject("gravityRing"); go.transform.SetParent(_pivot, false); go.AddComponent<MeshFilter>().sharedMesh = MeshKit.QuadXZ();
                        var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = _ringMat = Mats.Glow(Palette.Hdr(Palette.Of(Dna.Void), 1.4f), 1, 0.05f, true); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        var o = new Organ { Kind = "ring", T = go.transform, Fit = Fit.Disc, Size = 3.2f, Born = _t }; _organs.Add(o); Seat(o);
                    }
                    break;
                case "crown": Add(part, "p_crown", mid, Vector3.up, 0.42f, Fit.Crown, shadow: true); break;
                case "hull":
                    if (level == 1) { Both(part, "p_hull", V(0, 0, 0), V(1, 0.25f, 0.05f), 0.34f, sink: 0.0f); Both(part, "p_hull", V(0, 0, -0.15f), V(0.8f, 0.7f, -0.25f), 0.31f, sink: 0.0f); }
                    else if (level == 2) Both(part, "p_hull", V(0, 0, -0.2f), V(1, 0.1f, -0.7f), 0.34f, sink: 0.0f); else { Add(part, "p_hull", V(0, 0, -0.1f), V(0, 1, -0.3f), 0.38f, sink: 0.0f); Both(part, "p_hull", V(0, 0, 0.1f), V(1, 0.2f, 0.45f), 0.29f, sink: 0.0f); }
                    break;
                case "railspine":
                    if (level == 1) Add(part, "p_rail", V(0, 0, -0.1f), Vector3.up, 0.86f, Fit.Rail, sink: -0.02f, shadow: true); else Both(part, "p_rail", V(level == 2 ? 0.2f : 0.32f, 0, -0.12f), Vector3.up, 0.72f, Fit.Rail, sink: -0.02f);
                    break;
                case "emp":
                    if (level == 1) Add(part, "p_emp", V(0, 0, -0.18f), V(0, 1, -0.75f), 0.42f); else Both(part, "p_emp", V(0, 0, -0.05f), level == 2 ? V(0.85f, 0.8f, 0.1f) : V(1, 0.2f, -0.6f), 0.33f);
                    break;
                case "crusher": Both(part, "p_crusher", V(0.05f, level == 2 ? -0.16f : -0.1f, 0.18f), level == 1 ? V(0.8f, -0.05f, 1) : level == 2 ? V(1, -0.2f, 0.7f) : V(0.55f, 0.25f, 1), 0.4f * big); break;
                case "stomp":
                    if (level == 1) Both(part, "p_stomp", V(0, 0, 0.2f), V(1, 0, 0), 0.32f, Fit.Foot, shadow: true); else Both(part, "p_stomp", V(0, 0, level == 2 ? -0.24f : -0.02f), V(1, 0, 0), 0.34f, Fit.Foot, shadow: true);
                    break;
                case "chameleon":
                    if (level == 1) { Both(part, "p_scale", V(0, 0, 0), V(1, 0.55f, -0.1f), 0.34f, sink: 0); Add(part, "p_scale", V(0, 0, -0.1f), V(0, 1, -0.5f), 0.36f, sink: 0); } else { Both(part, "p_scale", V(0, 0, -0.2f), V(1, 0.3f, -0.6f), 0.36f, sink: 0); Both(part, "p_scale", V(0, 0, 0.1f), V(0.6f, 1, 0.1f), 0.26f, sink: 0); }
                    break;
                case "reactor": Add(part, "p_reactor", V(0, 0, -0.1f), V(0, 0.75f, -0.9f), 0.44f, shadow: true); break;
                default: Add(part, "p_star", mid, V(0, 1, -0.3f), 0.35f); break;
            }
        }

        // ---------------------------------------------------------------- reactions

        /// <summary>A bite went down: the jaw snaps, the throat bulges, the eyes smile.</summary>
        public void Swallow(float amount) { _chomp = 1; _squashV += 3f + amount * 7f; _joy = Mathf.Min(1.2f, _joy + 0.25f + amount * 0.5f); }
        public void Hit() { _flash = 1; _squashV += 8; _joy = 0; _blinkT = 0; }

        // ---------------------------------------------------------------- every frame

        void LateUpdate()
        {
            float dt = Time.deltaTime; if (_body == null || dt <= 0) return;
            _t += dt; var F = Forms[_form];
            float yawNow = transform.eulerAngles.y; _turn = Mathf.Lerp(_turn, Mathf.DeltaAngle(_lastYaw, yawNow) / dt, 1 - Mathf.Exp(-dt * 8)); _lastYaw = yawNow;
            float rel = Mathf.Min(5, GroundSpeed / Mathf.Max(0.05f, Diameter));

            // body: spring squash for bites and hits, stretch with speed, breathing at rest, a big swell when it changes
            Spring.Step(ref _squash, ref _squashV, 0, 240, 13, dt, -0.34f, 0.34f);
            _molt = Mathf.MoveTowards(_molt, 0, dt * 1.1f); _flash = Mathf.MoveTowards(_flash, 0, dt * 4.5f); _joy = Mathf.MoveTowards(_joy, 0, dt * 0.9f);
            _dead = Mathf.MoveTowards(_dead, Dead ? 1 : 0, dt * 2.5f);
            float breathe = Mathf.Sin(_t * 2.4f) * 0.022f * (1 - _dead), stretch = Speed01 * 0.07f + (Dashing ? 0.2f : 0), swell = Mathf.Sin(_molt * Mathf.PI * 3) * _molt * 0.14f;
            var size = new Vector3(1 + _squash * 0.6f - stretch * 0.45f + breathe + swell + _dead * 0.12f, 1 - _squash - stretch * 0.35f - breathe + swell - _dead * 0.32f, 1 + _squash * 0.35f + stretch + swell + _dead * 0.08f);
            _phase += dt * (3.6f + rel * 3.4f); _step += dt * Mathf.Min(17, 7.2f * rel);
            float walk = Mathf.Clamp01(rel * 1.4f), hop = F.Legs > 0 ? Mathf.Abs(Mathf.Sin(_step)) * 0.035f * walk : Mathf.Sin(_t * 2.2f) * 0.018f;
            _pivot.localScale = size;
            _pivot.localPosition = new Vector3(0, GroundY * (1 - size.y) + hop, 0);
            _pivot.localRotation = Quaternion.Euler(Dashing ? 7 : -3 + Mathf.Sin(_step * 2) * 1.5f * walk, Mathf.Sin(_phase - 0.8f) * 3.5f * walk, F.Legs > 0 ? Mathf.Sin(_step) * 3f * walk : 0);

            // jaw: hangs a little open, gapes for food, slams shut on a bite
            float gape = Dead ? 0.3f : _chomp > 0.45f ? -0.02f : Dashing ? 0.55f : 0.05f + Appetite * 0.5f + _joy * 0.06f + Mathf.Sin(_t * 2.4f) * 0.02f; _chomp = Mathf.MoveTowards(_chomp, 0, dt * 5);
            Spring.Step(ref _jaw, ref _jawV, gape, 700, 36, dt, -0.05f, 0.68f);
            _jawT.localRotation = Quaternion.Euler(_jaw * Mathf.Rad2Deg, 0, 0);

            float glow = _molt * 1.2f + Feast * 0.6f + (Dashing ? 0.4f : 0), flash = _flash > 0.01f ? _flash * 0.8f : Weak > 0.01f ? -Weak * 0.22f * (0.5f + 0.5f * Mathf.Sin(_t * 9)) : 0;
            var fx = new Vector4(flash, _dead * 0.3f, 0, glow);
            _body.Anim = new Vector4(_phase, F.Tail * (0.5f + 0.5f * walk) + Mathf.Min(0.1f, Mathf.Abs(_turn) * 0.0004f), _step, F.Legs * walk);
            _body.Anim2 = new Vector4(_jaw, F.Hinge.x, F.Hinge.y, F.Flap * (0.55f + 0.45f * walk)); _body.Fx = fx; _body.Push();

            Eyes(F, dt, fx);
            foreach (var o in _organs) if (!o.Hidden) Animate(o, dt, rel, walk, fx);
            if (_hat != null && _hat.T.gameObject.activeSelf && _hat.Fx.x != flash) { _hat.Fx = new Vector4(flash, 0, 0, 0); _hat.Push(); }
        }

        void Eyes(Form F, float dt, Vector4 fx)
        {
            // where to look: at the target if there is one, otherwise ahead and around a little
            Vector2 want = new Vector2(Mathf.Clamp(_turn * 0.05f, -16, 16) + Mathf.Sin(_t * 0.7f) * 7, Mathf.Sin(_t * 0.53f + 2) * 4);
            if (LookAt.HasValue)
            {
                var d = transform.InverseTransformPoint(LookAt.Value) - new Vector3(0, F.Eye.y, F.Eye.z);
                if (d.sqrMagnitude > 1e-4f) want = new Vector2(Mathf.Clamp(Mathf.Atan2(d.x, Mathf.Max(0.05f, d.z)) * Mathf.Rad2Deg, -32, 32), Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg * 0.6f, -10, 20));
            }
            _gaze = Vector2.Lerp(_gaze, want, 1 - Mathf.Exp(-dt * 11));
            _blink -= dt; if (_blink <= 0) { _blink = Random.Range(1.8f, 4.6f); _blinkT = 0; }
            _blinkT = Mathf.Min(1, _blinkT + dt * 6.5f); float shut = Mathf.Sin(_blinkT * Mathf.PI);
            // lids: wide and worried when afraid, brows drawn together when hunting, squeezed up with joy after a good bite
            float open = Mathf.Lerp(-42, -76, Fear) + (Appetite > 0.1f ? 7 : 0) + Mathf.Min(1, _joy) * 10;
            float sly = Mathf.Lerp(20, -14, Fear) + (Dashing ? 8 : 0);   // + = the inner corners lower than the outer ones
            float lid = Mathf.Lerp(open, 18, Mathf.Max(shut, _dead)), pop = 1 + Fear * 0.12f + Mathf.Min(1, _joy) * 0.05f;
            for (int s = -1; s <= 1; s += 2)
            {
                var eye = s > 0 ? _eyeR : _eyeL; var cap = s > 0 ? _lidR : _lidL;
                var face = Quaternion.LookRotation(new Vector3(F.Look.x * s, F.Look.y, F.Look.z));
                eye.T.localRotation = face * Quaternion.Euler(_gaze.y, _gaze.x, 0); cap.T.localRotation = face * Quaternion.Euler(0, 0, s * sly) * Quaternion.Euler(lid, 0, 0);
                eye.T.localScale = Vector3.one * F.EyeR * pop; cap.T.localScale = Vector3.one * F.EyeR * pop * 1.03f;
                eye.Fx = new Vector4(Mathf.Max(0, fx.x) * 0.5f, 0, 0, 0); eye.Push(); cap.Fx = fx; cap.Push();
            }
        }

        void Animate(Organ o, float dt, float rel, float walk, Vector4 fx)
        {
            float age = _t - o.Born, grow = 1;
            if (age < 0.75f) { float u = Mathf.Clamp01(age / 0.75f); grow = Mathf.SmoothStep(0, 1, u) * (1 + Mathf.Sin(u * Mathf.PI * 2.5f) * (1 - u) * 0.6f); }
            else if (o.Born > -8) { o.Born = -9; }
            float k = o.Size * grow; var t = o.T; var p = o.P; float sx = o.Flip && Mirrored(o.Kind) ? -k : k;
            var pos = o.Pos; var rot = o.Rot; float side = Mathf.Sign(o.Dir.x);
            if (p == null) { t.localScale = Vector3.one * k * (1 + Mathf.Sin(_t * 3) * 0.04f); return; }
            p.Fx = fx; p.Anim.x = _phase * 0.8f + o.Phase;
            switch (o.Kind)
            {
                case "tentacles": p.Anim.y = 0.2f + 0.1f * walk; rot *= Quaternion.Euler(Mathf.Sin(_t * 1.9f + o.Phase) * 7, Mathf.Sin(_t * 1.4f + o.Phase) * 10 - side * walk * 26 - Mathf.Clamp(_turn * 0.06f, -22, 22), 0); break;
                case "spines": pos += o.Rot * Vector3.forward * (_flash * 0.05f); break;
                case "lure":
                    p.Anim.y = 0.14f; rot *= Quaternion.Euler(Mathf.Sin(_t * 1.7f + o.Phase) * 6 - walk * 9, 0, Mathf.Sin(_t * 1.3f) * 6); p.Fx.w += 0.3f + 0.3f * Mathf.Sin(_t * 4);
                    Look.Glow(t.TransformPoint(new Vector3(0, -0.12f, 1.06f)), GlowColor, Diameter * 2.6f, 0.9f); break;
                case "eyes": p.Anim.y = 0.1f; rot *= Quaternion.Euler(Mathf.Sin(_t * 1.6f + o.Phase) * 7, _gaze.x * 0.5f, 0); break;
                case "acid": case "spores": { float b = 1 + Mathf.Sin(_t * 3.4f + o.Phase) * 0.05f; k *= b; sx *= b; break; }
                case "membrane": p.Anim2.w = 0.14f; rot *= Quaternion.Euler(Mathf.Sin(_phase * 0.7f + o.Phase * 0.1f) * 9, 0, 0); break;
                case "cilia": p.Anim2.w = 0.05f + 0.03f * walk; p.Anim.x = _t * 13; rot *= Quaternion.Euler(0, _t * 24, 0); break;
                case "volt": rot *= Quaternion.Euler(0, 0, _t * (40 + _charge * 320)); p.Fx.w += _charge * 1.4f; break;
                case "emp": p.Fx.w += 0.5f + 0.5f * Mathf.Sin(_t * 5); break;
                case "gravity": rot *= Quaternion.Euler(0, 0, _t * 50); pos += o.Rot * Vector3.forward * (Mathf.Sin(_t * 2) * 0.012f); break;
                case "siphons": p.Fx.w += Speed01 * 1.2f + (Dashing ? 2 : 0); k *= 1 + (Dashing ? 0.15f : Mathf.Sin(_t * 20) * 0.02f * Speed01); break;
                case "reactor": p.Fx.w += 0.4f + 0.4f * Mathf.Sin(_t * 3); Look.Glow(t.position, Palette.Warning, Diameter * 2f, 0.7f); break;
                case "crusher": rot *= Quaternion.Euler(0, side * (_jaw * 30 - 6), 0); break;
                case "stomp": { float s = Mathf.Sin(_step + (side > 0 ? 0 : Mathf.PI) + (o.From.z < 0 ? Mathf.PI : 0)); pos += new Vector3(0, Mathf.Max(0, Mathf.Cos(_step + (side > 0 ? 0 : Mathf.PI) + (o.From.z < 0 ? Mathf.PI : 0))) * 0.09f * walk, s * 0.11f * walk); break; }
                case "railspine": p.Fx.w += 0.4f; break;
            }
            t.localPosition = pos; t.localRotation = rot; t.localScale = new Vector3(sx, k, k); p.Push();
        }
    }
}
