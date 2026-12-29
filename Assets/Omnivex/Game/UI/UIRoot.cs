using System.Collections.Generic;
using OMX.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static OMX.Game.UIKit;

namespace OMX.Game
{
    /// <summary>
    /// All interface, built in code with UI Toolkit. Layers, bottom to top: things that pop out of the world, the in-game display,
    /// banners, notes, menus, flash, ads. The panel scales so the screen's short side is a fixed number of units, inside the safe area.
    /// </summary>
    public sealed partial class UIRoot : MonoBehaviour
    {
        public RunController Run; public ServicesHub Services; public PlayerCreature Player; public Matriarch Boss;
        public CameraRig Rig; public AudioDirector Audio; public Ecosystem Eco;
        UIDocument _doc;
        PanelSettings _ps;
        VisualElement _root, _safe, _hud, _pops, _screens, _titles, _toasts, _flash, _adLayer;
        float _flashA; Color _flashC;
        bool _photo, _modalOpen, _awake = true;
        int _uiShort;

        /// <summary>Width and height of the usable area in interface units.</summary>
        float PanelW => _safe != null && _safe.layout.width > 1 ? _safe.layout.width : 1200;
        float PanelH => _safe != null && _safe.layout.height > 1 ? _safe.layout.height : 540;
        bool Wide => PanelW > PanelH * 1.05f;

        /// <summary>Room the dev line takes at the bottom edge, so other small print can sit above it.</summary>
        float _devLine; Label _devLabel;

        /// <summary>A small always-on line listing the dev keys (only shown with ?dev=1). Empty takes it away again.</summary>
        public void SetDevHint(string text)
        {
            _devLabel?.RemoveFromHierarchy(); _devLabel = null; _devLine = string.IsNullOrEmpty(text) ? 0 : 18; if (_devLine <= 0) return;
            var l = _devLabel = Text(text, 11, Palette.Warning, TextAnchor.MiddleCenter);
            l.style.position = Position.Absolute; l.style.left = 0; l.style.right = 0; l.style.bottom = 0; l.style.backgroundColor = new Color(0, 0, 0, 0.45f);
            _safe.Add(l);
        }

        public void Init()
        {
            _doc = gameObject.AddComponent<UIDocument>();
            _ps = Resources.Load<PanelSettings>("UI/OMX_PanelSettings");
            if (_ps == null) { _ps = ScriptableObject.CreateInstance<PanelSettings>(); Debug.LogWarning("[OMX] PanelSettings missing; run Omnivex > Setup Project"); }
            _ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            _ps.referenceResolution = new Vector2Int(720, 720);
            _doc.panelSettings = _ps;
            UIKit.Audio = Audio; Tw.Clear();
            _root = _doc.rootVisualElement;
            _root.style.flexGrow = 1;
            _safe = Fill(Box()); _root.Add(_safe); _safe.pickingMode = PickingMode.Ignore;

            float began = Time.realtimeSinceStartup;
            _pops = Fill(Box()); _pops.pickingMode = PickingMode.Ignore; _pops.style.overflow = Overflow.Hidden; _safe.Add(_pops);
            _hud = Fill(Box()); _hud.pickingMode = PickingMode.Ignore; _safe.Add(_hud);
            BuildHud(); float hud = Time.realtimeSinceStartup;
            BuildTitles(); Debug.Log($"[OMX] Menus: display {(hud - began) * 1000:0} ms, titles {(Time.realtimeSinceStartup - hud) * 1000:0} ms");
            _toasts = Box(); _toasts.style.position = Position.Absolute; _toasts.style.top = 96; _toasts.style.left = 0; _toasts.style.right = 0;
            _toasts.style.alignItems = Align.Center; _toasts.pickingMode = PickingMode.Ignore; _safe.Add(_toasts);
            _screens = Fill(Box()); _screens.pickingMode = PickingMode.Ignore; _safe.Add(_screens);   // menus sit above banners and notes
            _flash = Fill(Box()); _flash.pickingMode = PickingMode.Ignore; _root.Add(_flash);
            _adLayer = Fill(Box()); _adLayer.pickingMode = PickingMode.Ignore; _root.Add(_adLayer);

            InputRouter.I.BlockedByUi = BlocksPointer;
            InputRouter.I.OnPause += () => { if (_photo || _photoT < 0.05f) return; if (Run.State == RunState.Playing) Run.Pause(); else if (Run.State == RunState.Paused) Run.Resume(); };
            InputRouter.I.OnBack += GoBack;
            InputRouter.I.OnDash += () => Player.Dash();
            Services.MockAds.Presenter = ShowTestAd;
            Services.Ads.OnTimedOut += _ => { _abortTestAd?.Invoke(); Toast("AD UNAVAILABLE", "No reward this time", Skin.Soft); };
        }

        /// <summary>True if a screen position lands on an interactive UI element (so it shouldn't steer the creature).</summary>
        public bool BlocksPointer(Vector2 screenPos)
        {
            if (_root?.panel == null) return false;
            var p = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(screenPos.x, DeviceInfo.H - screenPos.y));
            var picked = _root.panel.Pick(p);
            if (picked == null || picked == _root || picked is Label) return false;
            for (var e = picked; e != null; e = e.parent) if (e == _root) return true;
            return false;
        }

        // ------------------------------------------------------------------ the in-game display

        VisualElement _plate, _face, _faceIcon, _dnaRing, _hpBar, _hpFill, _hpTrail, _heart, _hidden, _frenzy;
        VisualElement _mid, _growBox, _growFill, _record, _feastBox, _feastFill, _bossBox, _bossFill, _bossTrail, _bossIcon, _evoChip;
        VisualElement _right, _stars, _hunt, _huntFill, _huntIcon, _huntTick;
        VisualElement _dash, _dashPie, _stick, _knob, _rare;
        readonly VisualElement[] _star = new VisualElement[5];
        Big _tier, _hpText, _size, _bossName, _bossHint, _huntLine, _huntCount, _stickHint, _evoText;
        Label _growText, _zoneText, _frenzyText;
        // last values written: the interface is only touched when something changed
        int _cTier = -1, _cPending = -1, _cBio = -1, _cNext = -1, _cHp = -1, _cStars = -1, _cFrenzy = -1, _cBossKey = -1, _cHunt = -1;
        string _cZone, _cSize, _cRare = "k_gulper"; float _hpShown = 1, _bossShown = 1, _dashSize = -1, _dashWas = 1, _dnaSum = -1, _hintSeen, _growShown, _cRecord; int _growKey;
        public void ResetStickHint() => _hintSeen = 0;

        static VisualElement At(VisualElement v, float? l = null, float? t = null, float? r = null, float? b = null)
        {
            v.style.position = Position.Absolute; if (l.HasValue) v.style.left = l.Value; if (t.HasValue) v.style.top = t.Value; if (r.HasValue) v.style.right = r.Value; if (b.HasValue) v.style.bottom = b.Value; return v;
        }

        /// <summary>Everything that is only decoration lets touches through to the world.</summary>
        static void Quiet(VisualElement v) { if (v is Button || v.name == "tap") return; v.pickingMode = PickingMode.Ignore; foreach (var c in v.Children()) Quiet(c); }

        void BuildHud()
        {
            // ---- left: who you are and how you feel
            _plate = At(Box(true), 10, 8); _hud.Add(_plate);
            _face = Box(); _face.style.width = 84; _face.style.height = 84; _face.style.alignItems = Align.Center; _face.style.justifyContent = Justify.Center; _face.style.flexShrink = 0;
            _face.style.backgroundImage = new StyleBackground(Skin.Round(Palette.Hex(0x4A52C6)));
            _faceIcon = Icon("hero0", 66); _faceIcon.style.marginBottom = 5; _face.Add(_faceIcon);
            _dnaRing = Fill(new VisualElement()); _dnaRing.generateVisualContent += DrawDna; _face.Add(_dnaRing);
            _plate.Add(_face);
            var vit = Box(); vit.style.marginLeft = 4; vit.style.marginTop = 3; _plate.Add(vit);
            _tier = new Big("SPECK", 25, Color.white, TextAnchor.MiddleLeft); _tier.style.marginLeft = 6; vit.Add(_tier);
            var hpRow = Row(); hpRow.style.marginTop = 2; vit.Add(hpRow);
            _hpBar = Bar(Palette.Hex(0xFF3F5E), 27, out _hpFill, out _hpTrail); _hpBar.style.width = 178; _hpBar.style.marginLeft = 16; hpRow.Add(_hpBar);
            _hpText = new Big("30", 17, Color.white, TextAnchor.MiddleCenter, 0.14f); At(_hpText, 0, 2, 0, 0); _hpBar.Add(_hpText);
            _heart = At(Icon("ui_heart", 40), -2, -7); hpRow.Add(_heart);
            var chips = Row(); chips.style.marginTop = 5; chips.style.marginLeft = 6; vit.Add(chips);
            _hidden = State("ui_leaf", "HIDDEN", Palette.Hex(0x7CF08A), out _); chips.Add(_hidden);
            _frenzy = State("ui_flame", "FRENZY", Palette.Hex(0xFFC46A), out _frenzyText); chips.Add(_frenzy);

            // ---- middle: how big you are, the feast, or the boss
            _mid = At(Box(), null, 8); _mid.style.alignItems = Align.Center; _hud.Add(_mid);
            _size = new Big("0.20 mm", 36, Color.white); _size.style.marginTop = -4; _mid.Add(_size);
            _growBox = Bar(Skin.Teal, 23, out _growFill, out _); _growBox.style.alignSelf = Align.Stretch; _growBox.style.marginTop = -3; _mid.Add(_growBox);
            _growText = Shade(Text("", 13, Color.white, TextAnchor.MiddleCenter), 1); OneLine(_growText); At(_growText, 0, 0, 0, 1); _growBox.Add(_growText);
            var up = At(Icon("ui_star", 38), null, -9, -14); _growBox.Add(up);
            _record = At(Icon("ui_trophy", 28), 0, -5); _record.style.marginLeft = -14; _record.style.display = DisplayStyle.None; _growBox.Add(_record);   // your best run, as a mark on the bar
            _bossBox = Box(true); _bossBox.style.alignSelf = Align.Stretch; _bossBox.style.alignItems = Align.Center; _mid.Add(_bossBox);
            _bossIcon = Icon("boss1", 74); _bossIcon.style.marginRight = -14; _bossBox.Add(_bossIcon); var bw = Box(); bw.style.flexGrow = 1; _bossBox.Add(bw);
            _bossName = new Big("", 23, Palette.Hex(0xFFB8E8)); bw.Add(_bossName); var bb = Bar(Palette.Hex(0xE83AC8), 26, out _bossFill, out _bossTrail); bw.Add(bb); _bossIcon.BringToFront();
            _bossHint = new Big("", 17, Skin.Yellow); _bossHint.style.marginTop = 1; bw.Add(_bossHint);
            var fr = Box(); fr.style.alignSelf = Align.Stretch; fr.style.marginTop = 6; fr.style.marginLeft = 26; fr.style.marginRight = 26; _feastBox = fr; _mid.Add(fr);
            fr.Add(Bar(Skin.Yellow, 14, out _feastFill, out _)); fr.Add(At(Icon("ui_flame", 30), -17, -10));
            // a power that is waiting: it opens by itself in a quiet moment, or right now for whoever taps it
            _evoChip = Btn("EVOLVE!", () => Run.EvolveNow(), Skin.Green, 18); _evoChip.style.marginTop = 4; _evoText = _evoChip.Q<Big>("say"); _mid.Add(_evoChip);

            // ---- right: buttons, how loudly the town is shouting
            _right = At(Box(), null, 6, 8); _right.style.alignItems = Align.FlexEnd; _hud.Add(_right);
            var tr = Row(); tr.Add(IconBtn("ui_camera", () => TogglePhoto(true), Palette.Hex(0x4A52C6), 50)); tr.Add(IconBtn("ui_pause", () => Run.Pause(), Skin.Blue, 56)); _right.Add(tr);
            _stars = Row(); _stars.style.marginTop = 2; _stars.style.marginRight = 4; for (int i = 0; i < 5; i++) { _star[i] = Icon("ui_star_off", 27); _stars.Add(_star[i]); } _right.Add(_stars);
            _zoneText = OneLine(Shade(Text("", 14, Color.white, TextAnchor.MiddleRight))); _zoneText.style.maxWidth = 240; _zoneText.style.marginRight = 6; _right.Add(_zoneText);

            // ---- the order of the moment
            _hunt = At(Row(), 10, 112); _hunt.style.backgroundColor = Skin.A(Skin.Ink, 0.62f); Radius(_hunt, 20); _hunt.style.paddingRight = 14; _hunt.style.paddingLeft = 4; _hunt.style.height = 62; _hud.Add(_hunt);
            _huntIcon = Icon("ui_target", 56); _huntIcon.style.marginRight = 6; _hunt.Add(_huntIcon); var hw = Box(); hw.style.minWidth = 138; _hunt.Add(hw);
            _huntLine = new Big("", 19, Color.white, TextAnchor.MiddleLeft, 0.13f); hw.Add(_huntLine); var hb = Bar(Skin.Green, 19, out _huntFill, out _); hb.style.marginTop = 1; hw.Add(hb); _huntCount = new Big("", 14, Color.white, TextAnchor.MiddleCenter, 0.13f); At(_huntCount, 0, 0, 0, 0); hb.Add(_huntCount);
            _huntTick = At(Icon("ui_check", 48), 8, 8); _hunt.Add(_huntTick); _hunt.style.display = DisplayStyle.None;

            // ---- dash, thumbstick, arrow to rare prey
            _dash = At(Box(), null, null, 22, 22); _dash.name = "tap"; _dash.style.alignItems = Align.Center; _dash.style.justifyContent = Justify.Center; _dash.style.backgroundImage = new StyleBackground(Skin.Round(Skin.Orange));
            var di = Icon("ui_dash", 60); di.name = "icon"; di.style.marginBottom = 6; _dash.Add(di); _dashPie = Fill(new VisualElement { pickingMode = PickingMode.Ignore }); _dashPie.generateVisualContent += DrawDash; _dash.Add(_dashPie);
            _dash.RegisterCallback<PointerDownEvent>(e => { InputRouter.I.RequestDash(); Bump(_dash, 0.88f); e.StopPropagation(); }); _hud.Add(_dash);
            _stick = At(Box()); _stick.style.backgroundImage = new StyleBackground(Skin.Dish); _hud.Add(_stick);
            _knob = At(Box()); _knob.style.backgroundImage = new StyleBackground(Skin.Round(Skin.Teal)); _hud.Add(_knob);
            _stickHint = new Big("DRAG TO SWIM", 24, Color.white); At(_stickHint); _stickHint.style.width = 220; _hud.Add(_stickHint);
            _rare = At(Box()); _rare.style.width = 64; _rare.style.height = 64; _rare.style.alignItems = Align.Center; _rare.style.justifyContent = Justify.Center; var ptr = Icon("ui_pointer", 40); ptr.name = "ptr"; _rare.Add(ptr); var ri = At(Icon("k_gulper", 40), 12, 12); ri.name = "who"; _rare.Add(ri); _hud.Add(_rare);
            foreach (var c in _hud.Children()) Quiet(c); _dash.pickingMode = PickingMode.Position;
            BuildChain();
            _hud.style.display = DisplayStyle.None;
        }

        static VisualElement State(string icon, string text, Color c, out Label say)
        {
            var v = Row(); v.style.backgroundColor = Skin.A(Skin.Ink, 0.62f); Radius(v, 12); v.style.height = 24; v.style.paddingRight = 9; v.style.marginRight = 6; v.Add(Icon(icon, 26)); say = Text(text, 13, c); say.style.whiteSpace = WhiteSpace.NoWrap; v.Add(say); v.style.display = DisplayStyle.None; return v;
        }

        /// <summary>A quick squash that springs back.</summary>
        void Bump(VisualElement v, float to = 1.2f, float dur = 0.22f) { Tw.Stop(v); Tw.Run(v, 0, dur, u => { float s = Mathf.LerpUnclamped(to, 1, Tw.Back(u)); v.style.scale = new Scale(new Vector3(s, s, 1)); }); }

        /// <summary>Your diet as a coloured ring around your portrait.</summary>
        void DrawDna(MeshGenerationContext ctx)
        {
            var g = Player != null ? Player.Genome : null; if (g == null) return; float sum = 0; foreach (var a in g.Affinity) sum += a; if (sum <= 0) return;
            var r = _dnaRing.contentRect; var c = r.center; float rad = r.width * 0.5f - 2.5f, at = -90; var p = ctx.painter2D; p.lineWidth = 5; p.lineCap = LineCap.Butt;
            for (int i = 0; i < 7; i++) { float w = 360 * g.Affinity[i] / sum; if (w < 1) { at += w; continue; } p.strokeColor = Palette.Of((Dna)i); p.BeginPath(); p.Arc(c, rad, at, Mathf.Min(at + w, 269.9f)); p.Stroke(); at += w; }
        }

        /// <summary>The dark slice over the dash button that shrinks as the dash comes back.</summary>
        void DrawDash(MeshGenerationContext ctx)
        {
            float left = 1 - Mathf.Clamp01(_dashWas); if (left <= 0.01f) return; var r = _dashPie.contentRect; var c = r.center; var p = ctx.painter2D; p.fillColor = Skin.A(Skin.Ink, 0.62f); p.BeginPath(); p.MoveTo(c); p.Arc(c, r.width * 0.46f, 270 - 360 * left, 270); p.ClosePath(); p.Fill();
        }

        float _arrowSide = 1;

        public void ShowHud(bool on = true)
        {
            ClearScreens();
            _hud.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (!on) ClearPops();
        }
        bool HudOn => _hud.style.display != DisplayStyle.None;

        static void Show(VisualElement v, bool on) { var d = on ? DisplayStyle.Flex : DisplayStyle.None; if (v.style.display != d) v.style.display = d; }

        void Update()
        {
            if (_root == null) return;
            float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime); DeviceInfo.FullscreenButton(_screen == "home");
            // while you play the screen stays bright; on the home screen, the pause card and the results the phone may go to sleep as usual
            bool busy = Run.State != RunState.Lair && Run.State != RunState.Paused && Run.State != RunState.Results; if (busy != _awake) { _awake = busy; Screen.sleepTimeout = busy ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting; }
            // scale by real screen size: phones get a compact canvas, tablets scale with their size (DeviceInfo.UiShortSide)
            _ps.match = DeviceInfo.W >= DeviceInfo.H ? 1 : 0;
            int ui = DeviceInfo.UiShortSide;
            if (ui != _uiShort) { _uiShort = ui; _ps.referenceResolution = new Vector2Int(ui, ui); }
            var sa = DeviceInfo.SafeArea;
            float k = _root.layout.height > 0 ? _root.layout.height / DeviceInfo.H : 1;
            float insL = sa.xMin * k, insR = (DeviceInfo.W - sa.xMax) * k, insT = (DeviceInfo.H - sa.yMax) * k, insB = sa.yMin * k;
            _safe.style.left = insL; _safe.style.right = insR; _safe.style.top = insT; _safe.style.bottom = insB;
            // menus reach the screen edges (so backdrops cover the camera cutout too) but keep their content inside the safe area
            _screens.style.left = -insL; _screens.style.right = -insR; _screens.style.top = -insT; _screens.style.bottom = -insB;
            _screens.style.paddingLeft = insL; _screens.style.paddingRight = insR; _screens.style.paddingTop = insT; _screens.style.paddingBottom = insB;

            Tw.Tick(dt); Pulse(); TickTitles(dt); UpdateToasts(dt);
            _flashA = Mathf.MoveTowards(_flashA, 0, dt * 1.6f);
            _flash.style.backgroundColor = new Color(_flashC.r, _flashC.g, _flashC.b, _flashA);
            _photoT += dt;
            if (!_photo && _savedPhoto) { _savedPhoto = false; Toast("PHOTO SAVED", "In the game's data folder", Skin.Teal, "ui_camera"); }
            if (_photo && _photoT > 0.35f && (UnityEngine.InputSystem.Mouse.current?.leftButton.wasPressedThisFrame == true || UnityEngine.InputSystem.Touchscreen.current?.primaryTouch.press.wasPressedThisFrame == true || UnityEngine.InputSystem.Keyboard.current?.anyKey.wasPressedThisFrame == true)) TogglePhoto(false);

            if (!HudOn || Player.Genome == null) return;
            UpdateHud(dt); UpdateControls(); UpdatePops(dt); UpdateChain(dt);
        }

        void UpdateHud(float dt)
        {
            var g = Player.Genome;
            // the size and growth bar move under the portrait and buttons when the screen is too narrow for one line
            bool one = PanelW >= 960; float midW = one ? Mathf.Clamp(PanelW - 660, 300, 460) : Mathf.Clamp(PanelW * 0.72f, 260, 460);
            _mid.style.width = midW; _mid.style.left = (PanelW - midW) * 0.5f; _mid.style.top = one ? 6 : 96;
            float midLow = _mid.layout.yMax; if (float.IsNaN(midLow)) midLow = 100; _hunt.style.top = one ? 106 : midLow + 8;

            if (g.Tier != _cTier) { bool first = _cTier < 0; _cTier = g.Tier; _tier.Say = Genome.TierNames[g.Tier].ToUpperInvariant(); SetIcon(_faceIcon, "hero" + CreatureBody.FormFor(g.Tier)); if (!first) Bump(_face, 1.35f, 0.5f); }
            string size = Fmt.Size(Run.Stage, Player.Radius); if (size != _cSize) { _cSize = size; _size.Say = size; }
            float prev = g.PrevThreshold, next = g.NextThreshold, grow = Mathf.Clamp01((g.BiomassTotal - prev) / Mathf.Max(0.01f, next - prev));
            if (g.ThresholdsCrossed != _growKey) { if (g.ThresholdsCrossed > _growKey) Bump(_growBox, 1.12f, 0.4f); _growKey = g.ThresholdsCrossed; _growShown = 0; }
            _growShown = Mathf.Lerp(_growShown, grow, 1 - Mathf.Exp(-dt * 12)); _growFill.style.width = Length.Percent(Mathf.Max(_growShown, 0.04f) * 100);
            float best = Run.Record; bool near = best > prev && best < next; Show(_record, near); if (near && best != _cRecord) { _cRecord = best; _record.style.left = Length.Percent(Mathf.Clamp((best - prev) / (next - prev), 0.03f, 0.9f) * 100); }
            int bio = Fmt.Points(g.BiomassTotal), nx = Fmt.Points(next); if (bio != _cBio || nx != _cNext) { _cBio = bio; _cNext = nx; _growText.text = $"{bio:N0} / {nx:N0}"; }
            if (g.PendingEvolutions != _cPending) { _cPending = g.PendingEvolutions; _evoText.Say = g.PendingEvolutions > 1 ? "EVOLVE x" + (g.PendingEvolutions > 9 ? "9+" : g.PendingEvolutions.ToString()) : "EVOLVE!"; }
            Show(_evoChip, _cPending > 0 && Run.State != RunState.BossIntro);   // the boss's name stands there while it walks in
            if (_cPending > 0) { float s = 1 + 0.05f * Mathf.Sin(Time.unscaledTime * 7); _evoChip.style.scale = new Scale(new Vector3(s, s, 1)); }

            // health, with the part you just lost lingering for a moment
            float hp = Mathf.Clamp01(Player.Health / Player.MaxHealth); if (hp >= _hpShown) _hpShown = hp; else _hpShown = Mathf.MoveTowards(_hpShown, hp, dt * 0.45f);
            _hpFill.style.width = Length.Percent(hp * 100); _hpTrail.style.width = Length.Percent(_hpShown * 100);
            int now = Mathf.CeilToInt(Player.Health); if (now != _cHp) { if (now < _cHp) Bump(_heart, 1.4f); _cHp = now; _hpText.Say = now.ToString(); }
            if (hp < 0.3f && hp > 0) { float b = 1 + 0.16f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6)); _heart.style.scale = new Scale(new Vector3(b, b, 1)); }
            float sum = 0; foreach (var a in g.Affinity) sum += a; if (Mathf.Abs(sum - _dnaSum) > _dnaSum * 0.01f + 0.01f) { _dnaSum = sum; _dnaRing.MarkDirtyRepaint(); }
            Show(_hidden, Player.Hidden); Show(_frenzy, Player.FrenzyTime > 0);
            int frenzy = Mathf.CeilToInt(Player.FrenzyTime); if (frenzy != _cFrenzy) { _cFrenzy = frenzy; _frenzyText.text = $"FRENZY {frenzy}s"; }

            // the feast meter
            var m = Feel.I != null ? Feel.I.Meter : null; if (m != null) { _feastFill.style.width = Length.Percent(Mathf.Max(0.02f, m.Shown) * 100); if (m.Feasting) { float s = 1.06f + 0.04f * Mathf.Sin(Time.unscaledTime * 12); _feastBox.style.scale = new Scale(new Vector3(s, s * 1.35f, 1)); } else _feastBox.style.scale = new Scale(Vector3.one); }

            // the boss takes the place of the growth bar
            var boss = Run.ActiveBoss; bool fight = boss.Active; Show(_bossBox, fight); Show(_growBox, !fight); Show(_size, !fight);
            if (fight)
            {
                int key = (boss.Exposed ? 2 : 0) + (boss.Phase == 2 ? 1 : 0) + Run.Stage * 10;
                if (key != _cBossKey) { if (_cBossKey / 10 != Run.Stage) { SetIcon(_bossIcon, "boss" + Run.Stage); _bossShown = 1; Enter(_bossBox, _bossBox, 0, 0.6f, -30, 0.5f); } _cBossKey = key; _bossName.Say = boss.Title; _bossHint.Say = boss.Exposed ? "BITE NOW!" : boss.Phase == 2 ? "FURIOUS! DASH TO BITE" : "DASH INTO IT TO BITE"; _bossHint.Tint = boss.Exposed ? Palette.Hex(0x7CFF8A) : boss.Phase == 2 ? Palette.Hex(0xFF9A7A) : Skin.Yellow; Bump(_bossHint, 1.3f, 0.3f); }
                float b = Mathf.Clamp01(boss.Hp / boss.MaxHp); if (b < _bossShown - 0.004f) _bossShown = Mathf.MoveTowards(_bossShown, b, dt * 0.22f); else _bossShown = b; _bossFill.style.width = Length.Percent(b * 100); _bossTrail.style.width = Length.Percent(_bossShown * 100);
            }
            else _cBossKey = -1;

            // towns: how alarmed they are, and where you are
            bool town = Run.Stage >= 2; Show(_stars, town); Show(_zoneText, town && (one || !fight));   // upright, the boss's picture stands where the name of the place would be
            if (town)
            {
                int stars = Run.Military.Stars; if (stars != _cStars) { for (int i = 0; i < 5; i++) { SetIcon(_star[i], i < stars ? "ui_alert" : "ui_star_off"); if (i < stars && i >= _cStars) Bump(_star[i], 1.9f, 0.45f); } _cStars = stars; }
                _stars.style.opacity = stars > 0 && Run.Military.Quiet > 10 ? 0.55f + 0.35f * Mathf.Sin(Time.unscaledTime * 5) : 1;
                var zone = Run.Town.ZoneName(Player.transform.position); if (!ReferenceEquals(zone, _cZone)) { _cZone = zone; _zoneText.text = zone; }
            }
            else _cStars = -1;

            var h = Feel.I != null ? Feel.I.Hunt : null; if (h != null && h.Have != _cHunt) { if (h.Have > _cHunt) Bump(_huntIcon, 1.25f); _cHunt = h.Have; _huntCount.Say = Mathf.Min(h.Have, h.Need) + " / " + h.Need; _huntFill.style.width = Length.Percent(Mathf.Max(0.03f, h.Progress) * 100); }
        }

        void UpdateControls()
        {
            var ir = InputRouter.I; if (_root.panel == null) return;
            bool active = ir.StickActive; float pk = _root.layout.height > 0 ? _root.layout.height / DeviceInfo.H : 1, rad = ir.StickRadius * pk, knob = rad * 0.46f;
            // the dash button matches the stick's physical size (a little smaller), so neither dwarfs the other
            float ds = Mathf.Round(rad * 1.7f); if (Mathf.Abs(ds - _dashSize) > 0.5f) { _dashSize = ds; _dash.style.width = ds; _dash.style.height = ds; var di = _dash.Q("icon"); di.style.width = ds * 0.56f; di.style.height = ds * 0.56f; }
            float ready = Player.DashCooldown01; if (Mathf.Abs(ready - _dashWas) > 0.004f) { if (ready >= 1 && _dashWas < 1) Bump(_dash, 1.18f, 0.35f); _dashWas = ready; _dashPie.MarkDirtyRepaint(); }
            var o = ToPanel(active ? ir.StickOrigin : ir.FixedCenter);
            // the knob follows the finger, travelling up to three quarters of the ring so it always stays visible inside it
            var kp = active ? ToPanel(ir.StickOrigin + Vector2.ClampMagnitude(ir.StickPos - ir.StickOrigin, ir.StickRadius * 0.75f)) : o;
            _stick.style.width = rad * 2; _stick.style.height = rad * 2; _knob.style.width = knob * 2; _knob.style.height = knob * 2;
            _stick.style.left = o.x - rad; _stick.style.top = o.y - rad; _knob.style.left = kp.x - knob; _knob.style.top = kp.y - knob;
            _stick.style.opacity = active ? 0.95f : 0.5f; _knob.style.opacity = active ? 1f : 0.62f;
            if (active || Player.Velocity.sqrMagnitude > 1f) _hintSeen += Time.unscaledDeltaTime;
            bool hint = _hintSeen < 1.5f; Show(_stickHint, hint);
            if (hint)
            {
                _stickHint.Say = Run.Stage >= 2 ? "DRAG TO MOVE" : "DRAG TO SWIM"; _stickHint.style.left = Mathf.Clamp(o.x - 110, 4, Mathf.Max(4, PanelW - 224)); _stickHint.style.top = Mathf.Max(8, o.y - rad - 34);
                if (!active) { float a = Time.unscaledTime * 2.2f; _knob.style.left = o.x - knob + Mathf.Sin(a) * rad * 0.45f; _knob.style.top = o.y - knob - Mathf.Abs(Mathf.Cos(a)) * rad * 0.2f; }   // the knob shows how
            }

            // an arrow at the edge: a boss you have run away from, rare prey (Stalk Eyes mutation), or something you have just grown big enough to swallow
            static bool Seen(Vector3 p) => p.z > 0 && p.x > 0 && p.x < DeviceInfo.W && p.y > 0 && p.y < DeviceInfo.H;
            bool free = Rig.Cam != null && Run.State == RunState.Playing;   // while a boss walks in, all eyes are on it
            var boss = Run.ActiveBoss; bool lead = free && boss.Active && boss.Hp > 0 && !Seen(Rig.Cam.WorldToScreenPoint(boss.Position));
            var rare = free && !lead && Player.Genome.Level("eyes") > 0 ? Eco.FindRare() : null; var lost = free && !lead && rare == null && Run.Stage == 1 ? Run.Arena.Calling : null; bool show = false;
            if (lead || rare != null || lost != null)
            {
                string who = lead ? "boss" + Run.Stage : rare != null ? "k_" + rare.Kind.Id : lost.Icon; if (who != _cRare) { _cRare = who; SetIcon(_rare.Q("who"), who); }
                var sp = Rig.Cam.WorldToScreenPoint(lead ? boss.Position : rare != null ? rare.Pos : lost.At);
                if (!Seen(sp))
                {
                    var c = new Vector2(DeviceInfo.W / 2f, DeviceInfo.H / 2f); var dir = (Vector2)sp - c; if (sp.z < 0) dir = -dir; dir = dir.normalized;
                    // it travels along a frame: under the bars, between the stick and the dash button, and beside the messages in the middle
                    float hw = PanelW * 0.5f, hh = PanelH * 0.5f, bars = _mid.layout.yMax; if (float.IsNaN(bars)) bars = 90; float up = hh - bars - 46, down = PanelH * (Wide ? 0.33f : 0.22f), side = Mathf.Min(hw - 52, PanelH * 0.62f);
                    float k = Mathf.Min(side / Mathf.Max(0.001f, Mathf.Abs(dir.x)), (dir.y > 0 ? up : down) / Mathf.Max(0.001f, Mathf.Abs(dir.y))); var pp = new Vector2(hw + dir.x * k, hh - dir.y * k);
                    if (Mathf.Abs(dir.x) > 0.06f) _arrowSide = dir.x < 0 ? -1 : 1; if (pp.y < bars + 130) pp.x = hw + _arrowSide * Mathf.Max(Mathf.Abs(pp.x - hw), Mathf.Min(side, 190));
                    _rare.style.left = pp.x - 32; _rare.style.top = pp.y - 32; show = true;
                    float a = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg; var ptr = _rare.Q("ptr"); ptr.style.rotate = new Rotate(a); ptr.style.translate = new Translate(dir.x * 34, -dir.y * 34);
                }
            }
            Show(_rare, show);
        }

        Vector2 ToPanel(Vector2 screen)
        {
            var p = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(screen.x, DeviceInfo.H - screen.y));
            return p - new Vector2(_safe.layout.x, _safe.layout.y);
        }

        // ------------------------------------------------------------------ photo mode

        float _photoT, _photoScale = 1;
        bool _savedPhoto;

        void TogglePhoto(bool on)
        {
            _photo = on;
            _photoT = 0;
            _safe.style.display = on ? DisplayStyle.None : DisplayStyle.Flex;
            if (on)
            {
                _photoScale = Time.timeScale;
                Time.timeScale = 0; Audio.Play("ding", 0.6f);
                if (Application.platform != RuntimePlatform.WebGLPlayer) StartCoroutine(CaptureNextFrame());
            }
            // the app may have been put away meanwhile (then the pause card waits underneath), or the picture was taken in the slow blink of a hard bite
            else if (Run.State != RunState.Paused) Time.timeScale = Run.State == RunState.Playing ? 1 : _photoScale;
        }

        System.Collections.IEnumerator CaptureNextFrame()
        {
            yield return null; yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(Application.persistentDataPath, $"omnivex_{System.DateTime.Now:yyyyMMdd_HHmmss}.png");
            ScreenCapture.CaptureScreenshot(path);
            Services.Analytics.Track("photo_capture");
            _savedPhoto = true;
        }
    }
}
