using System;
using System.Collections.Generic;
using OMX.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static OMX.Game.UIKit;
using Random = UnityEngine.Random;

namespace OMX.Game
{
    /// <summary>What every screen is made of, and the ones that belong to a run: pause, evolve, second chance, results, the stand-in for ads.</summary>
    public sealed partial class UIRoot
    {
        // ------------------------------------------------------------------ opening, redrawing, closing

        readonly List<Action<float>> _loops = new List<Action<float>>();
        string _screen; Action _again; bool _fresh; Vector2 _sized; float _resize = -1;
        ScrollView _scroll; Vector2 _scrollAt;

        /// <summary>A movement that goes on while this screen is open. It gets real time, so it also runs while the game is paused.</summary>
        void Loop(Action<float> f) => _loops.Add(f);

        void Pulse()
        {
            float t = Time.unscaledTime; for (int i = 0; i < _loops.Count; i++) _loops[i](t);
            if (float.IsNaN(_safe.layout.width) || _safe.layout.width < 1) return;
            // the window changed shape, or this is the first layout ever: lay the open screen out again
            var now = new Vector2(PanelW, PanelH); if ((now - _sized).sqrMagnitude > 4) { _resize = _sized == Vector2.zero ? 0 : 0.08f; _sized = now; }
            if (_resize >= 0 && (_resize -= Time.unscaledDeltaTime) < 0) _again?.Invoke();
        }

        void ClearScreens()
        {
            Tw.Stop(_screens); _loops.Clear(); _screens.Clear(); _screens.pickingMode = PickingMode.Ignore;
            _modalOpen = false; _screen = null; _again = null; _back = null; _scroll = null; _noteTop = 10;
            // drop any focus or capture left by the closed screen, so the next one (or the game) always gets input
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            _root.panel?.focusController?.focusedElement?.Blur();
        }

        /// <summary>Start a screen. Opening the one that is already up only redraws it: no entrance, same scroll position.</summary>
        void Open(string key, Action again)
        {
            _fresh = _screen != key; _scrollAt = _fresh || _scroll == null ? Vector2.zero : _scroll.scrollOffset; ClearScreens(); _screen = key; _again = again;
        }

        // ------------------------------------------------------------------ the phone's Back button

        Action _back; float _backFrom, _leaveAsked = -9;

        /// <summary>What Back does on the screen that is being built: the same as its red cross. Not in the first moment, so pressing twice doesn't skip two screens.</summary>
        Action Closes(Action close, float after = 0.25f) { _back = close; if (_fresh) _backFrom = Time.unscaledTime + after; return close; }

        /// <summary>
        /// One step back: out of photo mode, out of the open menu, from the game to the pause card and back again. Cards that need an answer
        /// (birthday, statistics, which power, a second chance, a prize) stay, and so do ads. On the home screen Back leaves the game, after asking.
        /// </summary>
        void GoBack()
        {
            if (_photo || _photoT < 0.05f) { if (_photoT > 0.35f) TogglePhoto(false); return; }
            if (_adLayer.childCount > 0) return;
            if (_back != null) { if (Time.unscaledTime < _backFrom) return; Audio.Play("back", 0.8f); _back(); return; }
            if (Run.State == RunState.Playing) Run.Pause(); else if (_screen == "home") Leave();
        }

        /// <summary>Android only: the game steps aside exactly as with the Home button, so nothing is lost and it opens again in a blink.</summary>
        void Leave()
        {
            if (Application.platform != RuntimePlatform.Android && !Application.isEditor) return;
            if (Time.unscaledTime - _leaveAsked > 3) { _leaveAsked = Time.unscaledTime; DropNotes(); Toast("LEAVE THE GAME?", "Press Back once more", Skin.Teal, "ui_back"); return; }
            _leaveAsked = -9;
#if UNITY_ANDROID && !UNITY_EDITOR
            try { using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var act = player.GetStatic<AndroidJavaObject>("currentActivity"); act.Call<bool>("moveTaskToBack", true); }
            catch (Exception e) { Debug.LogWarning("[OMX] Could not step aside: " + e.Message); Application.Quit(); }
#endif
        }

        /// <summary>An element's entrance, skipped when the screen is only redrawn.</summary>
        void In(VisualElement v, float delay = 0, float from = 0.75f, float rise = 26, float dur = 0.34f) { if (_fresh) Enter(_screens, v, delay, from, rise, dur); }

        /// <summary>A full page inside the safe area. The world stays visible behind it.</summary>
        VisualElement Page() { var v = Box(); v.style.flexGrow = 1; v.pickingMode = PickingMode.Ignore; _screens.Add(v); return v; }

        /// <summary>Darkens the world and catches every touch; its children sit in the middle.</summary>
        VisualElement Backdrop(float dim)
        {
            var bg = Centered(); var c = Palette.Hex(0x0E1036); bg.style.backgroundColor = Skin.A(c, dim); _screens.Add(bg); _modalOpen = true;
            if (_fresh) Tw.Run(_screens, 0, 0.18f, u => bg.style.backgroundColor = Skin.A(c, dim * u)); return bg;
        }

        /// <summary>A list that scrolls, with a slim bar in our colours.</summary>
        ScrollView Scroll()
        {
            var sv = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, mouseWheelScrollSize = 60 }; sv.style.flexShrink = 1;
            var bar = sv.verticalScroller; bar.lowButton.style.display = DisplayStyle.None; bar.highButton.style.display = DisplayStyle.None; bar.style.width = 12; bar.style.minWidth = 12; bar.style.maxWidth = 12; bar.style.backgroundColor = Color.clear; Border(bar, Color.clear, 0);
            var sl = bar.slider; sl.style.marginTop = 0; sl.style.marginBottom = 0; sl.style.minWidth = 12; sl.style.maxWidth = 12;
            var track = sl.Q("unity-tracker"); if (track != null) { track.style.backgroundColor = Color.clear; Border(track, Color.clear, 0); }
            var edge = sl.Q("unity-dragger-border"); if (edge != null) edge.style.display = DisplayStyle.None;
            var knob = sl.Q("unity-dragger"); if (knob != null) { knob.style.backgroundColor = Skin.A(Skin.Rim, 0.85f); Border(knob, Color.clear, 0); Radius(knob, 4); knob.style.width = 7; knob.style.left = 3; }
            _scroll = sv; var at = _scrollAt; if (at.y > 0) Tw.After(_screens, 0.03f, () => sv.scrollOffset = at); return sv;
        }

        /// <summary>A big menu: picture and title, money on the right, a red cross. Returns the part that scrolls.</summary>
        ScrollView Sheet(string icon, string title, Action close, float width, out VisualElement foot, params VisualElement[] pills)
        {
            float w = Mathf.Min(width, PanelW - 16); var p = Panel(0); p.style.width = w; p.style.maxHeight = PanelH - (Wide ? 14 : 60); p.style.paddingLeft = 18; p.style.paddingRight = 18; p.style.paddingTop = 11; p.style.paddingBottom = 15;
            var head = Row(Justify.SpaceBetween); head.style.flexShrink = 0; p.Add(head);
            var left = Row(); left.Add(Icon(icon, 54)); var t = new Big(title, 35, Color.white, TextAnchor.MiddleLeft); t.style.marginLeft = 6; left.Add(t); head.Add(left);
            var right = Row(); head.Add(right); bool two = pills.Length > 1 && w < 640; VisualElement money = right; if (two) { money = Row(Justify.Center); money.style.marginTop = 4; money.style.flexShrink = 0; p.Add(money); }
            foreach (var x in pills) { x.style.marginLeft = 10; x.style.marginRight = 4; money.Add(x); }
            var no = IconBtn("ui_close", Closes(close), Skin.Red, 50, "back"); no.style.marginRight = -4; right.Add(no);
            var sv = Scroll(); sv.style.marginTop = 6; p.Add(sv); foot = Row(Justify.Center, true); foot.style.flexShrink = 0; foot.style.marginTop = 4; p.Add(foot);
            Backdrop(0.62f).Add(p); In(p, 0, 0.82f, 34); return sv;
        }

        /// <summary>A purple button: watch a video, get this. Always your choice, and greyed out while there is none to show.</summary>
        /// <summary>
        /// Says "AD" and what you get. It is only there while a video really is: players who get no reward ads never see one, and nothing
        /// they need hangs on it. While the next video is still loading its place stays empty, so nothing moves under a finger when it
        /// arrives. <paramref name="also"/> false: visible, but not now (the words say why).
        /// </summary>
        Button AdBtn(string text, string sub, string placement, Action onClick, float size = 22, float minWidth = 0, bool also = true)
        {
            var b = Btn2(text, sub, onClick, Skin.Purple, size, "ui_video", minWidth); bool can = Services.Ads.CanShow(placement, out var why), soon = why == AdManager.NotReady;
            var tag = Box(); tag.name = "ad"; tag.pickingMode = PickingMode.Ignore; tag.style.position = Position.Absolute; tag.style.left = size * 0.2f; tag.style.top = -size * 0.3f; tag.style.backgroundColor = Skin.Yellow; Radius(tag, size * 0.28f); Border(tag, Skin.Ink, 2.5f); tag.style.paddingLeft = size * 0.26f; tag.style.paddingRight = size * 0.26f; tag.style.height = Mathf.Max(20, size * 0.95f); tag.style.justifyContent = Justify.Center;
            tag.Add(Text("AD", Mathf.Max(13, size * 0.6f), Skin.Ink, TextAnchor.MiddleCenter)); b.Add(tag); b.style.marginTop = size * 0.36f; SetBtnEnabled(b, also && can);
            if (soon) { b.style.visibility = Visibility.Hidden; float next = 0; Loop(t => { if (!soon || t < next) return; next = t + 0.5f; if (!Services.Ads.CanShow(placement, out _)) return; soon = false; b.style.visibility = Visibility.Visible; SetBtnEnabled(b, also); }); }
            else if (!can && (also || Services.Audience.RewardAds == 0)) b.style.display = DisplayStyle.None;
            return b;
        }

        /// <summary>A button with a picture, a loud word and a quiet line.</summary>
        static Button Btn2(string text, string sub, Action onClick, Color c, float size, string icon, float minWidth = 0, string sound = "tap")
        {
            if (sub == null) return Btn(text, onClick, c, size, icon, minWidth, sound);
            var b = Btn(null, onClick, c, size * 1.18f, null, minWidth, sound); b.style.paddingLeft = size * 0.7f; b.style.paddingRight = size * 0.9f;
            if (icon != null) { var i = Icon(icon, size * 1.75f); i.style.marginRight = size * 0.35f; b.Add(i); }
            var w = Box(); w.pickingMode = PickingMode.Ignore; w.style.alignItems = icon != null ? Align.FlexStart : Align.Center; b.Add(w); w.Add(new Big(text, size, Color.white)); var l = Shade(Text(sub, Mathf.Max(12, size * 0.56f), Color.white), 1); l.style.whiteSpace = WhiteSpace.NoWrap; l.style.marginTop = -1; l.style.marginLeft = size * 0.1f; w.Add(l); return b;
        }

        static VisualElement Tall(Button b) { var v = Box(); v.pickingMode = PickingMode.Ignore; v.style.alignItems = Align.Center; v.Add(b); return v; }

        /// <summary>Turning sun rays behind a prize.</summary>
        VisualElement Rays(VisualElement on, float size, Color c, float speed = 16)
        {
            var r = new VisualElement { pickingMode = PickingMode.Ignore }; r.style.position = Position.Absolute; r.style.width = size; r.style.height = size; r.style.left = Length.Percent(50); r.style.top = Length.Percent(50); r.style.marginLeft = -size / 2; r.style.marginTop = -size / 2;
            r.style.backgroundImage = new StyleBackground(Skin.Rays); r.style.unityBackgroundImageTintColor = c; on.Insert(0, r); Loop(t => r.style.rotate = new Rotate(t * speed % 360)); return r;
        }

        static readonly uint[] PaperColors = { 0xFF5A8A, 0xFFD23A, 0x3AE0C8, 0x7A6AFF, 0x5AD04A, 0xFF9A3A, 0x4AB4FF };

        /// <summary>Paper snippets flying out of a point of the open screen.</summary>
        void Party(VisualElement on, float x, float y, int n, float power = 1)
        {
            for (int i = 0; i < n; i++)
            {
                var bit = new VisualElement { pickingMode = PickingMode.Ignore }; float s = Random.Range(8f, 16f); bit.style.position = Position.Absolute; bit.style.left = x; bit.style.top = y; bit.style.width = s; bit.style.height = s * Random.Range(0.5f, 1f); bit.style.backgroundColor = Palette.Hex(PaperColors[Random.Range(0, PaperColors.Length)]); Radius(bit, 2); on.Add(bit);
                float a = Random.Range(0, 6.283f), v = Random.Range(160f, 520f) * power, vx = Mathf.Cos(a) * v, vy = Mathf.Sin(a) * v - 240 * power, spin = Random.Range(-600f, 600f), dur = Random.Range(0.9f, 1.6f);
                Tw.Run(_screens, 0, dur, u => { float t = u * dur; bit.style.translate = new Translate(vx * t * (1 - 0.3f * u), vy * t + 430 * t * t); bit.style.rotate = new Rotate(spin * t); bit.style.opacity = u > 0.7f ? (1 - u) / 0.3f : 1; }, () => bit.RemoveFromHierarchy());
            }
        }

        /// <summary>Run a number up to its value, with ticks.</summary>
        void CountUp(Big b, double from, double to, Func<double, string> say, float delay, float dur, string tick = "coin", bool always = false)
        {
            if (!always && !_fresh) { b.Say = say(to); return; }
            b.Say = say(from); float last = 0;
            Tw.Run(_screens, delay, dur, u => { b.Say = say(from + (to - from) * Tw.Out(u)); if (tick == null || u >= 0.95f || Time.unscaledTime - last < 0.075f) return; last = Time.unscaledTime; Audio.Play(tick, 0.3f, 0.9f + u * 0.5f); }, () => Bump(b, 1.3f, 0.3f));
        }

        /// <summary>12,345 and 1.2M: money that always fits its pill.</summary>
        static string Money(long n) => n < 100000 ? n.ToString("N0") : n < 1000000 ? (n / 1000f).ToString("0.#") + "K" : (n / 1000000f).ToString("0.##") + "M";
        VisualElement Essence() => Pill("ui_essence", Money(Services.Save.essence));
        VisualElement Shards() => Pill("ui_shard", Money(Services.Save.skinShards));

        // ------------------------------------------------------------------ first launch

        /// <summary>
        /// The age question, asked once a year between two runs. It has to stay neutral: nothing filled in, no hint that an age matters, and
        /// every answer leads to the same game. Only the age group is kept.
        /// </summary>
        void ShowAge()
        {
            Open("age", ShowAge); if (_fresh) { _born[0] = _born[1] = _born[2] = ""; _bornAt = 0; } bool wide = Wide; var p = Panel(20); p.style.width = Mathf.Min(wide ? 760 : 500, PanelW - 20); p.style.alignItems = Align.Center;
            p.Add(new Big("WHEN IS YOUR BIRTHDAY?", wide ? 36 : 34, Skin.Yellow)); p.Add(Text("Enter your full date of birth. We don't save the date.", 15.5f, Color.white, TextAnchor.MiddleCenter));
            var fields = Row(Justify.Center); fields.style.marginTop = 8; p.Add(fields); string[] names = { "MONTH", "DAY", "YEAR" }; var cells = new VisualElement[3]; var says = new Big[3]; string[] months = { "JAN", "FEB", "MAR", "APR", "MAY", "JUN", "JUL", "AUG", "SEP", "OCT", "NOV", "DEC" };
            // one set of keys for everything: month names first, then numbers
            var keys = Row(Justify.Center, true); keys.style.width = wide ? 620 : 420; keys.style.height = wide ? 190 : 250; keys.style.alignContent = Align.Center; var wrong = Text(" ", 15, Palette.Hex(0xFF9AA8), TextAnchor.MiddleCenter);
            for (int i = 0; i < 3; i++)
            {
                int n = i; var col = Box(); col.style.alignItems = Align.Center; col.style.marginLeft = 5; col.style.marginRight = 5; col.Add(Text(names[i], 13, Skin.Soft, TextAnchor.MiddleCenter)); var c = Bare(() => { _bornAt = n; Show(); }, "swish"); c.style.width = i == 2 ? 132 : 104; c.style.height = 52; c.style.backgroundColor = Skin.A(Skin.Ink, 0.6f); Radius(c, 14); says[i] = new Big("", 28, Color.white); c.Add(says[i]); cells[i] = c; col.Add(c); fields.Add(col);
            }
            p.Add(wrong); p.Add(keys);
            void Show()
            {
                for (int i = 0; i < 3; i++) { says[i].Say = i == 0 && _born[0] != "" ? months[int.Parse(_born[0]) - 1] : _born[i]; Border(cells[i], i == _bornAt ? Skin.Yellow : Skin.A(Skin.Rim, 0.5f), 3); }
                keys.Clear();
                if (_bornAt == 0) for (int m = 1; m <= 12; m++) { int k = m; keys.Add(Btn(months[m - 1], () => { _born[0] = k.ToString(); _bornAt = _born[1] == "" ? 1 : 2; Show(); }, Skin.Blue, 19, null, wide ? 92 : 88)); }
                else
                {
                    for (int d = 1; d <= 10; d++) { int k = d % 10; keys.Add(Btn(k.ToString(), () => Type(k), Skin.Blue, 22, null, wide ? 92 : 72)); } var del = IconBtn("ui_back", () => { if (_born[_bornAt].Length > 0) _born[_bornAt] = _born[_bornAt].Substring(0, _born[_bornAt].Length - 1); Show(); }, Skin.Orange, 52, "back"); keys.Add(del);
                }
            }
            void Type(int k)
            {
                int most = _bornAt == 1 ? 2 : 4; if (_born[_bornAt].Length >= most) return; _born[_bornAt] += k; wrong.text = " "; if (_bornAt == 1 && (_born[1].Length == 2 || k > 3)) _bornAt = 2; Show();
            }
            void Send()
            {
                int age = int.TryParse(_born[0], out int m) && int.TryParse(_born[1], out int d) && int.TryParse(_born[2], out int y) ? Ages.AgeOn(y, m, d, DateTime.Now) : -1;
                if (age < 0) { wrong.text = "Please check the date."; Audio.Play("error", 0.7f); return; }
                Services.SetAge(Ages.BandFor(age)); _born[0] = _born[1] = _born[2] = ""; ShowLair();
            }
            Show(); p.Add(Btn("CONTINUE", Send, Skin.Green, 26, null, 230)); if (!string.IsNullOrEmpty(PrivacyUrl)) { var link = Bare(() => Application.OpenURL(PrivacyUrl)); link.Add(Text("<u>Privacy policy</u>", 14, Skin.Soft)); p.Add(link); }
            Backdrop(0.55f).Add(p); In(p);
        }
        readonly string[] _born = { "", "", "" }; int _bornAt;
        const string PrivacyUrl = "https://omnivex-one.vercel.app/privacy.html";

        void ShowConsent()
        {
            Open("consent", ShowConsent); var p = Panel(24); p.style.width = Mathf.Min(640, PanelW - 24); p.style.alignItems = Align.Center;
            bool ads = Services.Audience.MayPersonalize; var top = Row(Justify.Center); top.Add(Icon("hero0", Wide ? 84 : 110)); var t = new Big("ONE QUICK QUESTION", 36, Skin.Yellow); t.style.marginLeft = 8; top.Add(t); p.Add(top); p.Add(Spacer(8));
            p.Add(Text("Omnivex can record anonymous gameplay statistics (how far you get, which powers you pick, which optional ads you watch) to balance the game" + (ads ? ", and can show ads tailored to you" : "") + ". No name, email, contacts or location are collected. Choosing No thanks turns statistics off" + (ads ? " and keeps any ads non-personalized. No ads load until you choose" : "") + ". You can change this any time in Settings.", 16, Color.white, TextAnchor.MiddleCenter));
            p.Add(Spacer(12)); var r = Row(Justify.Center, true); p.Add(r);
            r.Add(Btn("ALLOW", () => { Services.SetConsent(true); ShowLair(); }, Skin.Green, 26, null, 190)); r.Add(Btn("NO THANKS", () => { Services.SetConsent(false); ShowLair(); }, Skin.Blue, 26, null, 190));
            Backdrop(0.55f).Add(p); In(p);
        }

        // ------------------------------------------------------------------ settings

        void ShowSettings(Action back)
        {
            Open("settings", () => ShowSettings(back)); var st = Services.Save.settings; void Done() { Services.Persist(); back(); }
            var list = Sheet("ui_gear", "SETTINGS", Done, 700, out var foot);
            list.Add(Setting("ui_note", "Music", null, Slide(st.music, v => { st.music = v; Audio.MusicVolume = v; }))); list.Add(Setting("ui_speaker", "Sounds", null, Slide(st.sfx, v => { st.sfx = v; Audio.SfxVolume = v; }, () => Audio.Play("gulp", 0.8f))));
            var q = Row(); string[] names = { "LOW", "MEDIUM", "HIGH" };
            for (int i = 0; i < 3; i++) { int qi = i; q.Add(Btn(names[i], () => { st.quality = qi; Bootstrap.ApplyQuality(qi); if (SmoothFrames.I != null) SmoothFrames.I.Restart(); Services.Persist(); ShowSettings(back); }, Bootstrap.CurrentQuality == i ? Skin.Green : Skin.Grey, 16)); }
            list.Add(Setting("ui_star", "Graphics", null, q));
            list.Add(Setting("ui_buzz", "Vibration", null, Switch(st.haptics, v => { st.haptics = v; Haptics.Enabled = v; Haptics.Bump(); })));
            list.Add(Setting("ui_alert", "Screen shake", null, Switch(st.shake, v => { st.shake = v; Rig.ShakeEnabled = v; })));
            list.Add(Setting("ui_bolt", "Reduce flashing", "Softer flashes for sensitive eyes", Switch(st.reducedFlashing, v => st.reducedFlashing = v)));
            var who = Services.Audience;
            if (who.AsksConsent && st.consentAsked) list.Add(Setting("ui_target", "Anonymous statistics", "Helps to balance the game", Switch(st.analyticsConsent, v => Services.SetAnalyticsConsent(v))));
            if (who.MayPersonalize && st.consentAsked) list.Add(Setting("ui_video", "Personalized ads", null, Switch(st.personalizedAds, v => Services.SetPersonalizedAds(v))));
            var r = Row(Justify.Center, true); list.Add(r);
            if (who.Shop)
            {
                bool free = Services.Entitlements.Has(Products.RemoveAds); var rm = Btn(free ? "NO ADS: ACTIVE" : "NO ADS  " + Services.Purchases.PriceLabel(Products.RemoveAds), () => Services.Buy(Products.RemoveAds, ok => ShowSettings(back)), Skin.Orange, 18); SetBtnEnabled(rm, !free); r.Add(rm);
                r.Add(Btn("RESTORE PURCHASES", () => Services.RestorePurchases(() => ShowSettings(back)), Skin.Blue, 18));
                list.Add(Text("No Ads removes the breaks between runs. Reward videos stay available and are always your choice.", 13, Skin.Soft, TextAnchor.MiddleCenter));
            }
            r.Add(Btn("PRIVACY POLICY", () => Application.OpenURL(PrivacyUrl), Skin.Blue, 18));
            list.Add(Text("Omnivex " + Application.version + "  ·  Lettering: Bangers (SIL Open Font License), Roboto (Apache License 2.0)", 12, Skin.Dim, TextAnchor.MiddleCenter));
            foot.Add(Btn("DONE", Done, Skin.Green, 24, null, 200, "back"));
        }

        static VisualElement Setting(string icon, string name, string sub, VisualElement control)
        {
            var row = Line(icon, null, null, Color.white, out var words, 42); words.Add(Text(name, 19, Color.white)); if (sub != null) words.Add(Text(sub, 13, Skin.Soft)); control.style.flexShrink = 0; row.Add(control); return row;
        }

        static VisualElement Slide(float value, Action<float> set, Action let = null)
        {
            var hit = Box(); hit.name = "tap"; hit.style.width = 230; hit.style.height = 42; hit.style.justifyContent = Justify.Center; hit.style.marginRight = 8; var bar = Bar(Skin.Teal, 20, out var fill, out _); hit.Add(bar);
            var knob = new VisualElement { pickingMode = PickingMode.Ignore }; knob.style.position = Position.Absolute; knob.style.width = 40; knob.style.height = 40; knob.style.top = 1; knob.style.marginLeft = -20; knob.style.backgroundImage = new StyleBackground(Skin.Round(Skin.Yellow)); hit.Add(knob);
            void Put(float v) { fill.style.width = Length.Percent(Mathf.Max(4, v * 100)); knob.style.left = Length.Percent(6 + v * 88); } Put(value); bool drag = false;
            void Take(Vector2 p) { float v = Mathf.Clamp01((p.x / Mathf.Max(1, hit.layout.width) - 0.06f) / 0.88f); Put(v); set(v); }
            hit.RegisterCallback<PointerDownEvent>(e => { drag = true; hit.CapturePointer(e.pointerId); Take(e.localPosition); e.StopPropagation(); });
            hit.RegisterCallback<PointerMoveEvent>(e => { if (!drag) return; Take(e.localPosition); e.StopPropagation(); });
            hit.RegisterCallback<PointerUpEvent>(e => { if (!drag) return; drag = false; hit.ReleasePointer(e.pointerId); let?.Invoke(); }); hit.RegisterCallback<PointerCaptureOutEvent>(_ => drag = false); return hit;
        }

        static VisualElement Switch(bool on, Action<bool> set)
        {
            Button b = null; var knob = new VisualElement { pickingMode = PickingMode.Ignore }; knob.style.position = Position.Absolute; knob.style.width = 40; knob.style.height = 40; knob.style.top = 0; knob.style.backgroundImage = new StyleBackground(Skin.Round(Color.white));
            void Put() { Skin.Cut(b, Skin.Button(on ? Skin.Green : Skin.Grey), 0.35f); knob.style.left = on ? 42 : 2; }
            b = Bare(() => { on = !on; set(on); Put(); }); b.style.width = 84; b.style.height = 42; knob.style.transitionProperty = new List<StylePropertyName> { new StylePropertyName("left") }; knob.style.transitionDuration = new List<TimeValue> { new TimeValue(0.12f) }; b.Add(knob); Put(); return b;
        }

        // ------------------------------------------------------------------ pause

        /// <summary>Little pictures of every power, with a dot per level.</summary>
        static VisualElement Powers(Genome g, float size, int most = 99)
        {
            var row = Row(Justify.Center, true); int n = 0;
            foreach (var kv in g.Levels)
            {
                if (n++ >= most) break; var m = MutationCatalog.Get(kv.Key); var c = Box(); c.pickingMode = PickingMode.Ignore; c.style.width = size; c.style.height = size; c.style.marginRight = 5; c.style.marginBottom = 5; c.style.alignItems = Align.Center; c.style.justifyContent = Justify.Center; c.style.backgroundColor = Skin.A(Skin.Ink, 0.5f); Radius(c, size * 0.26f); Border(c, RimOf(m.Rarity), 2);
                c.Add(Icon("m_" + m.Id, size * 0.78f)); if (kv.Value > 1) c.Add(Badge(kv.Value.ToString(), size * 0.36f, -3, -3)); row.Add(c);
            }
            return row;
        }

        public void ShowPause()
        {
            _hud.style.display = DisplayStyle.None; ClearPops(); Open("pause", ShowPause); var g = Player.Genome;
            var p = Panel(20); p.style.width = Mathf.Min(Wide ? 680 : 480, PanelW - 24); p.style.alignItems = Align.Center; p.Add(new Big("PAUSED", 46, Color.white));
            var both = Box(Wide); both.style.alignSelf = Align.Stretch; both.style.alignItems = Align.Center; p.Add(both);
            var info = Box(); info.style.flexGrow = 1; info.style.flexBasis = Wide ? 0 : StyleKeyword.Auto; info.style.alignItems = Align.Center; both.Add(info);
            info.Add(Icon("hero" + CreatureBody.FormFor(g.Tier), Wide ? 128 : 150)); info.Add(new Big(Genome.TierNames[g.Tier].ToUpperInvariant() + "  ·  " + Fmt.Size(Run.Stage, Player.Radius), 24, Skin.Yellow));
            info.Add(Spacer(6)); if (g.Levels.Count > 0) info.Add(Powers(g, 50)); else info.Add(Text("No powers yet. Eat to evolve!", 15, Skin.Soft, TextAnchor.MiddleCenter));
            var b = Box(); b.style.alignItems = Align.Stretch; b.style.width = 280; b.style.marginLeft = Wide ? 14 : 0; b.style.marginTop = Wide ? 0 : 10; both.Add(b);
            b.Add(Btn("RESUME", Closes(Run.Resume), Skin.Green, 32, "ui_play"));
            b.Add(AdBtn("FRENZY", "+50% growth for 90 seconds", Placements.FeedingFrenzy, () => { Run.Resume(); Run.ActivateFrenzy(); }, 21, 0, Player.FrenzyTime <= 0));
            b.Add(Btn("SETTINGS", () => ShowSettings(ShowPause), Skin.Blue, 21, "ui_gear")); b.Add(Btn("END RUN", Run.Abandon, Skin.Red, 21, null, 0, "back"));
            Backdrop(0.55f).Add(p); In(p);
        }

        // ------------------------------------------------------------------ evolve

        static Color RimOf(Rarity r) => r switch { Rarity.Legendary => Palette.Hex(0xFFB81F), Rarity.Rare => Palette.Hex(0x3FA9FF), _ => Palette.Hex(0xA9B4E6) };
        bool _picked;

        public void ShowEvolution(List<MutationDef> offer, Genome g)
        {
            _hud.style.display = DisplayStyle.None; ClearPops(); string key = "evolve"; foreach (var m in offer) key += m.Id + g.Level(m.Id); Open(key, () => ShowEvolution(offer, g)); _picked = false;
            var bg = Backdrop(0.58f); var rays = Rays(bg, 1300, Skin.A(Skin.Yellow, 0.16f), 7); rays.style.top = Length.Percent(Wide ? 44 : 40);
            var t = new Big(Run.Picks > 1 ? "PICK TWO!" : Run.SecondPick ? "ONE MORE!" : "EVOLVE!", Wide ? 62 : 66, Skin.Yellow); bg.Add(t); In(t, 0, 2.0f, 0, 0.4f); Loop(x => t.style.rotate = new Rotate(Mathf.Sin(x * 2.2f) * 1.6f));
            var sub = Shade(Text("Pick a power! What you eat decides what you're offered.", 17, Color.white, TextAnchor.MiddleCenter)); sub.style.marginTop = -4; sub.style.marginBottom = Wide ? 8 : 14; bg.Add(sub);
            var cards = Box(Wide); cards.pickingMode = PickingMode.Ignore; cards.style.justifyContent = Justify.Center; cards.style.alignItems = Wide ? Align.Stretch : Align.Center; bg.Add(cards);
            float w = Wide ? Mathf.Min(244, (PanelW - 40) / offer.Count - 14) : Mathf.Min(520, PanelW - 24); var all = new List<Button>(); int i = 0;
            foreach (var m in offer)
            {
                var def = m; Button card = null;
                card = Card(m, g, w, () =>
                {
                    if (_picked) return; _picked = true; Audio.Play("pick", 0.8f); foreach (var o in all) { if (o == card) continue; var x = o; Tw.Run(_screens, 0, 0.2f, u => { x.style.opacity = 1 - u; x.style.translate = new Translate(0, 120 * u * u); }); }
                    Tw.Run(_screens, 0, 0.26f, u => { float s = 1 + 0.16f * Mathf.Sin(u * 2.2f); card.style.scale = new Scale(new Vector3(s, s, 1)); }, () => Run.Choose(def));
                });
                all.Add(card); cards.Add(card); int n = i++; if (_fresh) { card.style.opacity = 0; Tw.After(_screens, 0.12f + n * 0.12f, () => Audio.Play("card", 0.7f, 0.95f + n * 0.08f)); In(card, 0.12f + n * 0.12f, 0.6f, 160, 0.42f); }
            }
            var low = Row(Justify.Center, true); low.style.marginTop = Wide ? 8 : 12; bg.Add(low);
            if (Run.RerollsLeft > 0) low.Add(Btn2("NEW CARDS", Run.RerollsLeft + (Run.RerollsLeft == 1 ? " free roll left" : " free rolls left"), () => Run.Reroll(false), Skin.Blue, 21, "ui_dice")); else low.Add(AdBtn("NEW CARDS", "Watch a video", Placements.MutationReroll, () => Run.Reroll(true), 21));
            if (Run.CanTakeTwo) low.Add(AdBtn("TAKE TWO", "Watch a video, pick 2 cards", Placements.TakeTwo, Run.TakeTwo, 21)); In(low, 0.55f);
        }

        Button Card(MutationDef m, Genome g, float w, Action pick)
        {
            var dna = Palette.Of(m.Dna); var rim = RimOf(m.Rarity); int lvl = g.Level(m.Id); bool tall = Wide; var card = Bare(pick, null); Skin.Cut(card, Skin.Panel(rim, Color.Lerp(Palette.Hex(0x33378C), dna, 0.22f)), 0.5f);
            card.style.width = w; card.style.flexDirection = tall ? FlexDirection.Column : FlexDirection.Row; card.style.alignItems = Align.Center; card.style.justifyContent = Justify.FlexStart; card.style.paddingLeft = 14; card.style.paddingRight = 14; card.style.paddingTop = tall ? 12 : 10; card.style.paddingBottom = 14; card.style.marginLeft = 7; card.style.marginRight = 7; card.style.minHeight = tall ? 292 : 142;
            float pic = tall ? 122 : 108; var win = Box(); win.pickingMode = PickingMode.Ignore; win.style.width = tall ? Length.Percent(100) : 116; win.style.height = pic; win.style.alignItems = Align.Center; win.style.justifyContent = Justify.Center; win.style.overflow = Overflow.Hidden; win.style.flexShrink = 0; Radius(win, 16); win.style.backgroundColor = Skin.A(Skin.Ink, 0.42f); card.Add(win);
            var glow = new VisualElement { pickingMode = PickingMode.Ignore }; Fill(glow); glow.style.backgroundImage = new StyleBackground(Skin.Glow); glow.style.unityBackgroundImageTintColor = Skin.A(dna, 0.85f); win.Add(glow); if (m.Rarity != Rarity.Common) Rays(win, 260, Skin.A(rim, 0.55f), 24);
            var ic = Icon("m_" + m.Id, pic * 0.9f); win.Add(ic); float ph = m.Id.Length * 0.9f; Loop(t => ic.style.translate = new Translate(0, Mathf.Sin(t * 2.4f + ph) * 3));
            var words = Box(); words.pickingMode = PickingMode.Ignore; words.style.alignItems = tall ? Align.Center : Align.FlexStart; words.style.flexGrow = 1; words.style.flexShrink = 1; if (!tall) { words.style.flexBasis = 0; words.style.marginLeft = 12; } else { words.style.alignSelf = Align.Stretch; words.style.marginTop = 6; } card.Add(words);
            var name = new Big(m.Name.ToUpperInvariant(), tall ? 24 : 25, Color.white, tall ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, 0.15f, true); words.Add(name);
            var pips = Row(); pips.style.marginTop = 3; pips.style.marginBottom = 5; words.Add(pips);
            for (int i = 0; i < m.MaxLevel; i++) { var d = Box(); d.pickingMode = PickingMode.Ignore; d.style.width = 15; d.style.height = 15; d.style.marginRight = 4; Radius(d, 8); Border(d, Skin.Ink, 2.5f); d.style.backgroundColor = i < lvl ? Skin.Yellow : i == lvl ? Skin.Green : Skin.A(Skin.Ink, 0.5f); if (i == lvl) Loop(t => d.style.opacity = 0.62f + 0.38f * Mathf.Sin(t * 6)); pips.Add(d); }
            words.Add(Text(m.Blurb, 15, Palette.Hex(0xE8EBFF), tall ? TextAnchor.UpperCenter : TextAnchor.UpperLeft));
            var tag = Chip(m.Rarity == Rarity.Legendary ? "LEGENDARY" : m.Rarity == Rarity.Rare ? "RARE" : lvl == 0 ? "NEW" : "LEVEL " + (lvl + 1), m.Rarity == Rarity.Common ? lvl == 0 ? Palette.Hex(0x7CF08A) : Skin.Yellow : rim, 13); tag.style.position = Position.Absolute; tag.style.top = 6; tag.style.right = 10; card.Add(tag); return card;
        }

        public void HideEvolution() { ClearScreens(); _hud.style.display = DisplayStyle.Flex; }

        // ------------------------------------------------------------------ second chance

        static readonly (string title, string line)[] Beaten =
        {
            ("", ""), ("GOBBLED UP!", "Something bigger was hungry too."), ("SQUASHED!", "The town throws a party. Too early?"), ("ZAPPED!", "The city switches its lights back on."),
            ("BLASTED!", "A whole planet breathes out."), ("BURNT OUT!", "The stars twinkle with relief."),
        };

        /// <param name="failed">A video didn't come: say so, and leave the choice open.</param>
        public void ShowRevive(RunController.SecondChance how, bool failed = false)
        {
            _hud.style.display = DisplayStyle.None; ClearPops(); Open("revive", () => ShowRevive(how, failed)); var (title, line) = Beaten[Mathf.Clamp(Run.Stage, 1, 5)]; bool boss = Run.ActiveBoss.Active;
            var p = Panel(20); p.style.width = Mathf.Min(500, PanelW - 24); p.style.alignItems = Align.Center; var pic = Icon(boss ? "boss" + Run.Stage : "ui_skull", 128); pic.style.marginTop = -64; p.Add(pic); Loop(t => pic.style.rotate = new Rotate(Mathf.Sin(t * 2.5f) * 5));
            p.Add(new Big(title, 46, Palette.Hex(0xFF7A8A))); p.Add(Text(boss ? Run.ActiveBoss.Title + " wins this round." : line, 17, Color.white, TextAnchor.MiddleCenter)); p.Add(Spacer(10));
            if (failed) p.Add(Text("No video right now. Sorry!", 15, Skin.Yellow, TextAnchor.MiddleCenter));
            if (how != RunController.SecondChance.None)
            {
                const string same = "Back right here, with half your health"; var again = how == RunController.SecondChance.Free ? Btn2("KEEP GOING", same, Run.AcceptRevive, Skin.Green, 28, "ui_heart", 330) : AdBtn("KEEP GOING", same, Placements.SecondChance, Run.AcceptRevive, 28, 330); var box = Tall(again); p.Add(box); Loop(t => { float s = 1 + 0.02f * Mathf.Sin(t * 5); box.style.scale = new Scale(new Vector3(s, s, 1)); });
                int left = how == RunController.SecondChance.Free ? 1 : RunController.MaxRevives - Run.Revives; p.Add(Text(left > 1 ? left + " second chances left in this run" : "Your last second chance in this run", 13, Skin.Soft, TextAnchor.MiddleCenter)); p.Add(Btn("END RUN", Run.DeclineRevive, Skin.Blue, 21, null, 220, "back"));
            }
            else p.Add(Btn("END RUN", Run.DeclineRevive, Skin.Green, 28, null, 280));
            Backdrop(0.4f).Add(p); In(p, 0.25f, 0.6f, 60, 0.4f);
        }

        // ------------------------------------------------------------------ a world is eaten

        bool _worldEgg;

        /// <summary>The prize for a finished world and the way into the next one.</summary>
        public void ShowWorldClear(int eggs, int essence)
        {
            _hud.style.display = DisplayStyle.None; ClearPops(); int world = Run.Stage, to = world + 1; Open("clear" + world, () => ShowWorldClear(eggs, essence)); if (_fresh) _worldEgg = false; bool wide = Wide; var bg = Backdrop(0.5f);
            var head = new Big(Stages.Name(world).ToUpperInvariant() + ": EATEN!", wide ? 54 : 46, Skin.Yellow); bg.Add(head); In(head, 0, 1.9f, 0, 0.4f); Loop(t => head.style.rotate = new Rotate(Mathf.Sin(t * 2.1f) * 1.4f));
            var p = Panel(18); p.style.width = Mathf.Min(wide ? 760 : 480, PanelW - 24); p.style.flexDirection = wide ? FlexDirection.Row : FlexDirection.Column; p.style.alignItems = Align.Center; bg.Add(p); In(p, 0.12f, 0.7f, 50, 0.4f);
            var won = Box(); won.style.alignItems = Align.Center; won.style.flexGrow = 1; if (wide) won.style.flexBasis = 0; p.Add(won); won.Add(Text("YOUR PRIZE", 15, Skin.Soft, TextAnchor.MiddleCenter)); var row = Row(Justify.Center); won.Add(row); int all = eggs + (_worldEgg ? 1 : 0);
            void Prize(string icon, string n, float size, float wait) { var b = Box(); b.pickingMode = PickingMode.Ignore; b.style.width = size; b.style.height = size; b.style.marginLeft = 6; b.style.marginRight = 6; Rays(b, size * 1.7f, Skin.A(Skin.Yellow, 0.5f), 22); b.Add(Icon(icon, size)); var c = new Big(n, size * 0.34f, Color.white); c.style.position = Position.Absolute; c.style.right = -size * 0.08f; c.style.bottom = -size * 0.05f; b.Add(c); row.Add(b); In(b, wait, 0.1f, 30, 0.45f); }
            if (all > 0) Prize("ui_egg", "+" + all, wide ? 118 : 110, 0.3f); Prize("ui_essence", "+" + essence, wide ? 104 : 96, 0.42f);
            if (!_worldEgg) { var more = AdBtn(all > 0 ? "ONE MORE EGG" : "GET AN EGG", "Watch a video", Placements.WorldPrize, () => Services.Ads.ShowRewarded(Placements.WorldPrize, _ => { Services.Save.eggs++; _worldEgg = true; Services.Persist(); Audio.Play("rare"); Haptics.Thud(); ShowWorldClear(eggs, essence); }), 20); more.style.marginTop = 16; won.Add(more); In(more, 0.7f); }
            else { won.Add(Spacer(6)); won.Add(new Big("EGG BAGGED!", 22, Palette.Hex(0x8CFF8A))); }
            var next = Box(); next.style.alignItems = Align.Center; next.style.flexGrow = 1; if (wide) next.style.flexBasis = 0; else next.style.marginTop = 10; p.Add(next); next.Add(Text("NEXT ON THE MENU", 15, Skin.Soft, TextAnchor.MiddleCenter));
            var pic = Icon("w_" + WorldIcon[to], wide ? 150 : 130); next.Add(pic); In(pic, 0.5f, 0.3f, 0, 0.45f); Loop(t => pic.style.translate = new Translate(0, Mathf.Sin(t * 2) * 5)); var name = new Big(Stages.Name(to).ToUpperInvariant(), 30, Color.white); name.style.marginTop = -10; next.Add(name); next.Add(Text("Boss: " + Stages.Bosses[to], 14.5f, Skin.Soft, TextAnchor.MiddleCenter));
            var go = Tall(Btn("LET'S EAT!", Run.NextWorld, Skin.Green, 34, "ui_play", 280)); go.style.marginTop = 10; bg.Add(go); In(go, 0.85f, 0.4f, 40, 0.45f); Loop(t => { float k = 1 + 0.028f * Mathf.Sin(t * 3.4f); if (t > 0) go.style.scale = new Scale(new Vector3(k, k, 1)); });
            if (_fresh) { Audio.Play("win", 0.7f, 1.05f); Tw.After(_screens, 0.25f, () => { Party(bg, PanelW * 0.25f, PanelH * 0.4f, 24); Party(bg, PanelW * 0.75f, PanelH * 0.4f, 24); }); }
        }

        // ------------------------------------------------------------------ results

        bool _doubled;

        public void ShowResults(RunResult r)
        {
            _hud.style.display = DisplayStyle.None; ClearPops(); Open("results", () => ShowResults(r)); var s = Services.Save; if (_fresh) _doubled = false; bool wide = Wide && PanelW > 860; float W = Mathf.Min(wide ? 940 : 510, PanelW - 16);
            var bg = Backdrop(0.66f); var col = Box(); col.pickingMode = PickingMode.Ignore; col.style.alignItems = Align.Center; col.style.width = W; bg.Add(col);
            bool best = r.BestSize || r.BestBiomass; string title = r.Cleared ? (r.Stage >= Stages.Count ? "YOU ATE THE UNIVERSE!" : Stages.Name(r.Stage).ToUpperInvariant() + ": EATEN!") : best ? "NEW RECORD!" : r.Abandoned ? "RUN OVER" : r.Bosses > 0 ? "WHAT A RUN!" : "GOOD EATING!";
            var head = new Big(title, wide ? 48 : 46, r.Cleared || best ? Skin.Yellow : Color.white); col.Add(head); In(head, 0, 1.8f, 0, 0.4f);
            var p = Panel(16); p.style.alignSelf = Align.Stretch; p.style.marginTop = -4; col.Add(p); In(p, 0.08f, 0.85f, 40); var both = Box(wide); p.Add(both);

            // ---- how big you got
            var a = Box(); a.style.alignItems = Align.Center; a.style.justifyContent = Justify.Center; a.style.width = wide ? 330 : StyleKeyword.Auto; a.style.flexShrink = 0; both.Add(a);
            var pic = Box(); pic.pickingMode = PickingMode.Ignore; pic.style.height = wide ? 176 : 150; pic.style.alignSelf = Align.Stretch; pic.style.alignItems = Align.Center; pic.style.justifyContent = Justify.Center; a.Add(pic); Rays(pic, wide ? 330 : 280, Skin.A(best || r.Cleared ? Skin.Yellow : Skin.Rim, 0.5f));
            var me = Icon("hero" + CreatureBody.FormFor(r.Tier), wide ? 176 : 150); pic.Add(me); In(me, 0.25f, 0.2f, 0, 0.5f); Loop(t => { me.style.translate = new Translate(0, Mathf.Sin(t * 1.7f) * 4); me.style.rotate = new Rotate(Mathf.Sin(t * 1.3f) * 2.5f); });
            a.Add(Text("YOU GREW TO", 15, Skin.Soft, TextAnchor.MiddleCenter)); var size = new Big("", Fmt.Length(r.Size).Length > 12 ? 35 : 44, Skin.Yellow); size.style.marginTop = -3; a.Add(size); CountUp(size, r.Size * 0.02, r.Size, Fmt.Length, 0.4f, 0.9f, "tap");
            if (r.BestSize) { var c = Chip("YOUR BIGGEST EVER", Skin.Yellow, 14); a.Add(c); In(c, 1.3f, 2f, 0); }

            // ---- what you did
            var d = Box(); d.style.flexGrow = 1; d.style.flexShrink = 1; if (wide) { d.style.flexBasis = 0; d.style.marginLeft = 14; } else d.style.marginTop = 8; both.Add(d);
            var grid = Row(Justify.Center, true); d.Add(grid); int k = 0;
            void Stat(string icon, string value, string label)
            {
                var c = Row(); c.style.width = Length.Percent(33.3f); c.style.height = 52; var i = Icon(icon, 42); i.style.marginRight = 5; c.Add(i); var w = Box(); w.pickingMode = PickingMode.Ignore; w.Add(new Big(value, 23, Color.white, TextAnchor.MiddleLeft, 0.13f)); var l = Text(label, 12.5f, Skin.Soft); l.style.marginTop = -2; w.Add(l); c.Add(w); grid.Add(c); In(c, 0.35f + 0.07f * k++, 0.5f, 10, 0.25f);
            }
            Stat("ui_bite", r.Kills.ToString("N0"), "eaten"); Stat("ui_flame", r.BestChain.ToString(), "best chain"); if (r.Bosses > 0) Stat("ui_crown", r.Bosses.ToString(), r.Bosses == 1 ? "boss beaten" : "bosses beaten"); else Stat("ui_clock", $"{(int)r.Seconds / 60}:{(int)r.Seconds % 60:00}", "time");
            Stat("ui_target", r.Hunts.ToString(), r.Hunts == 1 ? "hunt done" : "hunts done"); Stat("ui_bolt", r.Evolutions.ToString(), "powers"); if (r.Stage >= 2) Stat(r.Stage == 2 ? "b_house" : r.Stage == 3 ? "b_tower" : r.Stage == 4 ? "b_village" : "b_moon", r.Buildings.ToString("N0"), r.Stage >= 5 ? "swallowed" : "flattened"); else Stat("ui_leaf", Fmt.Mass(r.Biomass), "growth");

            // ---- player level
            var xp = Row(); xp.style.marginTop = 5; xp.style.backgroundColor = Skin.A(Skin.Ink, 0.4f); Radius(xp, 18); xp.style.paddingLeft = 6; xp.style.paddingRight = 10; xp.style.height = 58; d.Add(xp); In(xp, 0.75f, 0.8f, 14);
            var bd = LevelBadge(s.level, 52, out var num); xp.Add(bd); var mid = Box(); mid.pickingMode = PickingMode.Ignore; mid.style.flexGrow = 1; mid.style.marginLeft = 6; xp.Add(mid); var note = Text("+" + r.Xp + " XP", 13.5f, Skin.Soft); mid.Add(note); mid.Add(Bar(Skin.Purple, 19, out var fill, out _)); var egg = Icon("ui_egg", 48); egg.style.marginLeft = 8; xp.Add(egg);
            int l0 = s.level - r.LevelsUp; double x0 = s.xp - r.Xp; for (int l = l0; l < s.level; l++) x0 += PlayerLevel.Need(l);
            void Got() { note.text = r.LevelsUp > 1 ? "LEVEL UP!  +" + r.LevelsUp + " EGGS" : "LEVEL UP!  +1 EGG"; note.style.color = Skin.Yellow; egg.Add(Badge("+" + r.LevelsUp, 22, -4, -6)); }
            void Climb(int l, double from) { bool last = l >= s.level; double need = PlayerLevel.Need(l), to = last ? s.xp : need; Tw.Run(_screens, 0, 0.55f, u => fill.style.width = Length.Percent((float)(100 * (from + (to - from) * Tw.Out(u)) / need)), () => { if (last) return; num.Say = (l + 1).ToString(); Bump(bd, 1.6f, 0.4f); Bump(egg, 1.7f, 0.5f); Audio.Play("tier", 0.7f, 1.15f); if (l + 1 >= s.level) Got(); Climb(l + 1, 0); }); }
            if (_fresh) { num.Say = l0.ToString(); fill.style.width = Length.Percent((float)(100 * x0 / PlayerLevel.Need(l0))); Tw.After(_screens, 1.35f, () => Climb(l0, x0)); } else { fill.style.width = Length.Percent(100 * PlayerLevel.Progress(s)); if (r.LevelsUp > 0) Got(); }

            // ---- money
            var pay = Row(Justify.SpaceBetween, true); pay.style.marginTop = 5; d.Add(pay); In(pay, 0.9f, 0.8f, 14); var sum = Row(); sum.Add(Icon("ui_essence", 54)); var got = new Big("", 38, Skin.Yellow, TextAnchor.MiddleLeft); sum.Add(got); pay.Add(sum); int e = r.Essence + r.HuntEssence;
            if (r.Doubled) { bool now = !_doubled; _doubled = true; CountUp(got, e, e + r.Essence, v => "+" + v.ToString("N0"), 0, 0.7f, "coin", now); var x2 = new Big("DOUBLED!", 24, Palette.Hex(0x8CFF8A)); pay.Add(x2); if (now) { Bump(x2, 2, 0.4f); Tw.After(_screens, 0.02f, () => Party(bg, PanelW * 0.62f, PanelH * 0.55f, 26)); } }
            else { CountUp(got, 0, e, v => "+" + v.ToString("N0"), 1.0f, 0.8f); pay.Add(AdBtn("DOUBLE IT", "Watch a video", Placements.DoubleEssence, Run.DoubleEssence, 22)); }
            if (r.Eons > 0) { var eo = Row(); eo.Add(Icon("ui_eon", 40)); eo.Add(new Big($"+{r.Eons} EONS", 24, EonColor)); var open = Text($"Ascension {s.ascensionUnlocked} is open", 15, Color.white); open.style.marginLeft = 14; eo.Add(open); d.Add(eo); }

            // ---- what is next
            var next = Row(); next.style.marginTop = 6; p.Add(next); float way = Mathf.Clamp01(GrowthPace.Progress(r.Stage, r.Biomass));   // in playing time, not in points
            int afford = Lab.Affordable(s);
            var goal = Box(); goal.pickingMode = PickingMode.Ignore; goal.style.flexGrow = 1; goal.style.flexShrink = 1; goal.style.flexBasis = 0; goal.style.marginRight = 10; next.Add(goal);
            string say = afford > 0 ? $"You can buy {afford} upgrade{(afford == 1 ? "" : "s")} in the LAB. Stronger every run!" : r.Cleared ? "The next world is waiting." : r.BossKilled ? "One boss down. The next world is close!" : way >= 1 ? "You met " + Stages.Bosses[r.Stage] + ". Bite back next time!" : $"{way * 100:0}% of the way to {Stages.Bosses[r.Stage]}";
            goal.Add(Text(say, 15, afford > 0 ? Skin.Yellow : Color.white)); if (!r.Cleared && !r.BossKilled) { var gb = Bar(Skin.Pink, 18, way); gb.style.marginTop = 4; gb.style.marginRight = 26; goal.Add(gb); var bi = At(Icon("boss" + r.Stage, 56), null, null, -8, -12); goal.Add(bi); }
            var go = Btn("CONTINUE", Closes(() => { _eggNext = r.LevelsUp > 0; Run.LeaveResults(); }, 1.6f), Skin.Green, wide ? 29 : 28, null, 200); next.Add(go); In(go, 1.0f);
            if (!_fresh) return; if (r.Cleared || best || r.LevelsUp > 0) { Audio.Play("win", 0.7f, 1.05f); Tw.After(_screens, 0.3f, () => { Party(bg, PanelW * 0.25f, PanelH * 0.4f, 24); Party(bg, PanelW * 0.75f, PanelH * 0.4f, 24); }); }
        }

        /// <summary>The purple badge with your level on it.</summary>
        static VisualElement LevelBadge(int level, float size, out Big number)
        {
            var b = Icon("ui_xp", size); b.style.alignItems = Align.Center; b.style.justifyContent = Justify.Center; number = new Big(level.ToString(), size * 0.46f, Color.white); number.style.marginTop = -size * 0.02f; b.Add(number); return b;
        }

        // ------------------------------------------------------------------ the stand-in for ads

        Action _abortTestAd;

        void ShowTestAd(string placement, AdFormat format, Action<AdResult, bool> done)
        {
            _adLayer.Clear(); _adLayer.pickingMode = PickingMode.Position; var bg = Centered(); bg.style.backgroundColor = Palette.Hex(0x1A1440); _adLayer.Add(bg);
            bg.Add(Icon("ui_video", 120)); bg.Add(new Big("TEST AD", 60, Skin.Yellow)); bg.Add(Text("Development placeholder. No real ad is shown and no money is earned.", 17, Skin.Soft, TextAnchor.MiddleCenter)); bg.Add(Spacer(8));
            bg.Add(Text(format == AdFormat.Rewarded ? "Reward: " + Rewards.Describe(Services.Ads.Config.Get(placement)?.rewardId) : "A short break between two runs", 19, Color.white, TextAnchor.MiddleCenter));
            var count = new Big("3", 54, Color.white); bg.Add(count); var row = Row(Justify.Center); bg.Add(row);
            float prevScale = Time.timeScale; Time.timeScale = 0; bool finished = false;
            void Close() { _adLayer.Clear(); _adLayer.pickingMode = PickingMode.Ignore; if (Run.State != RunState.Paused) Time.timeScale = prevScale; }   // put away during the ad: the pause card waits underneath
            // if the ad manager gives up on this ad (timeout), close the overlay without reporting a result
            _abortTestAd = () => { if (finished) return; finished = true; Close(); };
            void Finish(AdResult res, bool earned) { if (finished) return; finished = true; Close(); done(res, earned); }
            if (format == AdFormat.Rewarded) row.Add(Btn("SKIP (NO REWARD)", () => Finish(AdResult.Skipped, false), Skin.Grey, 18, null, 0, "back"));
            int secs = 3;
            bg.schedule.Execute(() => { secs--; count.Say = secs > 0 ? secs.ToString() : ""; if (secs == 0) row.Add(Btn(format == AdFormat.Rewarded ? "CLOSE & CLAIM" : "CLOSE", () => Finish(AdResult.Completed, format == AdFormat.Rewarded), Skin.Green, 24)); }).Every(1000).Until(() => secs <= 0 || finished);
        }
    }
}
