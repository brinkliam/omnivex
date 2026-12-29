using System.Collections.Generic;
using OMX.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static OMX.Game.UIKit;

namespace OMX.Game
{
    /// <summary>Everything that pops up during play: numbers at the mouth, shouted words, the chain counter, hunts, banners and notes.</summary>
    public sealed partial class UIRoot
    {
        // ------------------------------------------------------------------ numbers and words that float out of the world

        sealed class Floater { public VisualElement El; public Big Say; public Label Sub; public Vector3 At; public float T, Life, Amount, Drift, Size; public bool Merge; public Color C; public string Sign; }
        readonly List<Floater> _live = new List<Floater>(); readonly Stack<Floater> _spare = new Stack<Floater>();
        const int MostPops = 12;

        Floater TakePop(Vector3 at, float size, float life, Color c)
        {
            if (_live.Count >= MostPops) { var old = _live[0]; _live.RemoveAt(0); Park(old); }
            Floater p; if (_spare.Count > 0) p = _spare.Pop(); else
            {
                p = new Floater { El = Box() }; p.El.pickingMode = PickingMode.Ignore; p.El.usageHints = UsageHints.DynamicTransform; p.El.style.position = Position.Absolute; p.El.style.left = 0; p.El.style.top = 0; p.El.style.alignItems = Align.Center;
                p.Say = new Big("", 30, Color.white); p.El.Add(p.Say); p.Sub = Shade(Text("", 15, Color.white, TextAnchor.MiddleCenter)); p.Sub.style.whiteSpace = WhiteSpace.NoWrap; p.El.Add(p.Sub); _pops.Add(p.El);
            }
            p.At = at; p.T = 0; p.Life = life; p.Drift = Random.Range(-1f, 1f); p.Merge = false; p.Size = 30 * size; p.Say.Size = Mathf.Round(p.Size); p.Say.Tint = c; p.C = c; p.Sub.style.display = DisplayStyle.None; p.El.style.display = DisplayStyle.Flex; p.El.style.opacity = 0; p.El.BringToFront(); _live.Add(p); return p;
        }
        void Park(Floater p) { p.El.style.display = DisplayStyle.None; _spare.Push(p); }
        void ClearPops() { foreach (var p in _live) Park(p); _live.Clear(); if (_shout != null) _shoutT = 9; }

        /// <summary>What something was worth, shown where it happened. Quick bites in a row add up in one number.</summary>
        public void Number(Vector3 world, float amount, Color c, float size, bool merge = true, string sign = "+")
        {
            if (!HudOn || amount <= 0) return;
            string Shown(float a) => Mathf.Max(1, Fmt.Points(a)).ToString("N0");   // the smallest bite still says +1: nothing you eat is worth nothing
            if (merge)
                for (int i = _live.Count - 1; i >= 0; i--)
                {
                    var q = _live[i]; if (!q.Merge || q.T > 0.16f) continue;
                    q.Amount += amount; q.At = Vector3.Lerp(q.At, world, 0.5f); q.T = Mathf.Min(q.T, 0.06f); q.Size = Mathf.Min(q.Size * 1.07f, 62); q.Say.Size = Mathf.Round(q.Size); q.Say.Say = q.Sign + Shown(q.Amount); return;
                }
            var p = TakePop(world, size, merge ? 0.75f : 0.95f, c); p.Merge = merge; p.Amount = amount; p.Sign = sign; p.Say.Say = sign + Shown(amount);
        }

        /// <summary>A word or two at a place in the world ("TOO SOLID!", with a small line underneath).</summary>
        public void Pop(Vector3 world, string text, Color c, float size, string sub = null)
        {
            if (!HudOn) return; var p = TakePop(world, size, sub == null ? 0.8f : 1.7f, c); p.Say.Say = text; p.Drift *= 0.2f;
            if (sub != null) { p.Sub.text = sub; p.Sub.style.display = DisplayStyle.Flex; }
        }

        void UpdatePops(float dt)
        {
            var cam = Rig.Cam; if (cam == null || _root.panel == null) return;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var p = _live[i]; p.T += dt; if (p.T >= p.Life) { _live.RemoveAt(i); Park(p); continue; }
                float u = p.T / p.Life; var sp = cam.WorldToScreenPoint(p.At); if (sp.z <= 0) { p.El.style.opacity = 0; continue; }
                var q = ToPanel(sp); float w = p.El.layout.width, h = p.El.layout.height; if (float.IsNaN(w) || w < 1) { w = p.Say.Say.Length * p.Size * 0.5f; h = p.Size; }
                float rise = 58 * Tw.Out(u); p.El.style.translate = new Translate(q.x - w * 0.5f + p.Drift * 26 * u, q.y - h * 0.5f - rise);
                float s = p.T < 0.2f ? Mathf.LerpUnclamped(0.3f, 1, Tw.Back(p.T / 0.2f)) : 1; p.El.style.scale = new Scale(new Vector3(s, s, 1)); p.El.style.opacity = u > 0.7f ? (1 - u) / 0.3f : 1;
            }
        }

        // ------------------------------------------------------------------ shouted words and the chain counter

        Big _shout; float _shoutT = 9, _shoutTilt;
        VisualElement _chain, _chainFill; Big _chainNum, _chainWord; int _cChain = -1; float _chainGone; Vector2 _chainAt;

        void BuildChain()
        {
            _chain = At(Box(), 0, 0); _chain.style.alignItems = Align.Center; _chain.usageHints = UsageHints.DynamicTransform; _hud.Add(_chain);
            _chainNum = new Big("", 50, Color.white); _chain.Add(_chainNum); _chainWord = new Big("CHAIN", 18, Color.white); _chainWord.style.marginTop = -10; _chain.Add(_chainWord);
            var b = Bar(Skin.Yellow, 11, out _chainFill, out _); b.style.width = 78; b.style.marginTop = 1; _chain.Add(b); Quiet(_chain); _chain.style.display = DisplayStyle.None;
            _shout = new Big("", 54, Color.white, TextAnchor.MiddleCenter, 0.2f); At(_shout, 0, 0, 0); _shout.usageHints = UsageHints.DynamicTransform; _shout.style.display = DisplayStyle.None; _hud.Add(_shout);
        }

        /// <summary>One loud word under the creature: YUM!, BITE NOW!</summary>
        public void Callout(string word, Color c, float size)
        {
            if (_shout == null) return; _shout.Say = word; _shout.Tint = c; _shout.Size = Mathf.Round(52 * size); _shoutT = 0; _shoutTilt = Random.Range(3f, 7f) * (Random.value < 0.5f ? -1 : 1);
        }

        void UpdateChain(float dt)
        {
            _shoutT += dt; bool on = _shoutT < 1.05f; Show(_shout, on);
            if (on)
            {
                float u = _shoutT / 1.05f, s = _shoutT < 0.24f ? Mathf.LerpUnclamped(2.1f, 1, Tw.Back(_shoutT / 0.24f)) : 1 + 0.03f * Mathf.Sin(_shoutT * 26); _shout.style.scale = new Scale(new Vector3(s, s, 1)); _shout.style.rotate = new Rotate(_shoutTilt * (1 - u * 0.5f));
                _shout.style.opacity = u > 0.75f ? (1 - u) / 0.25f : Mathf.Clamp01(_shoutT / 0.07f); _shout.style.top = PanelH * 0.685f - _shout.Size * 0.5f - 14 * Tw.Out(u);
            }

            var m = Feel.I != null ? Feel.I.Meter : null; int n = m != null ? m.Combo : 0;
            if (n >= 3 && Run.State != RunState.BossIntro)
            {
                if (n != _cChain) { _cChain = n; _chainNum.Say = n.ToString(); var c = Color.Lerp(Color.white, Feel.Gold, Mathf.Clamp01((n - 3) / 10f)); if (n > 20) c = Color.Lerp(Feel.Gold, Palette.Hex(0xFF5AA0), Mathf.Clamp01((n - 20) / 40f)); _chainNum.Tint = c; _chainNum.Size = Mathf.Round(46 + Mathf.Min(26, n * 0.6f)); Bump(_chainNum, 1.35f, 0.24f); _chainWord.Say = "CHAIN"; }
                _chainGone = 0; _chain.style.opacity = 1; _chainFill.style.width = Length.Percent(m.Combo01 * 100); Show(_chain, true);
            }
            else if (_chain.style.display != DisplayStyle.None) { _chainGone += dt; _chainFill.style.width = Length.Percent(0); _chain.style.opacity = Mathf.Clamp01(1.3f - _chainGone * 1.6f); if (_chainGone > 0.85f) { Show(_chain, false); _cChain = -1; } }
            if (_chain.style.display == DisplayStyle.None || Rig.Cam == null) return;
            // beside the creature, never on top of it
            var sp = Rig.Cam.WorldToScreenPoint(Player.transform.position); var q = ToPanel(sp); float side = PanelH * (Wide ? 0.27f : 0.17f); var want = new Vector2(Mathf.Clamp(q.x + side, 60, PanelW - 70), Mathf.Clamp(q.y - PanelH * 0.15f, _titleDur > 0 ? PanelH * (Wide ? 0.15f : 0.17f) + 165 : 120, PanelH - 140));   // and below a title, never across it
            if (_chainAt == Vector2.zero || (want - _chainAt).sqrMagnitude > 90000) _chainAt = want; _chainAt = Vector2.Lerp(_chainAt, want, 1 - Mathf.Exp(-dt * 9)); float w = _chain.layout.width; if (float.IsNaN(w)) w = 80; _chain.style.translate = new Translate(_chainAt.x - w * 0.5f, _chainAt.y - 40);
        }

        /// <summary>A chain broke: show what it was for a moment.</summary>
        public void ChainOver(int length) { if (length < 5) return; _chainWord.Say = "BITE CHAIN"; _chainNum.Tint = Skin.Soft; }

        // ------------------------------------------------------------------ the feast

        public void FeastOn() { Callout("FEAST!", Feel.Gold, 1.5f); Bump(_feastBox, 1.6f, 0.5f); }
        public void FeastOff() { }

        // ------------------------------------------------------------------ hunts

        static string HuntPicture(Hunt h, int stage) => h.Goal switch
        {
            Hunt.What.Kind when Skin.HasIcon("k_" + h.Kind) => "k_" + h.Kind,
            Hunt.What.Chain => "ui_bite",
            Hunt.What.Topple => stage switch { 2 => "b_house", 3 => "b_tower", 4 => "b_village", _ => "b_moon" },
            _ => "ui_target",
        };

        public void HuntNew(Hunt h)
        {
            Tw.Stop(_hunt); SetIcon(_huntIcon, HuntPicture(h, Run.Stage)); _huntLine.Say = h.Line; _huntLine.Tint = Color.white; _cHunt = -1; _huntCount.Say = "0 / " + h.Need; Show(_huntTick, false); Show(_hunt, true); _hunt.style.opacity = 1;
            Tw.Run(_hunt, 0, 0.42f, u => _hunt.style.translate = new Translate(Mathf.LerpUnclamped(-330, 0, Tw.Back(u)), 0));
        }

        public void HuntDone(Hunt h)
        {
            _huntCount.Say = h.Need + " / " + h.Need; _huntFill.style.width = Length.Percent(100); Show(_huntTick, true); _huntLine.Say = "+" + h.Pay + " ESSENCE"; _huntLine.Tint = Feel.Gold; Bump(_huntTick, 2.2f, 0.4f); Callout("HUNT DONE!", Palette.Hex(0x8CFF8A), 0.95f);
            Tw.Run(_hunt, 1.7f, 0.35f, u => { _hunt.style.translate = new Translate(-330 * u * u, 0); if (u >= 1) Show(_hunt, false); });
        }

        /// <summary>Hide a hunt that no longer counts (new world, new run).</summary>
        public void HuntClear() { Tw.Stop(_hunt); Show(_hunt, false); }

        // ------------------------------------------------------------------ banners

        Big _bigTitle; Label _bigSub; float _titleT, _titleDur;

        void BuildTitles()
        {
            _titles = At(Box(), 0, 0, 0); _titles.pickingMode = PickingMode.Ignore; _titles.style.alignItems = Align.Center; _titles.style.justifyContent = Justify.Center; _safe.Add(_titles);
            _bigTitle = new Big("", 60, Color.white, TextAnchor.MiddleCenter, 0.17f); _titles.Add(_bigTitle);
            _bigSub = Shade(Text("", 20, Color.white, TextAnchor.MiddleCenter)); _bigSub.style.maxWidth = 640; _bigSub.style.backgroundColor = Skin.A(Skin.Ink, 0.72f); Radius(_bigSub, 15); _bigSub.style.paddingLeft = _bigSub.style.paddingRight = 16; _bigSub.style.paddingTop = 3; _bigSub.style.paddingBottom = 4; _titles.Add(_bigSub); Quiet(_titles);
            _titles.style.display = DisplayStyle.None; _titles.style.height = 112;
        }

        public void BigTitle(string title, string sub, float duration) => Banner(title, sub, duration, Color.white);

        void Banner(string title, string sub, float duration, Color c)
        {
            _bigTitle.Say = title; _bigTitle.Tint = c; _bigSub.text = sub;
            // fit long banners on a narrow phone instead of cutting them off
            _bigTitle.Size = Mathf.Round(Mathf.Clamp(PanelW * 0.94f / (Mathf.Max(1, title?.Length ?? 1) * 0.47f), 26, 58)); _bigSub.style.maxWidth = PanelW * 0.86f;
            _bigSub.style.display = string.IsNullOrEmpty(sub) ? DisplayStyle.None : DisplayStyle.Flex; _titleT = 0; _titleDur = Mathf.Min(duration, 3.4f);   // long enough to read, short enough not to be in the way
            Show(_titles, true); _titles.style.opacity = 0;
        }

        void TickTitles(float dt)
        {
            if (_titleDur <= 0) return;
            _titles.style.visibility = _modalOpen ? Visibility.Hidden : Visibility.Visible;
            _titleT += dt; float left = _titleDur - _titleT; float bars = HudOn ? _mid.layout.yMax : 0; if (float.IsNaN(bars)) bars = 0;
            _titles.style.top = Mathf.Max(PanelH * (Wide ? 0.15f : 0.17f), Mathf.Min(bars + 2, PanelH * 0.2f));   // right under the bars, clear of the creature
            _titles.style.opacity = Mathf.Clamp01(Mathf.Min(_titleT / 0.12f, left / 0.35f));
            float s = _titleT < 0.36f ? Mathf.LerpUnclamped(1.9f, 1, Tw.Back(_titleT / 0.36f)) : 1 + _titleT * 0.008f; _bigTitle.style.scale = new Scale(new Vector3(s, s, 1));
            _bigSub.style.opacity = Mathf.Clamp01((_titleT - 0.25f) / 0.25f);
            if (left <= 0) { _titleDur = 0; Show(_titles, false); }
        }

        public void BossIntro(string name, string hint)
        {
            DropNotes(); Banner(name, hint, 4f, Palette.Hex(0xFF8AD0)); _titleDur = 3.9f;   // the entrance belongs to the boss: no old messages, and its name stays until it attacks
            Flash(Palette.Hex(0xFF6AD5), 0.35f);
            _hud.style.display = DisplayStyle.Flex;
        }

        public void Flash(Color c, float a)
        {
            var settings = Services.Save.settings;
            if (settings.reducedFlashing) a *= 0.3f;
            _flashC = c; _flashA = Mathf.Max(_flashA, a);
        }

        // ------------------------------------------------------------------ notes

        sealed class Note { public string Title, Sub, Icon; public Color C; public VisualElement El; public float T, Due; }
        readonly List<Note> _notes = new List<Note>(), _waiting = new List<Note>(); float _noteClock;   // the clock stands still while notes are held back

        /// <summary>Queue a note. They wait while a menu or banner is up, and slide in below the top bar. News that waited too long is old news and never shows; only the latest alert counts.</summary>
        public void Toast(string title, string sub, Color c, string icon = null)
        {
            bool alert = icon == "ui_siren"; if (alert) _waiting.RemoveAll(n => n.Icon == icon);
            if (_waiting.Count < 6 || icon != null) _waiting.Add(new Note { Title = title, Sub = sub, C = c, Icon = icon, Due = _noteClock + (alert ? 4.5f : icon != null ? 60 : 8) });
        }

        /// <summary>A new run starts clean: nothing left over from the last one ("Tanks are rolling in!" on a sandy beach).</summary>
        public void DropNotes() { _waiting.Clear(); foreach (var n in _notes) n.El.RemoveFromHierarchy(); _notes.Clear(); }

        void ShowNote(Note n)
        {
            var p = Row(); p.style.backgroundColor = Skin.A(Skin.Ink, 0.78f); Radius(p, 24); Border(p, Skin.A(n.C, 0.9f), 2.5f); p.style.paddingLeft = n.Icon != null ? 6 : 20; p.style.paddingRight = 20; p.style.paddingTop = 4; p.style.paddingBottom = 5; p.style.marginBottom = 5; p.style.maxWidth = PanelW * 0.9f;
            if (n.Icon != null) { var i = Icon(n.Icon, 46); i.style.marginRight = 8; p.Add(i); }
            var w = Box(); w.pickingMode = PickingMode.Ignore; w.style.flexShrink = 1; w.style.alignItems = n.Icon != null ? Align.FlexStart : Align.Center; p.Add(w);
            w.Add(new Big(n.Title, 21, n.C, TextAnchor.MiddleLeft, 0.12f)); if (!string.IsNullOrEmpty(n.Sub)) w.Add(Text(n.Sub, 14.5f, Color.white, n.Icon != null ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter));
            n.El = p; p.style.opacity = 0; _toasts.Add(p); _notes.Add(n);
        }

        float _noteTop = 10;   // where notes start on a screen without the in-game display

        void UpdateToasts(float dt)
        {
            bool hold = _modalOpen || _titleDur > 0 || Run.State == RunState.BossIntro; Show(_toasts, !hold); if (hold) return;
            float low = HudOn ? _mid.layout.yMax : _noteTop; if (float.IsNaN(low)) low = 90; if (HudOn && PanelW < 960 && _hunt.style.display == DisplayStyle.Flex) low += 68;   // below the hunt when both share a narrow screen
            _toasts.style.top = low + 8;
            int most = DeviceInfo.H * DeviceInfo.CssPerScreenPx < 500 ? 1 : 2;   // one at a time on a short landscape phone
            _noteClock += dt; _waiting.RemoveAll(n => n.Due < _noteClock); float Life = _waiting.Count > 1 ? 1.9f : 2.7f;   // a crowd moves faster
            while (_notes.Count < most && _waiting.Count > 0) { var n = _waiting[0]; _waiting.RemoveAt(0); ShowNote(n); }
            for (int i = _notes.Count - 1; i >= 0; i--)
            {
                var t = _notes[i]; t.T += dt; float s = t.T < 0.3f ? Mathf.LerpUnclamped(0.7f, 1, Tw.Back(t.T / 0.3f)) : 1;
                t.El.style.opacity = Mathf.Clamp01(Mathf.Min(t.T / 0.12f, (Life - t.T) / 0.35f)); t.El.style.scale = new Scale(new Vector3(s, s, 1)); if (t.T > Life) { t.El.RemoveFromHierarchy(); _notes.RemoveAt(i); }
            }
        }
    }
}
