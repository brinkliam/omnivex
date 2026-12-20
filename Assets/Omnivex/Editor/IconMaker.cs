using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

namespace OMX.EditorTools
{
    /// <summary>
    /// Draws the Omnivex app icon in code (a glowing maw-creature on a deep void) and wires it into Player Settings:
    /// default icon, Android adaptive layers (foreground + background), legacy/round, and the 512px Play Store icon.
    /// </summary>
    public static class IconMaker
    {
        const string Dir = "Assets/Omnivex/Branding";
        static readonly Color BgTop = new Color(0.10f, 0.02f, 0.16f), BgBottom = new Color(0.01f, 0.00f, 0.03f);
        static readonly Color Body = new Color(0.62f, 1.00f, 0.38f), BodyDark = new Color(0.16f, 0.48f, 0.12f);
        static readonly Color Maw = new Color(0.08f, 0.00f, 0.06f), Tooth = new Color(1.00f, 0.97f, 0.88f), Eye = new Color(1.00f, 0.25f, 0.55f);

        [MenuItem("Omnivex/Generate Icons")]
        public static void Generate()
        {
            Directory.CreateDirectory(Dir);
            Directory.CreateDirectory("docs/store");
            var full = Save(Draw(1024, true, true, 1f), Dir + "/icon_full.png");
            var bg = Save(Draw(432, true, false, 1f), Dir + "/icon_adaptive_bg.png");
            // adaptive foreground: the launcher crops to the middle ~66%, so the creature is drawn smaller
            var fg = Save(Draw(432, false, true, 0.66f), Dir + "/icon_adaptive_fg.png");
            File.WriteAllBytes("docs/store/play_icon_512.png", Draw(512, true, true, 1f).EncodeToPNG());
            AssetDatabase.Refresh();
            foreach (var p in new[] { full, bg, fg })
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(p);
                imp.textureType = TextureImporterType.Default; imp.mipmapEnabled = false; imp.alphaIsTransparency = true;
                imp.npotScale = TextureImporterNPOTScale.None; imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
            var tFull = AssetDatabase.LoadAssetAtPath<Texture2D>(full);
            var tBg = AssetDatabase.LoadAssetAtPath<Texture2D>(bg);
            var tFg = AssetDatabase.LoadAssetAtPath<Texture2D>(fg);
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { tFull }, IconKind.Any);

            var android = UnityEditor.Build.NamedBuildTarget.Android;
            foreach (var kind in new[] { AndroidPlatformIconKind.Adaptive })
            {
                var icons = PlayerSettings.GetPlatformIcons(android, kind);
                foreach (var icon in icons)
                {
                    if (kind == AndroidPlatformIconKind.Adaptive) icon.SetTextures(tBg, tFg);
                    else icon.SetTexture(tFull);
                }
                PlayerSettings.SetPlatformIcons(android, kind, icons);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[OMX] Icons generated (default, adaptive, docs/store/play_icon_512.png).");
        }

        /// <summary>CLI entry point: generate and quit.</summary>
        public static void GenerateBatch() { Generate(); if (Application.isBatchMode) EditorApplication.Exit(0); }

        static string Save(Texture2D t, string path) { File.WriteAllBytes(path, t.EncodeToPNG()); return path; }

        /// <summary>Signed-distance drawing at 4x supersampling per pixel for clean edges.</summary>
        static Texture2D Draw(int n, bool background, bool creature, float scale)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    Color acc = Color.clear;
                    for (int s = 0; s < 4; s++)
                    {
                        float u = (x + 0.25f + 0.5f * (s & 1)) / n * 2f - 1f;
                        float v = (y + 0.25f + 0.5f * (s >> 1)) / n * 2f - 1f;   // v up
                        acc += Sample(u, v, background, creature, scale);
                    }
                    px[y * n + x] = acc / 4f;
                }
            tex.SetPixels(px); tex.Apply();
            return tex;
        }

        static Color Over(Color dst, Color src, float a) { a = Mathf.Clamp01(a); return new Color(Mathf.Lerp(dst.r, src.r, a), Mathf.Lerp(dst.g, src.g, a), Mathf.Lerp(dst.b, src.b, a), dst.a + (1 - dst.a) * a); }

        static Color Sample(float u, float v, bool background, bool creature, float scale)
        {
            Color c = Color.clear;
            float r = Mathf.Sqrt(u * u + v * v);
            if (background)
            {
                c = Color.Lerp(BgBottom, BgTop, v * 0.5f + 0.5f); c.a = 1;
                // faint stars
                float h = Mathf.Abs(Mathf.Sin(Mathf.Floor(u * 40) * 12.9898f + Mathf.Floor(v * 40) * 78.233f) * 43758.5453f) % 1f;
                if (h > 0.996f) c = Over(c, Color.white, 0.35f);
                // halo behind the creature
                c = Over(c, new Color(0.45f, 1f, 0.3f), 0.35f * Mathf.Exp(-r * r * 3.2f));
            }
            if (!creature) return c;
            u /= scale; v /= scale; r /= scale;
            // body: a wobbly blob
            float ang = Mathf.Atan2(v, u);
            float rad = 0.62f + 0.035f * Mathf.Sin(ang * 7f) + 0.02f * Mathf.Sin(ang * 3f + 1f);
            float d = r - rad;
            if (d < 0.03f)
            {
                float shade = Mathf.Clamp01(0.55f + 0.6f * (v * 0.5f + u * 0.2f));
                Color body = Color.Lerp(BodyDark, Body, shade);
                c = Over(c, body, Mathf.Clamp01((0.03f - d) / 0.03f));
                // rim light
                c = Over(c, new Color(0.9f, 1f, 0.7f), Mathf.Clamp01(1f - Mathf.Abs(d + 0.03f) / 0.03f) * 0.5f);
            }
            // maw: a wide crescent in the lower half
            float mu = u, mv = v + 0.12f;
            float maw = (mu * mu) / (0.42f * 0.42f) + (mv * mv) / (0.30f * 0.30f);
            bool inMaw = maw < 1f && mv < 0.08f;
            if (inMaw)
            {
                c = Over(c, Maw, 1f);
                // teeth: triangles along the upper and lower edges
                float tw = 0.105f;
                float k = Mathf.Repeat(mu + 0.42f, tw) / tw;        // 0..1 across each tooth
                float tri = 1f - Mathf.Abs(k * 2f - 1f);           // 0 at edges, 1 in the middle
                float top = 0.08f - mv;                             // distance below the upper lip
                if (top < tri * 0.11f) c = Over(c, Tooth, 1f);
                float edge = 1f - maw;                              // near the lower rim
                if (mv < -0.05f && edge < tri * 0.28f) c = Over(c, Tooth, 1f);
                // inner glow
                c = Over(c, new Color(1f, 0.2f, 0.45f), 0.25f * Mathf.Exp(-(mu * mu + (mv + 0.1f) * (mv + 0.1f)) * 18f));
            }
            // eyes
            foreach (float ex in new[] { -0.22f, 0.22f })
            {
                float de = Mathf.Sqrt((u - ex) * (u - ex) + (v - 0.30f) * (v - 0.30f));
                if (de < 0.105f) c = Over(c, Eye, Mathf.Clamp01((0.105f - de) / 0.012f));
                c = Over(c, Eye, 0.35f * Mathf.Exp(-de * de * 120f));
                float dp = Mathf.Sqrt((u - ex * 0.9f) * (u - ex * 0.9f) + (v - 0.28f) * (v - 0.28f));
                if (dp < 0.04f) c = Over(c, Color.black, 1f);
                float dh = Mathf.Sqrt((u - ex + 0.035f) * (u - ex + 0.035f) + (v - 0.335f) * (v - 0.335f));
                if (dh < 0.022f) c = Over(c, Color.white, 1f);
            }
            return c;
        }
    }
}
