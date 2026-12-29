using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// One small tiling texture made at startup that gives every surface its fine detail:
    /// r = web of light for caustics, g = soft clouds, b = fine grain, a = leafy clumps. No downloads, no imports.
    /// </summary>
    public static class DetailTex
    {
        const int N = 256;
        static Texture2D _tex;

        static float Hash(int x, int y, int s)
        {
            unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f; }
        }

        static float[] Value(int cells, int seed)
        {
            var o = new float[N * N];
            for (int y = 0; y < N; y++)
            {
                float fy = (float)y * cells / N; int y0 = (int)fy; float ty = fy - y0; ty = ty * ty * (3 - 2 * ty); int y1 = (y0 + 1) % cells;
                for (int x = 0; x < N; x++)
                {
                    float fx = (float)x * cells / N; int x0 = (int)fx; float tx = fx - x0; tx = tx * tx * (3 - 2 * tx); int x1 = (x0 + 1) % cells;
                    float a = Hash(x0, y0, seed), b = Hash(x1, y0, seed), c = Hash(x0, y1, seed), d = Hash(x1, y1, seed);
                    a += (b - a) * tx; c += (d - c) * tx; o[y * N + x] = a + (c - a) * ty;
                }
            }
            return o;
        }

        /// <summary>The random point of every cell, and its number.</summary>
        static Vector3[] Points(int g, int seed)
        {
            var o = new Vector3[g * g]; for (int y = 0; y < g; y++) for (int x = 0; x < g; x++) o[y * g + x] = new Vector3(0.12f + 0.76f * Hash(x, y, seed), 0.12f + 0.76f * Hash(x, y, seed + 1), Hash(x, y, seed + 2));
            return o;
        }

        /// <summary>Tiling cell noise. Returns nearest and second nearest distances and the nearest cell's random number.</summary>
        static void Cells(float u, float v, int g, Vector3[] at, out float f1, out float f2, out float id)
        {
            int cx = Mathf.FloorToInt(u), cy = Mathf.FloorToInt(v); f1 = 9; f2 = 9; id = 0;
            for (int j = -1; j <= 1; j++)
            {
                int y = cy + j, wy = ((y % g) + g) % g * g;
                for (int i = -1; i <= 1; i++)
                {
                    int x = cx + i, wx = ((x % g) + g) % g; var c = at[wy + wx];
                    float dx = x + c.x - u, dy = y + c.y - v, d = dx * dx + dy * dy;
                    if (d < f1) { f2 = f1; f1 = d; id = c.z; } else if (d < f2) f2 = d;
                }
            }
            f1 = Mathf.Sqrt(f1); f2 = Mathf.Sqrt(f2);
        }

        public static Texture2D Build()
        {
            if (_tex != null) return _tex;
            var n4 = Value(4, 1); var n8 = Value(8, 2); var n16 = Value(16, 3); var n32 = Value(32, 4); var n64 = Value(64, 5);
            var px = new Color32[N * N];
            const int web = 6, leaf = 22; float tau = Mathf.PI * 2; var webs = Points(web, 11); var leaves = Points(leaf, 31);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int k = y * N + x; float s = (float)x / N, t = (float)y / N;
                    float u = s * web + 0.28f * Mathf.Sin(tau * (t * 3 + 0.1f)) + 0.12f * Mathf.Sin(tau * (t * 7 + s * 2)), v = t * web + 0.28f * Mathf.Sin(tau * (s * 3 + 0.6f)) + 0.12f * Mathf.Sin(tau * (s * 6 - t * 3));
                    Cells(u, v, web, webs, out float f1, out float f2, out _);
                    float c = Mathf.Clamp01(1.05f - (f2 - f1) * 1.5f); c = c * c * c * 0.85f + Mathf.Clamp01(f1 - 0.35f) * 0.35f;
                    float cloud = n4[k] * 0.46f + n8[k] * 0.27f + n16[k] * 0.17f + n32[k] * 0.10f;
                    float grain = n64[k] * 0.45f + Hash(x, y, 21) * 0.55f;
                    Cells(s * leaf, t * leaf, leaf, leaves, out float g1, out _, out float id);
                    float clump = (0.42f + 0.58f * id) * Mathf.Clamp01(1.12f - g1 * 0.95f);
                    px[k] = new Color32((byte)(Mathf.Clamp01(c) * 255), (byte)(Mathf.Clamp01((cloud - 0.5f) * 1.5f + 0.5f) * 255), (byte)(grain * 255), (byte)(clump * 255));
                }
            _tex = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { name = "OMX Detail", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 2 };
            _tex.SetPixels32(px); _tex.Apply(true, true);
            Shader.SetGlobalTexture("_OMX_Detail", _tex);
            return _tex;
        }
    }
}
