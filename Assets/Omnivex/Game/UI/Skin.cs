using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace OMX.Game
{
    /// <summary>
    /// The look of the interface: colours, lettering, picture icons and the little textures buttons and panels are cut from.
    /// Everything reads as glossy toy plastic with one dark ink outline, the same outline the icons have.
    /// </summary>
    public static class Skin
    {
        public static readonly Color Ink = Palette.Hex(0x17163A), White = Color.white, Soft = Palette.Hex(0xC6CBFF), Dim = Palette.Hex(0x8E95D8);
        public static readonly Color Green = Palette.Hex(0x3FD24A), Blue = Palette.Hex(0x2C9CFF), Purple = Palette.Hex(0x9A4DFF), Orange = Palette.Hex(0xFF8F1C), Yellow = Palette.Hex(0xFFC21F),
            Red = Palette.Hex(0xFF4560), Pink = Palette.Hex(0xFF5AB4), Teal = Palette.Hex(0x18CDB8), Grey = Palette.Hex(0x6E74A8);
        public static readonly Color PanelTop = Palette.Hex(0x4347AE), PanelLow = Palette.Hex(0x262868), Rim = Palette.Hex(0x8D96FF);

        public static Color A(Color c, float a) { c.a = a; return c; }

        // ------------------------------------------------------------------ lettering

        static FontDefinition? _title, _body;
        static FontDefinition Load(string file) { var f = Resources.Load<Font>("UI/Fonts/" + file); return f != null ? FontDefinition.FromFont(f) : default; }
        /// <summary>Comic capitals: titles, buttons, numbers.</summary>
        public static FontDefinition Title => _title ??= Load("Bangers");
        /// <summary>Plain bold: anything longer than three words.</summary>
        public static FontDefinition Body => _body ??= Load("Roboto-Bold");

        // ------------------------------------------------------------------ picture icons (tools/art/icons.py)

        static Dictionary<string, Rect> _cells; static Texture2D _sheet;
        static readonly Dictionary<string, Sprite> _icons = new Dictionary<string, Sprite>();

        public static bool HasIcon(string name) { LoadSheet(); return _cells.ContainsKey(name); }

        static void LoadSheet()
        {
            if (_cells != null && _sheet != null) return;
            _cells = new Dictionary<string, Rect>(); _icons.Clear();
            _sheet = Resources.Load<Texture2D>("UI/omx_icons"); var list = Resources.Load<TextAsset>("UI/omx_icons");
            if (_sheet == null || list == null) { Debug.LogWarning("[OMX] icon sheet missing (tools/art/icons.py)"); return; }
            const float Drawn = 2048; float k = _sheet.width / Drawn;   // the importer may have shrunk it
            foreach (var line in list.text.Split('\n'))
            {
                var p = line.Trim().Split(' '); if (p.Length < 4) continue;
                float x = float.Parse(p[1]), y = float.Parse(p[2]), s = float.Parse(p[3]);
                _cells[p[0]] = new Rect(x * k, (Drawn - y - s) * k, s * k, s * k);
            }
        }

        public static Sprite Icon(string name)
        {
            LoadSheet(); if (_icons.TryGetValue(name, out var sp) && sp != null) return sp;
            if (!_cells.TryGetValue(name, out var r)) { if (_sheet != null) Debug.LogWarning("[OMX] no icon called " + name); return null; }
            sp = Sprite.Create(_sheet, r, new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect); sp.name = name; return _icons[name] = sp;
        }

        // ------------------------------------------------------------------ painted textures

        static readonly Dictionary<(string, uint, uint), Texture2D> _tex = new Dictionary<(string, uint, uint), Texture2D>();
        static uint Key(Color32 c) => (uint)(c.r << 24 | c.g << 16 | c.b << 8 | c.a);

        /// <summary>For the start-up report: how many of these textures were painted, and how long it took.</summary>
        public static int Painted { get; private set; }
        public static float PaintSeconds { get; private set; }

        /// <summary>Paint a texture once per colour. The painter gets pixel centres with y running down, like the interface.</summary>
        /// <param name="half">only this many columns from the left are painted: the rest repeats the last one up to the middle, and the right side mirrors the left (0 = paint them all)</param>
        static Texture2D Paint(string kind, Color a, Color b, int w, int h, Func<float, float, Color> px, int half = 0)
        {
            var key = (kind, Key(a), Key(b)); if (_tex.TryGetValue(key, out var t) && t != null) return t;
            t = new Texture2D(w, h, TextureFormat.RGBA32, true, false) { name = "ui_" + kind, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var o = new Color32[w * h]; float began = Time.realtimeSinceStartup;
            for (int y = 0; y < h; y++)
            {
                int row = (h - 1 - y) * w, n = half > 0 ? half : w; for (int x = 0; x < n; x++) o[row + x] = px(x + 0.5f, y + 0.5f);
                if (half <= 0) continue;
                for (int x = n; x < w / 2; x++) o[row + x] = o[row + n - 1]; for (int x = 0; x < w / 2; x++) o[row + w - 1 - x] = o[row + x];
            }
            t.SetPixels32(o); t.Apply(true, true); Painted++; PaintSeconds += Time.realtimeSinceStartup - began; return _tex[key] = t;
        }

        /// <summary>Distance to a rounded box given by its edges.</summary>
        static float Box(float x, float y, float l, float t, float r, float b, float rad)
        {
            float qx = Mathf.Abs(x - (l + r) * 0.5f) - (r - l) * 0.5f + rad, qy = Mathf.Abs(y - (t + b) * 0.5f) - (b - t) * 0.5f + rad;
            float ox = Mathf.Max(qx, 0), oy = Mathf.Max(qy, 0); return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0) - rad;
        }
        static float Cover(float d) => Mathf.Clamp01(0.5f - d);
        /// <summary>Lay a colour over what is already there (the edge pixels keep the lower colour, so nothing goes grey).</summary>
        static Color Over(Color low, Color top, float a)
        {
            a *= top.a; float o = a + low.a * (1 - a); if (o < 1e-4f) { top.a = 0; return top; }
            float k = a / o; return new Color(Mathf.Lerp(low.r, top.r, k), Mathf.Lerp(low.g, top.g, k), Mathf.Lerp(low.b, top.b, k), o);
        }
        static Color Lite(Color c, float k) => Color.Lerp(c, White, k);
        static Color Deep(Color c, float k) { Color.RGBToHSV(c, out float h, out float s, out float v); return Color.HSVToRGB(h, Mathf.Clamp01(s * 1.08f), v * (1 - k)); }

        public const int Slice = 54;

        /// <summary>A chunky button: ink outline, dark lower lip, glossy face.</summary>
        public static Texture2D Button(Color c) => Paint("button", c, c, 128, 128, (x, y) =>
        {
            var o = Over(new Color(Ink.r, Ink.g, Ink.b, 0), Ink, Cover(Box(x, y, 1, 1, 127, 127, 40)));
            o = Over(o, Deep(c, 0.38f), Cover(Box(x, y, 8, 8, 120, 120, 33)));
            float f = Mathf.Clamp01((y - 8) / 94); o = Over(o, Color.Lerp(Lite(c, 0.26f), Deep(c, 0.04f), f * f * (3 - 2 * f)), Cover(Box(x, y, 8, 8, 120, 104, 32)));
            o = Over(o, White, Cover(Box(x, y, 15, 13, 113, 50, 20)) * Mathf.Lerp(0.42f, 0.10f, Mathf.Clamp01((y - 13) / 37)));
            return o;
        }, 45);

        /// <summary>The big rounded sheets that hold menus.</summary>
        public static Texture2D Panel(Color rim, Color body) => Paint("panel", rim, body, 128, 128, (x, y) =>
        {
            var o = Over(new Color(Ink.r, Ink.g, Ink.b, 0), Ink, Cover(Box(x, y, 1, 1, 127, 127, 42)));
            float f = Mathf.Clamp01(y / 128); o = Over(o, Color.Lerp(Lite(rim, 0.25f), Deep(rim, 0.25f), f), Cover(Box(x, y, 7, 7, 121, 121, 36)));
            o = Over(o, Color.Lerp(Lite(body, 0.10f), Deep(body, 0.34f), f), Cover(Box(x, y, 13, 13, 115, 115, 30)));
            return o;
        }, 45);

        /// <summary>A round glossy button.</summary>
        public static Texture2D Round(Color c) => Paint("round", c, c, 192, 192, (x, y) =>
        {
            float d = Mathf.Sqrt((x - 96) * (x - 96) + (y - 96) * (y - 96)); var o = Over(new Color(Ink.r, Ink.g, Ink.b, 0), Ink, Cover(d - 95));
            o = Over(o, Deep(c, 0.38f), Cover(d - 86)); float e = Mathf.Sqrt((x - 96) * (x - 96) + (y - 89) * (y - 89)), f = Mathf.Clamp01((y - 10) / 160);
            o = Over(o, Color.Lerp(Lite(c, 0.30f), Deep(c, 0.05f), f), Cover(Mathf.Max(e - 80, d - 86)));
            float gx = (x - 96) / 58, gy = (y - 46) / 30; o = Over(o, White, Cover((Mathf.Sqrt(gx * gx + gy * gy) - 1) * 30) * Mathf.Lerp(0.5f, 0.06f, Mathf.Clamp01((y - 16) / 60)));
            return o;
        }, 96);

        /// <summary>A painted ball that shows what a skin looks like: its colour, its pattern and its trim.</summary>
        public static Texture2D Face(OMX.Core.SkinDef s)
        {
            Color a = Palette.Hex(s.Main), b = Palette.Hex(s.Trim), m = Palette.Hex(s.Mark); float k = Mathf.Max(0.3f, s.MarkScale) * 0.62f;
            return Paint("face_" + s.Id, a, b, 128, 128, (x, y) =>
            {
                float u = (x - 64) / 55, v = (y - 64) / 55, d = Mathf.Sqrt(u * u + v * v); var o = Over(new Color(Ink.r, Ink.g, Ink.b, 0), Ink, Cover((d - 1.12f) * 55)); if (d > 1.05f) return o;
                float q = 1 / Mathf.Sqrt(Mathf.Max(0.2f, 1 - 0.7f * d * d)), px = u * q / k, py = v * q / k; var c = Color.Lerp(a, m, Pattern(s.Pattern, px, py) * 0.9f);
                if (s.Pattern == OMX.Core.SkinPattern.Holo) c = Color.Lerp(a, Color.HSVToRGB(Mathf.Repeat(px * 0.16f + py * 0.11f + 0.5f, 1), 0.45f, 1), 0.65f);
                c = Color.Lerp(c, b, Cover((0.50f + 0.16f * u * u - v) * 55)); c = Color.Lerp(c, Deep(c, 0.42f), Mathf.Clamp01((d * d * 0.6f + v * 0.5f) - 0.25f));
                c = Color.Lerp(c, White, Mathf.Clamp01(1 - (u * u + (v + 0.95f) * (v + 0.95f)) * 0.9f) * 0.35f); float gx = (u + 0.34f) / 0.26f, gy = (v + 0.48f) / 0.15f;
                c = Color.Lerp(c, White, Cover((Mathf.Sqrt(gx * gx + gy * gy) - 1) * 9) * 0.85f); return Over(o, c, Cover((d - 1) * 55));
            });
        }

        static float Hash(float x, float y) { float h = Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.55f; return h - Mathf.Floor(h); }

        /// <summary>The same families of marks the creature shader draws, flat.</summary>
        static float Pattern(OMX.Core.SkinPattern p, float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y), cx = Mathf.Floor(x * 1.5f), cy = Mathf.Floor(y * 1.5f), fx = x * 1.5f - cx - 0.5f, fy = y * 1.5f - cy - 0.5f;
            switch (p)
            {
                case OMX.Core.SkinPattern.Stripes: return Mathf.Clamp01((Mathf.Sin(y * 5.5f + Mathf.Sin(x * 2.6f) * 0.9f) - 0.25f) * 6);
                case OMX.Core.SkinPattern.Rings: return Mathf.Clamp01((Mathf.Sin(r * 8f) - 0.1f) * 5);
                case OMX.Core.SkinPattern.Metal: return Mathf.Clamp01(Mathf.Sin(y * 4.2f + 0.6f) * 1.6f);
                case OMX.Core.SkinPattern.Spots: { float jx = fx - (Hash(cx, cy) - 0.5f) * 0.4f, jy = fy - (Hash(cy, cx + 7) - 0.5f) * 0.4f; return Mathf.Clamp01((0.20f + 0.12f * Hash(cx + 3, cy) - Mathf.Sqrt(jx * jx + jy * jy)) * 14); }
                case OMX.Core.SkinPattern.Stars: { float a = Mathf.Atan2(fx, -fy), e = Mathf.Sqrt(fx * fx + fy * fy) * (1 - 0.34f * Mathf.Cos(a * 5)); return Mathf.Clamp01((0.24f - e) * 14); }
                case OMX.Core.SkinPattern.Galaxy: { float a = Mathf.Atan2(y, x), arm = Mathf.Clamp01(Mathf.Sin(a * 2 + r * 4.2f)) * Mathf.Clamp01(1.6f - r * 0.55f), st = Hash(Mathf.Floor(x * 9), Mathf.Floor(y * 9)) > 0.93f ? 1 : 0; return Mathf.Clamp01(arm + st * 0.8f); }
                case OMX.Core.SkinPattern.Scales: { float row = Mathf.Floor(y * 2.4f), sx = x * 2.0f + (((int)row & 1) == 0 ? 0 : 0.5f); sx -= Mathf.Floor(sx) + 0.5f; float sy = y * 2.4f - row; return Mathf.Clamp01((Mathf.Sqrt(sx * sx * 1.6f + sy * sy) - 0.72f) * 7); }
                case OMX.Core.SkinPattern.Circuit: { float gx = Mathf.Abs(fx), gy = Mathf.Abs(fy); bool h = Hash(cx, cy) > 0.45f; float line = Mathf.Clamp01((0.07f - (h ? gx : gy)) * 26), dot = Mathf.Clamp01((0.19f - Mathf.Sqrt(fx * fx + fy * fy)) * 16); return Mathf.Max(line, dot); }
                case OMX.Core.SkinPattern.Cracks:
                {
                    float f1 = 9, f2 = 9; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { float ox = i + (Hash(cx + i, cy + j) - 0.5f) * 0.8f - fx, oy = j + (Hash(cy + j + 5, cx + i) - 0.5f) * 0.8f - fy, e = Mathf.Sqrt(ox * ox + oy * oy); if (e < f1) { f2 = f1; f1 = e; } else if (e < f2) f2 = e; }
                    return Mathf.Clamp01((0.13f - (f2 - f1)) * 16);
                }
                default: return 0;
            }
        }

        /// <summary>The filling of a bar.</summary>
        public static Texture2D Juice(Color c) => Paint("juice", c, c, 64, 64, (x, y) =>
        {
            float f = y / 64; var o = Over(new Color(c.r, c.g, c.b, 0), Color.Lerp(Lite(c, 0.22f), Deep(c, 0.18f), f), Cover(Box(x, y, 0, 0, 64, 64, 30)));
            return Over(o, White, Cover(Box(x, y, 10, 8, 54, 26, 9)) * 0.42f);
        }, 32);

        /// <summary>Sun rays behind something wonderful. White; tint it.</summary>
        public static Texture2D Rays => Paint("rays", White, White, 256, 256, (x, y) =>
        {
            float dx = x - 128, dy = y - 128, d = Mathf.Sqrt(dx * dx + dy * dy) / 128, a = Mathf.Atan2(dy, dx) * 14 / (2 * Mathf.PI); a -= Mathf.Floor(a);
            float w = Mathf.Abs(a - 0.5f) * 2, e = Mathf.Clamp01((w - 0.5f) * d * 22 + 0.5f); return new Color(1, 1, 1, e * Mathf.Clamp01(1 - d) * Mathf.Clamp01(d * 4) * 0.9f);
        });

        /// <summary>A soft round glow. White; tint it.</summary>
        public static Texture2D Glow => Paint("glow", White, White, 64, 64, (x, y) => { float d = Mathf.Sqrt((x - 32) * (x - 32) + (y - 32) * (y - 32)) / 32, a = Mathf.Clamp01(1 - d); return new Color(1, 1, 1, a * a); });

        /// <summary>The thumbstick's dish.</summary>
        public static Texture2D Dish => Paint("dish", White, White, 192, 192, (x, y) =>
        {
            float dx = x - 96, dy = y - 96, d = Mathf.Sqrt(dx * dx + dy * dy); var o = Over(new Color(Ink.r, Ink.g, Ink.b, 0), Ink, Cover(d - 95) * 0.34f);
            o = Over(o, White, Cover(Mathf.Abs(d - 87) - 5) * 0.85f);
            for (int i = 0; i < 4; i++)   // four little arrows
            {
                float ax = i == 0 ? dx : i == 1 ? -dx : i == 2 ? dy : -dy, ay = i < 2 ? dy : dx; float t = Mathf.Max(ax - 76, (62 - ax) , Mathf.Abs(ay) - (76 - ax)); o = Over(o, White, Cover(t) * 0.8f);
            }
            return o;
        });

        /// <summary>A soft dark band behind banners, fading out at both ends.</summary>
        public static Texture2D Band => Paint("band", Ink, Ink, 128, 8, (x, y) => { float u = Mathf.Abs(x / 128 - 0.5f) * 2; return new Color(Ink.r, Ink.g, Ink.b, Mathf.SmoothStep(1, 0, Mathf.Clamp01((u - 0.35f) / 0.65f))); });

        /// <summary>Stretch a nine-slice texture over an element. <paramref name="scale"/> 0.5 = crisp corners about 20 units round.</summary>
        public static void Cut(VisualElement v, Texture2D t, float scale = 0.5f, int slice = Slice)
        {
            v.style.backgroundImage = new StyleBackground(t); v.style.backgroundColor = Color.clear;
            v.style.unitySliceLeft = slice; v.style.unitySliceRight = slice; v.style.unitySliceTop = slice; v.style.unitySliceBottom = slice; v.style.unitySliceScale = scale;
        }
    }
}
