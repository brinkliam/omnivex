using System.Collections.Generic;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>What a piece of floor is made of (see OMX_Ground.shader). Whatever is not grass, water or hard is loose soil.</summary>
    public struct Ink
    {
        public Color C; public float Grass, Water, HardK, Wet, Glow;
        public static Ink Hard(uint c, float wet = 0, float glow = 0) => new Ink { C = Palette.Hex(c), HardK = 1, Wet = wet, Glow = glow };
        public static Ink Lawn(uint c) => new Ink { C = Palette.Hex(c), Grass = 1 };
        public static Ink Soil(uint c) => new Ink { C = Palette.Hex(c) };
        /// <param name="shore">0 open water .. 1 right at the bank (foam)</param>
        public static Ink Lake(uint c, float shore = 0) => new Ink { C = Palette.Hex(c), Water = 1, Wet = shore };
        /// <summary>Painted light: hazard lines, neon kerbs.</summary>
        public static Ink Neon(uint c, float glow = 1) => new Ink { C = Palette.Hex(c), HardK = 1, Glow = glow };
        public Ink Shade(float k) { var i = this; i.C = new Color(Mathf.Clamp01(C.r * k), Mathf.Clamp01(C.g * k), Mathf.Clamp01(C.b * k), 1); return i; }
        public Ink Mix(Ink o, float t) => new Ink { C = Color.Lerp(C, o.C, t), Grass = Mathf.Lerp(Grass, o.Grass, t), Water = Mathf.Lerp(Water, o.Water, t), HardK = Mathf.Lerp(HardK, o.HardK, t), Wet = Mathf.Lerp(Wet, o.Wet, t), Glow = Mathf.Lerp(Glow, o.Glow, t) };
        public Color32 Paint { get { Color32 c = C; c.a = (byte)(Mathf.Clamp01(Glow) * 255); return c; } }
        public Vector4 Kind => new Vector4(Grass, Water, HardK, Wet);
    }

    /// <summary>
    /// Draws floors out of flat painted shapes: lawns, pavements, roads, markings, ponds. Each Flush makes one mesh, so a
    /// town is one mesh per block and only the blocks on screen cost anything.
    /// </summary>
    public sealed class GroundBuilder
    {
        readonly List<Vector3> _v = new List<Vector3>(2048), _n = new List<Vector3>(2048); readonly List<Color32> _c = new List<Color32>(2048); readonly List<Vector4> _a = new List<Vector4>(2048); readonly List<int> _t = new List<int>(6144);
        static readonly List<Vector2> _p = new List<Vector2>(), _q = new List<Vector2>();
        public int Count => _v.Count;

        public int Vert(Vector3 p, Vector3 n, in Ink k) { _v.Add(p); _n.Add(n); _c.Add(k.Paint); _a.Add(k.Kind); return _v.Count - 1; }
        public void Tri(int a, int b, int c) { _t.Add(a); _t.Add(b); _t.Add(c); }
        static Vector3 At(Vector2 p, float y) => new Vector3(p.x, y, p.y);

        /// <summary>A rectangle, optionally turned (degrees, clockwise from above).</summary>
        public void Rect(Vector2 c, float w, float d, float y, in Ink k, float turn = 0)
        {
            float a = turn * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a); var x = new Vector2(cs, -sn) * w * 0.5f; var z = new Vector2(sn, cs) * d * 0.5f;
            int f = Vert(At(c - x - z, y), Vector3.up, k); Vert(At(c - x + z, y), Vector3.up, k); Vert(At(c + x + z, y), Vector3.up, k); Vert(At(c + x - z, y), Vector3.up, k);
            Tri(f, f + 1, f + 2); Tri(f, f + 2, f + 3);
        }

        /// <summary>Outline of a rectangle with rounded corners, clockwise from above.</summary>
        static void Outline(List<Vector2> o, Vector2 c, float w, float d, float r, int seg)
        {
            o.Clear(); r = Mathf.Clamp(r, 0.001f, Mathf.Min(w, d) * 0.5f); float hx = w * 0.5f - r, hz = d * 0.5f - r;
            for (int q = 0; q < 4; q++)
            {
                var m = new Vector2(q == 0 || q == 1 ? hx : -hx, q == 0 || q == 3 ? hz : -hz);
                for (int i = 0; i <= seg; i++) { float a = (90 - q * 90 - i * 90f / seg) * Mathf.Deg2Rad; o.Add(c + m + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); }
            }
        }

        /// <summary>Convex shape, corners clockwise from above, optionally another colour in the middle.</summary>
        public void Fan(List<Vector2> o, float y, in Ink k, Ink? middle = null)
        {
            var m = Vector2.zero; foreach (var p in o) m += p; m /= o.Count; int f = Vert(At(m, y), Vector3.up, middle ?? k);
            for (int i = 0; i < o.Count; i++) Vert(At(o[i], y), Vector3.up, k);
            for (int i = 0; i < o.Count; i++) Tri(f, f + 1 + i, f + 1 + (i + 1) % o.Count);
        }

        void Strip(List<Vector2> a, float ya, in Ink ka, List<Vector2> b, float yb, in Ink kb, float lean)
        {
            int n = a.Count, f = _v.Count;
            for (int i = 0; i < n; i++)
            {
                var dir = a[i] - b[i]; var nr = lean > 0 && dir.sqrMagnitude > 1e-8f ? new Vector3(dir.x, 0, dir.y).normalized * lean + Vector3.up : Vector3.up; nr.Normalize();
                Vert(At(a[i], ya), nr, ka); Vert(At(b[i], yb), nr, kb);
            }
            for (int i = 0; i < n; i++) { int p = f + i * 2, q = f + (i + 1) % n * 2; Tri(p + 1, p, q); Tri(p + 1, q, q + 1); }
        }

        public void Round(Vector2 c, float w, float d, float r, float y, in Ink k, Ink? middle = null, int seg = 5) { Outline(_p, c, w, d, r, seg); Fan(_p, y, k, middle); }

        /// <summary>A raised slab with a soft edge (pavements, plinths).</summary>
        public void Slab(Vector2 c, float w, float d, float r, float y0, float y1, in Ink top, in Ink side, float bevel = 0.25f, int seg = 5)
        {
            Outline(_p, c, w, d, r, seg); Outline(_q, c, w - bevel * 2, d - bevel * 2, Mathf.Max(0.05f, r - bevel), seg);
            Strip(_p, y0, side, _q, y1, side, 1.2f); Fan(_q, y1, top);
        }

        /// <summary>A frame: the band between a rounded rectangle and a smaller one inside it.</summary>
        public void Frame(Vector2 c, float w, float d, float r, float band, float y, in Ink k, Ink? inner = null, int seg = 5)
        {
            Outline(_p, c, w, d, r, seg); Outline(_q, c, w - band * 2, d - band * 2, Mathf.Max(0.05f, r - band), seg); Strip(_p, y, k, _q, y, inner ?? k, 0);
        }

        public void Disc(Vector2 c, float r, float y, in Ink k, Ink? rim = null, int seg = 28)
        {
            _p.Clear(); for (int i = 0; i < seg; i++) { float a = -i * Mathf.PI * 2 / seg; _p.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); } Fan(_p, y, rim ?? k, k);
        }

        public void Hoop(Vector2 c, float r1, float r0, float y, in Ink k, Ink? inner = null, int seg = 32, float y0 = float.NaN)
        {
            _p.Clear(); _q.Clear(); for (int i = 0; i < seg; i++) { float a = -i * Mathf.PI * 2 / seg; var u = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); _p.Add(c + u * r1); _q.Add(c + u * r0); } Strip(_p, y, k, _q, float.IsNaN(y0) ? y : y0, inner ?? k, 0);
        }

        /// <summary>A free-form patch around a centre: radius per direction, two rings so the edge can fade into something else (a pond into its bank).</summary>
        public void Blob(Vector2 c, System.Func<float, float> radius, float y, in Ink middle, in Ink rim, float bank, in Ink outer, float yOuter, int seg = 32)
        {
            int f = Vert(At(c, y), Vector3.up, middle);
            for (int i = 0; i < seg; i++) { float a = -i * Mathf.PI * 2 / seg; var u = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); float r = radius(a); Vert(At(c + u * r * 0.72f, y), Vector3.up, middle); Vert(At(c + u * r, y), Vector3.up, rim); Vert(At(c + u * r, y), Vector3.up, outer); Vert(At(c + u * (r + bank), yOuter), Vector3.up, outer); }
            for (int i = 0; i < seg; i++) { int p = f + 1 + i * 4, q = f + 1 + (i + 1) % seg * 4; Tri(f, p, q); Tri(p, p + 1, q + 1); Tri(p, q + 1, q); Tri(p + 2, p + 3, q + 3); Tri(p + 2, q + 3, q + 2); }
        }

        /// <summary>A ribbon along a line: paths, rivers, stripes. Edge colour optional.</summary>
        public void Path(IList<Vector2> pts, float width, float y, in Ink k, bool closed = false, Ink? edge = null)
        {
            int n = pts.Count, f = _v.Count; if (n < 2) return; int row = edge.HasValue ? 4 : 2; float h = width * 0.5f, inn = h * 0.72f;
            for (int i = 0; i < n; i++)
            {
                var a = pts[closed ? (i + n - 1) % n : Mathf.Max(0, i - 1)]; var b = pts[closed ? (i + 1) % n : Mathf.Min(n - 1, i + 1)]; var d = (b - a).normalized; var s = new Vector2(-d.y, d.x);
                if (edge.HasValue) { Vert(At(pts[i] + s * h, y), Vector3.up, edge.Value); Vert(At(pts[i] + s * inn, y), Vector3.up, k); Vert(At(pts[i] - s * inn, y), Vector3.up, k); Vert(At(pts[i] - s * h, y), Vector3.up, edge.Value); }
                else { Vert(At(pts[i] + s * h, y), Vector3.up, k); Vert(At(pts[i] - s * h, y), Vector3.up, k); }
            }
            for (int i = 0; i < (closed ? n : n - 1); i++) { int p = f + i * row, q = f + (i + 1) % n * row; for (int j = 0; j < row - 1; j++) { Tri(p + j, q + j, q + j + 1); Tri(p + j, q + j + 1, p + j + 1); } }
        }

        /// <summary>A dashed line.</summary>
        public void Dashes(Vector2 a, Vector2 b, float width, float dash, float gap, float y, in Ink k)
        {
            var d = b - a; float len = d.magnitude; d /= Mathf.Max(0.001f, len); float turn = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; int n = Mathf.Max(1, Mathf.FloorToInt((len + gap) / (dash + gap))); float start = (len - (n * (dash + gap) - gap)) * 0.5f + dash * 0.5f;
            for (int i = 0; i < n; i++) Rect(a + d * (start + i * (dash + gap)), width, dash, y, k, turn);
        }

        public GameObject Flush(Transform parent, string name, Material mat)
        {
            if (_v.Count == 0) return null;
            var m = new Mesh { name = name, indexFormat = _v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(_v); m.SetNormals(_n); m.SetColors(_c); m.SetUVs(0, _a); m.SetTriangles(_t, 0); m.RecalculateBounds(); m.UploadMeshData(true);
            _v.Clear(); _n.Clear(); _c.Clear(); _a.Clear(); _t.Clear();
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<OwnedMesh>();
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go;
        }
    }
}
