using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OMX.Game
{
    /// <summary>
    /// Static decoration. Each prop's paint is baked into its vertices and neighbours are merged into one mesh per patch
    /// of ground, so a reef of two thousand plants draws in a couple of dozen batches and whatever is off screen costs nothing.
    /// Usage: Add(...) everything, then Flush(). Adding only notes down what stands where; the meshes are made in Flush(), or, when it is told
    /// where the player is, the ones around the player at once and the rest a little in every frame.
    /// </summary>
    public sealed class Scenery
    {
        /// <summary>One prop: which model, where, in which paint.</summary>
        readonly struct Put
        {
            public readonly ModelPack.Raw Raw; public readonly Vector3 P, S; public readonly Quaternion Q; public readonly Color A, B; public readonly Color? Shade; public readonly float Glow;
            public Put(ModelPack.Raw raw, Vector3 p, Quaternion q, Vector3 s, Color a, Color b, Color? shade, float glow) { Raw = raw; P = p; Q = q; S = s; A = a; B = b; Shade = shade; Glow = glow; }
        }
        /// <summary>One mesh to be: neighbours that share a material.</summary>
        sealed class Patch { public Material M; public bool Shadow; public int Level, NV, NI; public Vector2 At; public float Order; public readonly List<Put> Puts = new List<Put>(); }
        sealed class Lights { public readonly List<Vector3> P = new List<Vector3>(); public readonly List<Color> C = new List<Color>(); public readonly List<int> T = new List<int>(); }

        readonly Transform _root; readonly float _cell; readonly string _name;
        readonly Dictionary<(Material, bool, int, int, int), Patch> _open = new Dictionary<(Material, bool, int, int, int), Patch>();
        readonly Lights _glow = new Lights(); readonly Dictionary<(int, int), Lights> _shade = new Dictionary<(int, int), Lights>();
        /// <summary>Ground height at a spot. When set, everything that is added also gets a soft patch of shade under it, so nothing looks pasted on.</summary>
        public System.Func<float, float, float> Ground;
        /// <summary>What light is left in the shade under things.</summary>
        public Color ShadeTint = new Color(0.44f, 0.46f, 0.56f);
        public float ShadeAmount = 0.8f;
        /// <summary>Things smaller than this (world units) use the light version of their model.</summary>
        public float Fine;
        /// <summary>Beyond the edge of the world, never seen from near: the lightest model of everything.</summary>
        public bool Rough;

        /// <summary>
        /// The same decoration for a camera further away: from this camera distance on, things smaller than Drop are left out and things smaller than Fine use
        /// their lightest model (bigger ones the light one); only things larger than Shade still throw a shadow. A grown creature sees seven times as much ground as a hatchling, and every plant on it is only a few pixels tall.
        /// </summary>
        /// <summary>Of level 0 (0), 1, 2 ...: how many meshes are still to be made.</summary>
        internal readonly List<int> Missing = new List<int>();
        readonly List<Patch> _all = new List<Patch>();
        public readonly struct Level { public readonly float From, Drop, Fine, Shade; public Level(float from, float drop, float fine, float shade) { From = from; Drop = drop; Fine = fine; Shade = shade; } }
        public Level[] Far = System.Array.Empty<Level>();
        readonly List<GameObject> _roots = new List<GameObject>();
        static readonly Dictionary<string, float> Feet = new Dictionary<string, float>();
        static float[] _toLin; static byte[] _toSrgb;
        public int Verts { get; private set; }

        public Scenery(Transform root, string name, float cell = 26) { _root = root; _name = name; _cell = cell; }

        static void Tables()
        {
            if (_toLin != null) return;
            _toLin = new float[256]; for (int i = 0; i < 256; i++) _toLin[i] = Mathf.GammaToLinearSpace(i / 255f);
            _toSrgb = new byte[4097]; for (int i = 0; i <= 4096; i++) _toSrgb[i] = (byte)Mathf.RoundToInt(Mathf.LinearToGammaSpace(i / 4096f) * 255);
        }

        static byte Paint(byte c, float a, float ka, float b, float kb) =>
            _toSrgb[(int)(Mathf.Min(1f, _toLin[c] * (1 + (a - 1) * ka) * (1 + (b - 1) * kb)) * 4096)];

        public void Add(string model, Vector3 p, Quaternion q, float s, Material mat, bool shadow = true) => Add(model, p, q, new Vector3(s, s, s), Color.white, Color.white, mat, shadow);
        public void Add(string model, Vector3 p, Quaternion q, float s, Color a, Material mat, bool shadow = true) => Add(model, p, q, new Vector3(s, s, s), a, Color.white, mat, shadow);

        static byte Dim(byte c, float k) => _toSrgb[(int)(Mathf.Clamp01(_toLin[c] * k) * 4096)];

        /// <param name="shade">multiplies every colour (dark bases, tired leaves)</param>
        public void Add(string model, Vector3 p, Quaternion q, Vector3 s, Color a, Color b, Material mat, bool shadow = true, Color? shade = null, float glow = 1)
        {
            Tables();
            float size = Mathf.Max(s.x, s.y, s.z); var raw = ModelPack.GetRaw(Rough ? ModelPack.Farthest(model) : Fine > 0 && size < Fine ? ModelPack.Light(model) : model); if (raw.V.Length == 0) return;
            Note(raw, 0, _cell, p, q, s, a, b, mat, shadow, shade, glow);
            for (int l = 0; l < Far.Length; l++) if (size >= Far[l].Drop) Note(ModelPack.GetRaw(size < Far[l].Fine ? ModelPack.Farthest(model) : ModelPack.Light(model)), l + 1, _cell * (1.5f + l * 0.5f), p, q, s, a, b, mat, shadow && size > Far[l].Shade, shade, glow);
            if (Ground != null) { float foot = Foot(raw) * Mathf.Max(s.x, s.z); if (foot < 3.6f) Shade(p, foot * (shadow ? 1.5f : 1.2f), ShadeAmount * (shadow ? 1 : 0.6f), foot > 1.6f ? 12 : foot > 0.5f ? 9 : 6); }
        }

        void Note(ModelPack.Raw raw, int level, float cell, Vector3 p, Quaternion q, Vector3 s, Color a, Color b, Material mat, bool shadow, Color? shade, float glow)
        {
            int n = raw.V.Length, cx = Mathf.FloorToInt(p.x / cell), cz = Mathf.FloorToInt(p.z / cell); var key = (mat, shadow, cx, cz, level);
            if (!_open.TryGetValue(key, out var h) || h.NV + n > 65000) { _open[key] = h = new Patch { M = mat, Shadow = shadow, Level = level, At = new Vector2((cx + 0.5f) * cell, (cz + 0.5f) * cell) }; _all.Add(h); }
            h.Puts.Add(new Put(raw, p, q, s, a, b, shade, glow)); h.NV += n; h.NI += raw.I.Length;
        }

        // the mesh in the making; one at a time, so all of them share the space
        static Vtx[] _v = new Vtx[8192]; static ushort[] _i = new ushort[16384]; static int _nv, _ni; static Vector3 _lo, _hi;

        static void Lay(in Put u)
        {
            var raw = u.Raw; Vector3 p = u.P, s = u.S; var q = u.Q; Color a = u.A, b = u.B; var shade = u.Shade; float glow = u.Glow;
            int n = raw.V.Length, first = _nv, ni = raw.I.Length; var from = raw.V; var to = _v;
            // the three axes of the model in the world, for places and (stretched the other way round) for normals
            Vector3 x = q * Vector3.right, y = q * Vector3.up, z = q * Vector3.forward, px = x * s.x, py = y * s.y, pz = z * s.z; bool even = s.x == s.y && s.y == s.z;
            if (!even) { x /= s.x; y /= s.y; z /= s.z; }
            bool plain = a == Color.white && b == Color.white && !shade.HasValue;   // most plants wear the colours they were made in
            Color la = a.linear, lb = b.linear, ls = shade.HasValue ? shade.Value.linear : Color.white;
            for (int i = 0; i < n; i++)
            {
                var v = from[i]; var o = v.P;
                v.P.x = p.x + px.x * o.x + py.x * o.y + pz.x * o.z; v.P.y = p.y + px.y * o.x + py.y * o.y + pz.y * o.z; v.P.z = p.z + px.z * o.x + py.z * o.y + pz.z * o.z;
                float ax = (sbyte)(v.N & 255), ay = (sbyte)(v.N >> 8 & 255), az = (sbyte)(v.N >> 16 & 255), nx = x.x * ax + y.x * ay + z.x * az, ny = x.y * ax + y.y * ay + z.y * az, nz = x.z * ax + y.z * ay + z.z * az;
                if (!even) { float k = 127f / Mathf.Sqrt(Mathf.Max(1e-8f, nx * nx + ny * ny + nz * nz)); nx *= k; ny *= k; nz *= k; }
                v.N = Snap(nx) | Snap(ny) << 8 | Snap(nz) << 16;
                if (!plain) { float ka = v.A.r / 255f, kb = v.C.a / 255f; v.C.r = Dim(Paint(v.C.r, la.r, ka, lb.r, kb), ls.r); v.C.g = Dim(Paint(v.C.g, la.g, ka, lb.g, kb), ls.g); v.C.b = Dim(Paint(v.C.b, la.b, ka, lb.b, kb), ls.b); }
                v.C.a = 0; v.A.r = 0; if (glow != 1) v.A.g = (byte)Mathf.Clamp(v.A.g * glow, 0, 255);
                to[first + i] = v;
            }
            _nv += n; var idx = raw.I; var ito = _i; int f = _ni; for (int i = 0; i < ni; i++) ito[f + i] = (ushort)(idx[i] + first); _ni += ni;
            // the box around it, from the box around the model
            var c = p + px * raw.B.center.x + py * raw.B.center.y + pz * raw.B.center.z; var e = raw.B.extents;
            var r = new Vector3(Mathf.Abs(px.x) * e.x + Mathf.Abs(py.x) * e.y + Mathf.Abs(pz.x) * e.z, Mathf.Abs(px.y) * e.x + Mathf.Abs(py.y) * e.y + Mathf.Abs(pz.y) * e.z, Mathf.Abs(px.z) * e.x + Mathf.Abs(py.z) * e.y + Mathf.Abs(pz.z) * e.z);
            _lo = Vector3.Min(_lo, c - r); _hi = Vector3.Max(_hi, c + r);
        }

        /// <summary>-127..127 as one byte of a packed normal.</summary>
        static uint Snap(float v) => (uint)((int)(Mathf.Clamp(v, -127, 127) + 127.5f) - 127) & 255;

        // ---------------------------------------------------------------- painted light (adds) and painted shade (multiplies), one mesh each

        /// <summary>How wide a model stands on the ground.</summary>
        static float Foot(ModelPack.Raw raw)
        {
            if (Feet.TryGetValue(raw.Name, out var f)) return f;
            float lo = raw.B.min.y, cut = lo + raw.B.size.y * 0.3f; int n = 0; float sum = 0, max = 0;
            foreach (var v in raw.V) if (v.P.y <= cut) { float r = Mathf.Sqrt(v.P.x * v.P.x + v.P.z * v.P.z); sum += r; n++; if (r > max) max = r; }
            f = n == 0 ? 0.3f : Mathf.Lerp(sum / n * 1.4f, max, 0.4f);
            return Feet[raw.Name] = f;
        }

        /// <summary>A soft pool of light on the ground.</summary>
        public void Pool(Vector3 p, float r, Color c, float strength, int sides = 14)
        {
            var hot = c * Mathf.Sqrt(strength); hot.a = 1; var off = hot; off.a = 0;
            // it follows the ground ring by ring: a flat disc ends in a hard line wherever the ground comes up through it
            float lift = Ground == null ? -1 : p.y - Ground(p.x, p.z); bool lies = lift >= 0;
            Fan(_glow, p, r, sides, hot, off, lies ? Ground : null, lies ? Mathf.Clamp(Mathf.CeilToInt(r / 1.3f), 2, 8) : 2, Mathf.Max(0.09f, lift));
        }

        /// <summary>A soft patch of shade that follows the ground.</summary>
        public void Shade(Vector3 p, float r, float amount, int sides = 8)
        {
            if (r < 0.12f || amount <= 0) return;
            var dark = Color.Lerp(Color.white, ShadeTint, amount); dark.a = 1; var off = dark; off.a = 0;
            float lift = 0.04f + r * 0.05f; if (Ground != null) p.y = Ground(p.x, p.z);   // wide patches sit a little higher, or bumps in the ground would poke through
            var key = (Mathf.FloorToInt(p.x / 40), Mathf.FloorToInt(p.z / 40)); if (!_shade.TryGetValue(key, out var l)) _shade[key] = l = new Lights();
            Fan(l, p + Vector3.up * lift, r, sides, dark, off, Ground, r > 1.1f ? 2 : 1, lift);
        }

        static void Fan(Lights l, Vector3 p, float r, int sides, Color mid, Color rim, System.Func<float, float, float> ground, int rings, float lift)
        {
            int f = l.P.Count; l.P.Add(p); l.C.Add(mid);
            // a second ring lets wide patches follow bumps in the ground
            for (int ring = 1; ring <= rings; ring++)
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides, k = ring / (float)rings; var q = p + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r * k; if (ground != null) q.y = ground(q.x, q.z) + lift;
                    l.P.Add(q); l.C.Add(Color.Lerp(mid, rim, k));
                }
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides, a = f + 1 + i, b = f + 1 + j; l.T.Add(f); l.T.Add(b); l.T.Add(a);
                for (int ring = 1; ring < rings; ring++) { int a2 = a + sides, b2 = b + sides; l.T.Add(a); l.T.Add(b); l.T.Add(b2); l.T.Add(a); l.T.Add(b2); l.T.Add(a2); a = a2; b = b2; }
            }
        }

        /// <summary>A glowing crooked line on the ground: lava cracks, light trails. Bright down the middle, gone at the edges.</summary>
        public void Vein(IList<Vector3> pts, float width, Color c, float strength)
        {
            int f = _glow.P.Count, n = pts.Count; var hot = c * Mathf.Sqrt(strength); hot.a = 1;
            // it fades in at its root too: a blunt bright end looks cut off with scissors
            for (int i = 0; i < n; i++)
            {
                var d = pts[Mathf.Min(n - 1, i + 1)] - pts[Mathf.Max(0, i - 1)]; d.y = 0; var side = Vector3.Cross(Vector3.up, d.normalized); float u = i / (n - 1f), w = width * (1 - u * 0.75f); var col = hot * ((1 - u * 0.5f) * Mathf.SmoothStep(0, 1, u / 0.16f)); col.a = 1; var off = col; off.a = 0;
                _glow.P.Add(pts[i] - side * w); _glow.C.Add(off); _glow.P.Add(pts[i]); _glow.C.Add(col); _glow.P.Add(pts[i] + side * w); _glow.C.Add(off);
                if (i == 0) continue;
                int b = f + i * 3, a = b - 3; for (int k = 0; k < 2; k++) { _glow.T.Add(a + k); _glow.T.Add(b + k); _glow.T.Add(b + k + 1); _glow.T.Add(a + k); _glow.T.Add(b + k + 1); _glow.T.Add(a + k + 1); }
            }
        }

        // ---------------------------------------------------------------- output

        void Emit(Patch h)
        {
            if (_v.Length < h.NV) _v = new Vtx[Mathf.Max(h.NV, _v.Length * 2)]; if (_i.Length < h.NI) _i = new ushort[Mathf.Max(h.NI, _i.Length * 2)];
            _nv = _ni = 0; _lo = Vector3.one * 1e9f; _hi = Vector3.one * -1e9f; foreach (var u in h.Puts) Lay(u);
            var b = new Bounds(); b.SetMinMax(_lo - Vector3.one * 0.4f, _hi + Vector3.one * 0.4f); Verts += _nv; Missing[h.Level]--;
            var go = new GameObject(_name); go.transform.SetParent(Far.Length == 0 ? _root : Root(h.Level), false);
            go.AddComponent<MeshFilter>().sharedMesh = ModelPack.Upload(_name, _v, _nv, _i, _ni, b, true);
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = h.M; r.shadowCastingMode = h.Shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            go.AddComponent<OwnedMesh>();
        }

        Transform Root(int level)
        {
            while (_roots.Count <= level) { var go = new GameObject(_name + " level " + _roots.Count); go.transform.SetParent(_root, false); go.SetActive(_roots.Count == 0); _roots.Add(go); }
            return _roots[level].transform;
        }

        /// <param name="near">where the player is: what lies within reach of it is made now, the rest over the next few seconds</param>
        public void Flush(Vector2? near = null, float reach = 0)
        {
            _open.Clear(); Missing.Clear(); for (int i = 0; i <= Far.Length; i++) { Missing.Add(0); if (Far.Length > 0) Root(i); }
            foreach (var h in _all) { Missing[h.Level]++; h.Order = near.HasValue ? (h.At - near.Value).magnitude + h.Level * 1000 : -1; }
            if (near.HasValue) _all.Sort((x, y) => x.Order.CompareTo(y.Order));
            int done = 0; while (done < _all.Count && _all[done].Order < reach) Emit(_all[done++]);
            if (Far.Length > 0 || done < _all.Count)
            {
                var host = new GameObject(_name + " levels"); host.transform.SetParent(_root, false); var l = host.AddComponent<SceneryLevels>(); l.Of = this; l.Roots = _roots.ToArray(); l.From = new float[_roots.Count]; for (int i = 1; i < _roots.Count; i++) l.From[i] = Far[i - 1].From;
                if (done < _all.Count) { _all.RemoveRange(0, done); _all.Reverse(); } else _all.Clear();
            }
            else _all.Clear();
            foreach (var l in _shade.Values) Painted(l, " shade", Mats.Shade());
            _shade.Clear(); Painted(_glow, " light", Mats.Glow(Color.white, 3));
        }

        internal bool Unfinished => _all.Count > 0;

        /// <summary>Make a few more meshes, for about this long. The nearest come first.</summary>
        internal void Continue(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (_all.Count > 0 && Time.realtimeSinceStartup < until) { var h = _all[_all.Count - 1]; _all.RemoveAt(_all.Count - 1); Emit(h); }
            if (_all.Count == 0) Debug.Log("[OMX] " + _name + " complete: " + Verts + " vertices");
        }

        void Painted(Lights l, string what, Material mat)
        {
            if (l.P.Count == 0) return;
            var m = new Mesh { name = _name + what, indexFormat = IndexFormat.UInt32 }; m.SetVertices(l.P); m.SetColors(l.C); m.SetTriangles(l.T, 0); m.RecalculateBounds(); m.UploadMeshData(true);
            var go = new GameObject(_name + what); go.transform.SetParent(_root, false); go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<OwnedMesh>();
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            l.P.Clear(); l.C.Clear(); l.T.Clear();
        }
    }

    /// <summary>Shows the version of the decoration that fits the camera's distance, and makes what is still missing of it.</summary>
    public sealed class SceneryLevels : MonoBehaviour
    {
        public Scenery Of; public GameObject[] Roots; public float[] From; int _now;

        void LateUpdate()
        {
            if (Of.Unfinished) Of.Continue(0.004f);
            var rig = Look.I != null ? Look.I.Rig : null; if (rig == null || Roots.Length < 2) return;
            // a level that is not complete yet waits: better a few hundred plants too many than a bare sea floor
            float d = rig.Distance; int l = _now; while (l + 1 < Roots.Length && d > From[l + 1] && Of.Missing[l + 1] == 0) l++; while (l > 0 && d < From[l] * 0.9f) l--;
            if (l == _now) return; Roots[_now].SetActive(false); Roots[l].SetActive(true); _now = l;
        }
    }

    /// <summary>Frees a generated mesh together with its object: worlds are rebuilt many times in one session, and phones run out of memory.</summary>
    public sealed class OwnedMesh : MonoBehaviour
    {
        void OnDestroy() { var f = GetComponent<MeshFilter>(); if (f != null && f.sharedMesh != null) Destroy(f.sharedMesh); }
    }
}
