using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace OMX.Game
{
    /// <summary>
    /// Sticker lettering: comic capitals with a thick ink edge, readable on any background. Two labels, the outlined one behind,
    /// so the edge never eats into the letters.
    /// </summary>
    public sealed class Big : VisualElement
    {
        readonly Label _back, _face; float _size, _edge;

        public Big(string s, float size, Color c, TextAnchor align = TextAnchor.MiddleCenter, float edge = 0.17f, bool wrap = false)
        {
            pickingMode = PickingMode.Ignore; _edge = edge;
            _back = Make(align, wrap); _face = Make(align, wrap); Add(_back); Add(_face);
            _back.style.position = Position.Absolute; _back.style.left = 0; _back.style.right = 0; _back.style.top = 0; _back.style.bottom = 0;
            _back.style.color = Skin.Ink; _back.style.unityTextOutlineColor = Skin.Ink;
            Size = size; Tint = c; Say = s;
        }

        static Label Make(TextAnchor align, bool wrap)
        {
            var l = new Label { pickingMode = PickingMode.Ignore }; var s = l.style; s.unityFontDefinition = Skin.Title; s.unityTextAlign = align; s.whiteSpace = wrap ? WhiteSpace.Normal : WhiteSpace.NoWrap;
            s.marginLeft = 0; s.marginRight = 0; s.marginTop = 0; s.marginBottom = 0; s.paddingTop = 0; s.paddingBottom = 0; s.paddingLeft = 0; s.paddingRight = 0; s.letterSpacing = 1; return l;
        }

        public string Say { get => _face.text; set { if (_face.text == value) return; _face.text = value; _back.text = value; } }
        public Color Tint { set => _face.style.color = value; }
        public float Size
        {
            get => _size;
            set
            {
                if (Mathf.Approximately(_size, value)) return; _size = value; _face.style.fontSize = value; _back.style.fontSize = value; _back.style.unityTextOutlineWidth = value * _edge;
                _back.style.top = value * 0.045f; _back.style.bottom = -value * 0.045f; float pad = value * _edge * 0.5f; style.paddingLeft = pad; style.paddingRight = pad;
            }
        }
    }

    /// <summary>A few lines of animation that run on real time, so menus move while the game is paused.</summary>
    public static class Tw
    {
        sealed class T { public float t, dur; public Action<float> f; public Action done; public object owner; }
        static readonly List<T> _all = new List<T>(); static readonly List<T> _new = new List<T>();

        /// <summary>Call <paramref name="f"/> with 0..1 for <paramref name="dur"/> seconds after <paramref name="delay"/>.</summary>
        public static void Run(object owner, float delay, float dur, Action<float> f, Action done = null) => _new.Add(new T { t = -delay, dur = Mathf.Max(0.001f, dur), f = f, done = done, owner = owner });
        public static void After(object owner, float delay, Action a) => Run(owner, delay, 0.001f, null, a);
        public static void Stop(object owner) { _all.RemoveAll(x => x.owner == owner); _new.RemoveAll(x => x.owner == owner); }
        public static void Clear() { _all.Clear(); _new.Clear(); }

        public static void Tick(float dt)
        {
            if (_new.Count > 0) { _all.AddRange(_new); _new.Clear(); }
            for (int i = 0; i < _all.Count; i++)
            {
                var x = _all[i]; float was = x.t; x.t += dt; if (x.t < 0) continue;
                float u = Mathf.Clamp01(x.t / x.dur); x.f?.Invoke(u);
                if (u >= 1) { x.dur = -1; var d = x.done; x.done = null; d?.Invoke(); }
            }
            _all.RemoveAll(x => x.dur < 0);
        }

        public static float Out(float u) => 1 - (1 - u) * (1 - u) * (1 - u);
        /// <summary>Shoots a little past the end and settles.</summary>
        public static float Back(float u) { const float c = 1.9f; float v = u - 1; return 1 + (c + 1) * v * v * v + c * v * v; }
        public static float Bounce(float u) { const float n = 7.5625f, d = 2.75f; if (u < 1 / d) return n * u * u; if (u < 2 / d) { u -= 1.5f / d; return n * u * u + 0.75f; } if (u < 2.5f / d) { u -= 2.25f / d; return n * u * u + 0.9375f; } u -= 2.625f / d; return n * u * u + 0.984375f; }
    }

    /// <summary>Tiny builder helpers so screens read like layout, not boilerplate. Every colour comes from Skin or Palette.</summary>
    public static class UIKit
    {
        public static AudioDirector Audio;

        public static VisualElement Box(bool row = false, string name = null)
        {
            var v = new VisualElement { name = name };
            v.style.flexDirection = row ? FlexDirection.Row : FlexDirection.Column;
            return v;
        }

        /// <summary>A row whose children sit centred on one line.</summary>
        public static VisualElement Row(Justify j = Justify.FlexStart, bool wrap = false) { var v = Box(true); v.style.alignItems = Align.Center; v.style.justifyContent = j; if (wrap) v.style.flexWrap = Wrap.Wrap; v.pickingMode = PickingMode.Ignore; return v; }

        public static VisualElement Panel(float pad = 22) => Panel(pad, Skin.Rim, Palette.Hex(0x363A92));
        public static VisualElement Panel(float pad, Color rim, Color body) { var v = Box(); Skin.Cut(v, Skin.Panel(rim, body)); Pad(v, pad); return v; }

        /// <summary>Plain bold text for sentences.</summary>
        public static Label Text(string s, float size, Color c, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var l = new Label(s) { pickingMode = PickingMode.Ignore }; var t = l.style;
            t.unityFontDefinition = Skin.Body; t.fontSize = size; t.color = c; t.unityTextAlign = align; t.whiteSpace = WhiteSpace.Normal;
            t.marginBottom = 0; t.marginTop = 0; t.marginLeft = 0; t.marginRight = 0; t.paddingLeft = 0; t.paddingRight = 0; t.paddingTop = 0; t.paddingBottom = 0;
            return l;
        }

        /// <summary>Text that floats over the world gets a small dark shadow.</summary>
        public static Label Shade(Label l, float d = 2) { l.style.textShadow = new TextShadow { offset = new Vector2(0, d), blurRadius = 1.5f, color = Skin.A(Skin.Ink, 0.9f) }; return l; }

        /// <summary>Keep a label on one line (ellipsis when it runs out of room).</summary>
        public static Label OneLine(Label l) { l.style.whiteSpace = WhiteSpace.NoWrap; l.style.overflow = Overflow.Hidden; l.style.textOverflow = TextOverflow.Ellipsis; return l; }

        public static VisualElement Icon(string name, float size) { var v = new VisualElement { pickingMode = PickingMode.Ignore }; v.style.width = size; v.style.height = size; v.style.flexShrink = 0; SetIcon(v, name); return v; }
        public static void SetIcon(VisualElement v, string name) { var s = Skin.Icon(name); if (s != null) v.style.backgroundImage = new StyleBackground(s); else v.style.backgroundImage = StyleKeyword.None; }

        // ------------------------------------------------------------------ buttons

        /// <summary>A button without a look of its own: it only squashes when pressed.</summary>
        public static Button Bare(Action onClick, string sound = "tap")
        {
            var b = new Button(() => { if (sound != null) Audio?.Play(sound, 0.8f); Haptics.Tap(); onClick?.Invoke(); }) { text = "" }; var s = b.style;
            s.backgroundColor = Color.clear; Border(b, Color.clear, 0); Radius(b, 0); Pad(b, 0); s.marginTop = 4; s.marginBottom = 4; s.marginLeft = 5; s.marginRight = 5;
            s.flexDirection = FlexDirection.Row; s.alignItems = Align.Center; s.justifyContent = Justify.Center; s.flexShrink = 0;
            s.transitionProperty = new List<StylePropertyName> { new StylePropertyName("scale"), new StylePropertyName("translate") }; s.transitionDuration = new List<TimeValue> { new TimeValue(0.09f), new TimeValue(0.09f) };
            void Down() { b.style.scale = new Scale(new Vector3(0.94f, 0.92f, 1)); b.style.translate = new Translate(0, 3); }
            void Up() { b.style.scale = new Scale(Vector3.one); b.style.translate = new Translate(0, 0); }
            b.RegisterCallback<PointerDownEvent>(_ => Down(), TrickleDown.TrickleDown); b.RegisterCallback<PointerUpEvent>(_ => Up(), TrickleDown.TrickleDown); b.RegisterCallback<PointerLeaveEvent>(_ => Up()); b.RegisterCallback<PointerCancelEvent>(_ => Up());
            return b;
        }

        /// <summary>A chunky coloured button with an optional picture in front of the words.</summary>
        public static Button Btn(string text, Action onClick, Color color, float size = 24, string icon = null, float minWidth = 0, string sound = "tap")
        {
            var b = Bare(onClick, sound); float h = Mathf.Round(size * 2.05f + 6); b.style.height = h; b.style.paddingLeft = h * 0.36f; b.style.paddingRight = h * 0.36f; b.style.paddingBottom = h * 0.09f;
            if (minWidth > 0) b.style.minWidth = minWidth; Skin.Cut(b, Skin.Button(color), Mathf.Min(0.5f, h / 122f));
            if (icon != null) { var i = Icon(icon, h * 0.66f); i.name = "icon"; if (!string.IsNullOrEmpty(text)) i.style.marginRight = h * 0.12f; b.Add(i); }
            if (!string.IsNullOrEmpty(text)) b.Add(new Big(text, size, Color.white) { name = "say" });
            return b;
        }

        /// <summary>A square button that is only a picture.</summary>
        public static Button IconBtn(string icon, Action onClick, Color color, float size = 56, string sound = "tap")
        {
            var b = Bare(onClick, sound); b.style.width = size; b.style.height = size; b.style.paddingBottom = size * 0.08f; Skin.Cut(b, Skin.Button(color), Mathf.Min(0.5f, size / 122f)); b.Add(Icon(icon, size * 0.62f)); return b;
        }

        /// <summary>A picture with its name underneath, for the home screen. <paramref name="badge"/>: a red dot with a number or "!".</summary>
        public static Button Tile(string icon, string name, Action onClick, float size, string badge = null)
        {
            var b = Bare(onClick, "tap"); b.style.flexDirection = FlexDirection.Column; b.style.width = size; b.style.height = size * 1.12f; b.style.marginTop = 2; b.style.marginBottom = 2;
            var plate = Box(); plate.pickingMode = PickingMode.Ignore; plate.style.width = size * 0.84f; plate.style.height = size * 0.84f; plate.style.alignItems = Align.Center; plate.style.justifyContent = Justify.Center; plate.style.paddingBottom = size * 0.05f;
            Skin.Cut(plate, Skin.Button(Palette.Hex(0x4B52C8)), Mathf.Min(0.5f, size * 0.84f / 122f)); plate.Add(Icon(icon, size * 0.62f)); b.Add(plate);
            var l = new Big(name, size * 0.21f, Color.white, TextAnchor.MiddleCenter, 0.2f); l.style.marginTop = -size * 0.09f; b.Add(l);
            if (badge != null) b.Add(Badge(badge, size * 0.30f, 0, size * 0.03f)); return b;
        }

        /// <summary>The little red dot that says something is waiting.</summary>
        public static VisualElement Badge(string text, float size, float top, float right)
        {
            var d = Box(); d.pickingMode = PickingMode.Ignore; d.style.position = Position.Absolute; d.style.top = top; d.style.right = right; d.style.minWidth = size; d.style.height = size; d.style.paddingLeft = size * 0.2f; d.style.paddingRight = size * 0.2f;
            d.style.backgroundColor = Skin.Red; Radius(d, size / 2); Border(d, Skin.Ink, 2.5f); d.style.alignItems = Align.Center; d.style.justifyContent = Justify.Center;
            var t = Text(text, size * 0.62f, Color.white, TextAnchor.MiddleCenter); t.style.whiteSpace = WhiteSpace.NoWrap; d.Add(t); return d;
        }

        public static void SetBtnEnabled(Button b, bool on) { b.SetEnabled(on); b.style.opacity = on ? 1f : 0.45f; }

        // ------------------------------------------------------------------ bars, chips, layout

        /// <summary>A bar with a glossy filling. The second element trails behind when the value drops.</summary>
        public static VisualElement Bar(Color fill, float height, out VisualElement fillEl, out VisualElement trail)
        {
            var bg = Box(); bg.pickingMode = PickingMode.Ignore; bg.style.height = height; bg.style.backgroundColor = Skin.A(Skin.Ink, 0.86f); Radius(bg, height / 2); float edge = Mathf.Clamp(height * 0.13f, 2, 4); Pad(bg, edge);
            var well = Box(); well.pickingMode = PickingMode.Ignore; well.style.flexGrow = 1; well.style.overflow = Overflow.Hidden; Radius(well, height / 2 - edge); well.style.backgroundColor = Palette.Hex(0x2C2E66); bg.Add(well);
            VisualElement Layer() { var f = Box(); f.pickingMode = PickingMode.Ignore; f.style.position = Position.Absolute; f.style.left = 0; f.style.top = 0; f.style.bottom = 0; f.style.width = Length.Percent(0); well.Add(f); return f; }
            trail = Layer(); trail.style.backgroundColor = Palette.Hex(0xFFF2C8); Radius(trail, height / 2 - edge);
            fillEl = Layer(); Skin.Cut(fillEl, Skin.Juice(fill), Mathf.Min(0.5f, (height - 2 * edge) / 62f), 30); return bg;
        }
        public static VisualElement Bar(Color fill, float height, float value) { var b = Bar(fill, height, out var f, out _); f.style.width = Length.Percent(Mathf.Clamp01(value) * 100); return b; }

        /// <summary>A dark pill with a picture and a number: money, stars.</summary>
        public static VisualElement Pill(string icon, string text, float size = 22)
        {
            var v = Row(); v.style.backgroundColor = Skin.A(Skin.Ink, 0.72f); v.style.height = size * 1.6f; Radius(v, size * 0.8f); v.style.paddingRight = size * 0.7f; v.style.paddingLeft = icon == null ? size * 0.7f : 0; v.style.flexShrink = 0;
            if (icon != null) { var i = Icon(icon, size * 1.75f); i.style.marginLeft = -size * 0.2f; i.style.marginRight = size * 0.25f; v.Add(i); }
            var l = new Big(text, size, Color.white, TextAnchor.MiddleLeft, 0.12f) { name = "say" }; v.Add(l); return v;
        }

        public static VisualElement Chip(string text, Color c, float size = 14)
        {
            var v = Row(); v.style.backgroundColor = c; Radius(v, size); v.style.paddingLeft = size * 0.75f; v.style.paddingRight = size * 0.75f; v.style.paddingTop = 2; v.style.paddingBottom = 2; v.style.alignSelf = Align.Center; v.style.flexShrink = 0;
            var t = Text(text, size, Skin.Ink, TextAnchor.MiddleCenter); t.style.whiteSpace = WhiteSpace.NoWrap; v.Add(t); return v;
        }

        /// <summary>One line of a list: picture, words, something on the right.</summary>
        public static VisualElement Line(string icon, string title, string sub, Color titleColor, out VisualElement words, float iconSize = 56)
        {
            var row = Row(); row.pickingMode = PickingMode.Position; row.style.marginBottom = 7; row.style.backgroundColor = new Color(1, 1, 1, 0.09f); Radius(row, 18); row.style.paddingTop = 7; row.style.paddingBottom = 7; row.style.paddingLeft = 10; row.style.paddingRight = 8; row.style.flexShrink = 0;
            if (icon != null) { var i = Icon(icon, iconSize); i.name = "icon"; i.style.marginRight = 12; row.Add(i); }
            words = Box(); words.pickingMode = PickingMode.Ignore; words.style.flexGrow = 1; words.style.flexShrink = 1; words.style.flexBasis = 0;
            if (title != null) { var t = new Big(title, 23, titleColor, TextAnchor.MiddleLeft, 0.12f, true); words.Add(t); }
            if (!string.IsNullOrEmpty(sub)) words.Add(Text(sub, 15, Skin.Soft)); row.Add(words); return row;
        }

        public static void Radius(VisualElement v, float r) { v.style.borderTopLeftRadius = r; v.style.borderTopRightRadius = r; v.style.borderBottomLeftRadius = r; v.style.borderBottomRightRadius = r; }

        public static void Border(VisualElement v, Color c, float w)
        {
            v.style.borderTopColor = c; v.style.borderBottomColor = c; v.style.borderLeftColor = c; v.style.borderRightColor = c;
            v.style.borderTopWidth = w; v.style.borderBottomWidth = w; v.style.borderLeftWidth = w; v.style.borderRightWidth = w;
        }

        public static void Pad(VisualElement v, float p) { v.style.paddingTop = p; v.style.paddingBottom = p; v.style.paddingLeft = p; v.style.paddingRight = p; }

        public static T Fill<T>(T v) where T : VisualElement { v.style.position = Position.Absolute; v.style.left = 0; v.style.right = 0; v.style.top = 0; v.style.bottom = 0; return v; }

        public static VisualElement Centered() { var v = Box(); Fill(v); v.style.alignItems = Align.Center; v.style.justifyContent = Justify.Center; return v; }

        public static VisualElement Spacer(float h) { var v = Box(); v.style.height = h; v.style.width = h; v.style.flexShrink = 0; v.pickingMode = PickingMode.Ignore; return v; }

        /// <summary>Pop an element in: it grows past its size and settles.</summary>
        public static void Enter(object owner, VisualElement v, float delay, float from = 0.7f, float rise = 24, float dur = 0.34f)
        {
            v.style.opacity = 0;
            Tw.Run(owner, delay, dur, u => { v.style.opacity = Mathf.Clamp01(u * 3); float b = Tw.Back(u); v.style.scale = new Scale(new Vector3(Mathf.LerpUnclamped(from, 1, b), Mathf.LerpUnclamped(from, 1, b), 1)); v.style.translate = new Translate(0, Mathf.LerpUnclamped(rise, 0, b)); });
        }
    }
}
