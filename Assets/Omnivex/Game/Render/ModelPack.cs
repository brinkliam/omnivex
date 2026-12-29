using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace OMX.Game
{
    /// <summary>One vertex exactly as the GPU reads it (28 bytes). See OMX_Life.shader for what each channel means.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct Vtx { public Vector3 P; public uint N; public Color32 C; public Color32 A; public uint W; }

    /// <summary>
    /// Every sculpted model in the game, from one packed file (tools/art/build.py writes it, Resources/Models/omx_models).
    /// Models decode on first use and are shared, so a hundred cars cost one mesh.
    /// </summary>
    public static class ModelPack
    {
        public sealed class Raw
        {
            public string Name; public Vtx[] V; public ushort[] I; public Bounds B;
        }

        static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.SNorm8, 4),
        };

        static byte[] _data;
        static Dictionary<string, (int off, int size)> _dir;
        static readonly Dictionary<string, Raw> _raw = new Dictionary<string, Raw>();
        static readonly Dictionary<string, Mesh> _mesh = new Dictionary<string, Mesh>();

        public static IEnumerable<string> Names { get { Open(); return _dir.Keys; } }
        public static bool Has(string name) { Open(); return _dir.ContainsKey(name); }

        static readonly Dictionary<string, string> _light = new Dictionary<string, string>();
        /// <summary>The name of a model's light version for when it is small on the screen, or the model itself if it is light enough already.</summary>
        public static string Light(string name)
        {
            if (!_light.TryGetValue(name, out var l)) _light[name] = l = Has(name + "~") ? name + "~" : name;
            return l;
        }

        static readonly Dictionary<string, string> _far = new Dictionary<string, string>();
        /// <summary>The version for things a few dozen pixels tall ("name~~"), or the lightest one there is.</summary>
        public static string Farthest(string name)
        {
            if (!_far.TryGetValue(name, out var l)) _far[name] = l = Has(name + "~~") ? name + "~~" : Light(name);
            return l;
        }

        static void Open()
        {
            if (_dir != null) return;
            _dir = new Dictionary<string, (int, int)>();
            var t = Resources.Load<TextAsset>("Models/omx_models");
            if (t == null) { Debug.LogError("[OMX] Models/omx_models is missing: run tools/art/build.py"); return; }
            _data = t.bytes;
            if (_data.Length < 8 || _data[0] != 'O' || _data[1] != 'M' || _data[2] != 'X' || _data[3] != '3') { Debug.LogError("[OMX] omx_models has the wrong format"); return; }
            int o = 4, n = I32(ref o);
            for (int i = 0; i < n; i++)
            {
                int len = _data[o++];
                string name = System.Text.Encoding.ASCII.GetString(_data, o, len); o += len;
                int off = I32(ref o), size = I32(ref o);
                _dir[name] = (off, size);
            }
        }

        static int I32(ref int o) { int v = _data[o] | _data[o + 1] << 8 | _data[o + 2] << 16 | _data[o + 3] << 24; o += 4; return v; }
        static float F32(ref int o) { float v = System.BitConverter.ToSingle(_data, o); o += 4; return v; }

        static void Plane16(ref int o, int n, ushort[] dst)
        {
            int p = 0; var d = _data;
            for (int i = 0; i < n; i++) { int z = d[o + i] | d[o + n + i] << 8; p = (p + ((z >> 1) ^ -(z & 1))) & 65535; dst[i] = (ushort)p; }
            o += n * 2;
        }

        static void Plane8(ref int o, int n, byte[] dst)
        {
            int p = 0; var d = _data;
            for (int i = 0; i < n; i++) { p = (p + d[o + i]) & 255; dst[i] = (byte)p; }
            o += n;
        }

        public static uint Snorm(float x, float y, float z, float w = 0) =>
            (uint)(byte)(sbyte)Mathf.RoundToInt(Mathf.Clamp(x, -1, 1) * 127) | (uint)(byte)(sbyte)Mathf.RoundToInt(Mathf.Clamp(y, -1, 1) * 127) << 8 |
            (uint)(byte)(sbyte)Mathf.RoundToInt(Mathf.Clamp(z, -1, 1) * 127) << 16 | (uint)(byte)(sbyte)Mathf.RoundToInt(Mathf.Clamp(w, -1, 1) * 127) << 24;
        public static Vector3 Unsnorm(uint n) => new Vector3((sbyte)(n & 255) / 127f, (sbyte)(n >> 8 & 255) / 127f, (sbyte)(n >> 16 & 255) / 127f);

        public static Raw GetRaw(string name)
        {
            if (_raw.TryGetValue(name, out var r)) return r;
            Open();
            if (!_dir.TryGetValue(name, out var e))
            {
                Debug.LogError("[OMX] No model called '" + name + "'");
                return _raw[name] = new Raw { Name = name, V = new Vtx[0], I = new ushort[0] };
            }
            int o = e.off, n = I32(ref o), ni = I32(ref o);
            var lo = new Vector3(F32(ref o), F32(ref o), F32(ref o)); var hi = new Vector3(F32(ref o), F32(ref o), F32(ref o));
            int flags = _data[o]; o += 4;
            var v = new Vtx[n]; var s = new ushort[n]; var b = new byte[n]; var b2 = new byte[n]; var span = (hi - lo) / 65535f;
            Plane16(ref o, n, s); for (int i = 0; i < n; i++) v[i].P.x = lo.x + s[i] * span.x;
            Plane16(ref o, n, s); for (int i = 0; i < n; i++) v[i].P.y = lo.y + s[i] * span.y;
            Plane16(ref o, n, s); for (int i = 0; i < n; i++) v[i].P.z = lo.z + s[i] * span.z;
            Plane8(ref o, n, b); Plane8(ref o, n, b2);
            for (int i = 0; i < n; i++)
            {
                float x = (sbyte)b[i] / 127f, y = (sbyte)b2[i] / 127f, ax = Mathf.Abs(x), ay = Mathf.Abs(y), z = 1 - ax - ay;
                if (z < 0) { float ox = x; x = (1 - ay) * (ox >= 0 ? 1 : -1); y = (1 - ax) * (y >= 0 ? 1 : -1); }
                float k = 1f / Mathf.Sqrt(Mathf.Max(1e-8f, x * x + y * y + z * z));
                v[i].N = Snorm(x * k, y * k, z * k);
            }
            Plane8(ref o, n, b); for (int i = 0; i < n; i++) v[i].C.r = b[i];
            Plane8(ref o, n, b); for (int i = 0; i < n; i++) v[i].C.g = b[i];
            Plane8(ref o, n, b); for (int i = 0; i < n; i++) v[i].C.b = b[i];
            Plane8(ref o, n, b); for (int i = 0; i < n; i++) v[i].C.a = b[i];
            if ((flags & 1) != 0)
            {
                Plane8(ref o, n, b); for (int i = 0; i < n; i++) v[i].A.r = b[i];
                Plane8(ref o, n, b); for (int i = 0; i < n; i++) v[i].A.g = b[i];
                Plane8(ref o, n, b); for (int i = 0; i < n; i++) v[i].A.b = b[i];
                Plane8(ref o, n, b); for (int i = 0; i < n; i++) v[i].A.a = b[i];
            }
            else { var a = new Color32(_data[o], _data[o + 1], _data[o + 2], _data[o + 3]); o += 4; for (int i = 0; i < n; i++) v[i].A = a; }
            if ((flags & 2) != 0)
                for (int k = 0; k < 4; k++) { Plane8(ref o, n, b); for (int i = 0; i < n; i++) v[i].W |= (uint)b[i] << (8 * k); }
            var idx = new ushort[ni]; Plane16(ref o, ni, idx);
            return _raw[name] = new Raw { Name = name, V = v, I = idx, B = new Bounds((lo + hi) * 0.5f, hi - lo) };
        }

        public static Mesh Get(string name)
        {
            if (_mesh.TryGetValue(name, out var m) && m != null) return m;
            var r = GetRaw(name);
            m = Upload(name, r.V, r.V.Length, r.I, r.I.Length, r.B, true);
            // room for animation and wind so culling never clips a swinging tail
            var bb = r.B; bb.Expand(0.25f); m.bounds = bb;
            _mesh[name] = m;
            return m;
        }

        public static Mesh Upload(string name, Vtx[] v, int nv, ushort[] idx, int ni, Bounds b, bool freeze)
        {
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;
            var m = new Mesh { name = name };
            m.SetVertexBufferParams(nv, Layout); m.SetVertexBufferData(v, 0, 0, nv, 0, quiet);
            m.SetIndexBufferParams(ni, IndexFormat.UInt16); m.SetIndexBufferData(idx, 0, 0, ni, quiet);
            m.subMeshCount = 1; m.SetSubMesh(0, new SubMeshDescriptor(0, ni) { bounds = b, vertexCount = nv }, quiet);
            m.bounds = b;
            if (freeze) m.UploadMeshData(true);
            return m;
        }

        /// <summary>The surface point furthest along a direction from a start point, and its normal: where horns, eyes and hats attach.</summary>
        public static void Surface(string model, Vector3 from, Vector3 dir, out Vector3 pos, out Vector3 normal)
        {
            var r = GetRaw(model); dir.Normalize(); float best = float.MinValue; int bi = -1;
            for (int i = 0; i < r.V.Length; i++)
            {
                var d = r.V[i].P - from; float along = Vector3.Dot(d, dir); if (along <= 0) continue;
                float off = (d - dir * along).magnitude; float score = along - off * 2.4f;
                if (score > best) { best = score; bi = i; }
            }
            if (bi < 0) { pos = from + dir * 0.5f; normal = dir; return; }
            pos = r.V[bi].P; normal = Unsnorm(r.V[bi].N).normalized;
        }
    }
}
