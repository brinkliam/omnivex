using System;
using OMX.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static OMX.Game.UIKit;

namespace OMX.Game
{
    /// <summary>The home screen: your creature in the middle of its pond, one big green button, and everything that is waiting for you around it.</summary>
    public sealed partial class UIRoot
    {
        // ------------------------------------------------------------------ how the camera looks at the creature while no run is on

        public float ViewDistance { get; private set; } = 3.7f;
        public float ViewPitch { get; private set; } = 20;
        public float ViewSway { get; private set; } = 28;
        /// <summary>Where the creature stands in the picture: -1..1 from left to right and from bottom to top.</summary>
        public Vector2 ViewShift { get; private set; }
        void View(float distance, float pitch, float sway, float x = 0, float y = 0) { ViewDistance = distance; ViewPitch = pitch; ViewSway = sway; ViewShift = new Vector2(x, y); }

        int _pick = -1;            // the world on show
        bool _giftSeen, _eggNext;  // the daily gift pops up once per visit; an egg won in a run opens on the way home

        static readonly bool Web = Application.platform == RuntimePlatform.WebGLPlayer;

        public void ShowLair()
        {
            _hud.style.display = DisplayStyle.None; ClearPops(); HuntClear();
            var s = Services.Save; var now = DateTime.UtcNow;
            if (float.IsNaN(_safe.layout.width) || _safe.layout.width < 1) { ClearScreens(); _again = ShowLair; return; }   // the first layout calls back
            // on a phone held sideways the sign with the world's name needs the lower half: the creature moves up, so its whole face shows
            float squeeze = Wide && s.runs > 0 ? Mathf.Clamp01((690 - PanelH) / 130) : 0;
            Dress(s.skin, s.hat); View(Wide ? 3.9f + squeeze * 0.25f : 5.4f, 19, 30, 0, Wide ? 0.05f + squeeze * 0.17f : 0.12f);
            if (Player.Body.FormIndex != 0) Player.Body.SetForm(0);   // back from the dressing room
            bool between = Run.RunsSinceOpen > 0;   // no questions at the door
            if (between && FirstAds.AskAge(s, now)) { ShowAge(); return; }
            if (between && Services.Audience.AsksConsent && !s.settings.consentAsked) { ShowConsent(); return; }
            if (_eggNext) { _eggNext = false; if (s.eggs > 0) { ShowEggs(); return; } }
            DailyGoals.EnsureToday(s, now); Brood.Touch(s, now); bool gift = Daily.Claimable(s, now) || Brood.Pending(s, now) > 0;
            if (gift && !_giftSeen && s.runs > 0) { _giftSeen = true; ShowGift(); return; }

            Open("home", ShowLair); bool wide = Wide; var page = Page(); _noteTop = wide ? 126 : 210;
            var pet = Fill(Box()); page.Add(pet); pet.RegisterCallback<PointerDownEvent>(_ => Pet());   // poke the creature

            // the very first visit shows one thing to do. The rest arrives after the first and second run, when there is something to do with it
            bool first = s.runs == 0, early = s.runs < 2;

            // ---- your level
            var lv = At(Row(), 8, 6); lv.Add(LevelBadge(s.level, 62, out _)); var lc = Box(); lc.pickingMode = PickingMode.Ignore; lc.style.marginLeft = 4; lc.Add(new Big("LEVEL " + s.level, 19, Color.white, TextAnchor.MiddleLeft, 0.14f));
            var xb = Bar(Skin.Purple, 18, PlayerLevel.Progress(s)); xb.style.width = wide ? 128 : 84; lc.Add(xb); lc.Add(Shade(Text($"{s.xp} / {PlayerLevel.Need(s.level)} XP", 12, Color.white), 1)); lv.Add(lc); if (!first) { page.Add(lv); In(lv, 0, 0.8f, -30); }

            // ---- your money
            var purse = At(Row(), null, 8, 8); if (!first) purse.Add(Essence()); if (s.skinShards > 0) { var x = Shards(); x.style.marginLeft = 14; purse.Add(x); } if (s.eons > 0 || s.stage5Clears > 0) { var x = Pill("ui_eon", Money(s.eons)); x.style.marginLeft = 14; purse.Add(x); }
            var gear = IconBtn("ui_gear", () => ShowSettings(ShowLair), Palette.Hex(0x4A52C6), 52); gear.style.marginLeft = 12; purse.Add(gear); page.Add(purse); In(purse, 0.05f, 0.8f, -30);

            // ---- the name
            var logo = At(Box(), 0, wide ? 2 : 74, 0); logo.pickingMode = PickingMode.Ignore; logo.style.alignItems = Align.Center; logo.Add(Logo(wide ? Mathf.Min(92, (PanelW - 640) / 5.2f) : Mathf.Min(112, PanelW / 5.2f))); var line = Shade(Text("START AS NOTHING. EAT EVERYTHING.", wide ? 14 : 16, Color.white, TextAnchor.MiddleCenter)); line.style.letterSpacing = 1.5f; line.style.marginTop = -6; logo.Add(line); page.Add(logo);

            // ---- what is waiting
            int goals = 0; foreach (var g in s.goals) if (!g.claimed && g.progress >= g.target) goals++;
            int feats = Achievements.CountReady(s), buy = Lab.Affordable(s); string N(int n) => n > 0 ? n.ToString() : null;
            var me = new System.Collections.Generic.List<(string icon, string name, Action go, string badge)> { ("ui_palette", "STYLE", () => ShowStyle(), NewHat(s) ? "!" : null), ("ui_flask", "LAB", ShowLab, N(buy)), ("ui_book", "ALBUM", ShowAlbum, null) }; if (Services.Audience.Shop && !early) me.Add(("ui_bag", "SHOP", ShowShop, null));
            var todo = new System.Collections.Generic.List<(string icon, string name, Action go, string badge)> { ("ui_target", "GOALS", ShowGoals, N(goals)) }; if (!early) { todo.Add(("ui_calendar", "DAILY", ShowDaily, DailyChallenge.Completed(s, now) ? null : "!")); todo.Add(("ui_trophy", "FEATS", ShowAchievements, N(feats))); }
            if (gift) todo.Insert(0, ("ui_gift", "GIFT", ShowGift, "!")); if (s.stage5Clears > 0 || s.eons > 0) todo.Add(("ui_eon", "TRAITS", ShowTraits, null)); if (first) { me.Clear(); todo.Clear(); }
            int n = 0; Button lab = null;
            if (wide)
            {
                float top = 80, size = Mathf.Clamp((PanelH - top - 18) / Mathf.Max(4, todo.Count) / 1.17f, 60, 98);
                var l = At(Box(), 6, top); var r = At(Box(), null, top, 6); page.Add(l); page.Add(r); l.pickingMode = r.pickingMode = PickingMode.Ignore;
                foreach (var t in me) { var b = Tile(t.icon, t.name, t.go, size, t.badge); l.Add(b); In(b, 0.1f + 0.05f * n++, 0.3f, 0); if (t.name == "LAB") lab = b; }
                n = 0; foreach (var t in todo) { var b = Tile(t.icon, t.name, t.go, size, t.badge); r.Add(b); In(b, 0.1f + 0.05f * n++, 0.3f, 0); if (t.name == "GIFT") Loop(x => b.style.rotate = new Rotate(Mathf.Sin(x * 7) * 5 * Mathf.Clamp01(Mathf.Sin(x * 1.3f) * 3))); }
            }

            // ---- the big button
            var low = At(Box(), 0, null, 0, (Web ? 46 : 20) + (wide ? 0 : _devLine)); low.pickingMode = PickingMode.Ignore; low.style.alignItems = Align.Center; page.Add(low);
            if (!wide)
            {
                // yours in one row, what is waiting in the next: nothing jumps to another place when a gift turns up
                float size = Mathf.Min(112, (PanelW - 60) / 4 - 10);
                foreach (var list in new[] { me, todo })
                {
                    if (list.Count == 0) continue; var grid = Row(Justify.Center, true); grid.style.marginBottom = list == todo ? 10 : 0; low.Add(grid);
                    float s1 = Mathf.Min(size, (PanelW - 24) / list.Count - 8); foreach (var t in list) { var b = Tile(t.icon, t.name, t.go, s1, t.badge); grid.Add(b); In(b, 0.1f + 0.04f * n++, 0.3f, 0); if (t.name == "LAB") lab = b; }
                }
            }
            int far = Mathf.Max(1, s.bestStage); if (_pick < 0) _pick = Mathf.Clamp(s.startStage, 1, far); _pick = Mathf.Clamp(_pick, 1, Mathf.Min(Stages.Count, far + 1)); bool open = _pick <= far;
            var worlds = Worlds(s, open); low.Add(worlds); In(worlds, 0.2f); var go = Row(Justify.Center); low.Add(go);
            if (!first) { var egg = EggButton(s); go.Add(egg); In(egg, 0.3f, 0.3f); }
            var play = Tall(Btn(open ? "PLAY" : "LOCKED", () => { if (open) Hatch(); else Audio.Play("error", 0.8f); }, open ? Skin.Green : Skin.Grey, wide ? 43 : 41, open ? "ui_play" : "ui_lock", wide ? 260 : 220)); go.Add(play); In(play, 0.25f, 0.4f, 40, 0.45f);
            if (open) Tw.After(_screens, _fresh ? 0.8f : 0, () => Loop(x => { float k = 1 + 0.028f * Mathf.Sin(x * 3.4f); play.style.scale = new Scale(new Vector3(k, k, 1)); }));
            var boost = AdBtn(wide ? "BOOST START" : "BOOST", wide ? "+50% growth for 90 seconds" : "+50% growth", Placements.FeedingFrenzy, () => Services.Ads.ShowRewarded(Placements.FeedingFrenzy, _ => { Hatch(); Player.FrenzyTime = 90 * Run.Mods.FrenzyMul; Toast("FRENZY", "+50% growth for 90 seconds", Palette.Hex(0xFFC46A), "ui_flame"); }), wide ? 20 : 19, 0, open); go.Add(boost); In(boost, 0.35f, 0.3f);
            if (buy > 0 && s.runs > 0 && lab != null) Hint(page, lab, "Spend your Essence!", wide);
            if (Services.Purchases.IsTestStore || Services.Ads.IsTestMode) { var t = At(Shade(Text("Test build. Ads and shop are not real.", 11, Skin.Soft, TextAnchor.MiddleLeft), 1), 12, null, null, 3 + _devLine); page.Add(t); }
        }

        void Hatch()
        {
            var s = Services.Save; int stage = Mathf.Clamp(_pick, 1, Mathf.Max(1, s.bestStage)); s.startStage = stage; Run.StartRun(stage, false);
        }

        /// <summary>Poke the creature: it snaps, giggles and blows bubbles.</summary>
        void Pet()
        {
            if (Time.unscaledTime < _petT) return; _petT = Time.unscaledTime + 0.22f; var p = Player.transform.position; float r = Player.Radius;
            Player.Body.Swallow(0.8f); Audio.Play("gulp", 0.8f, 1.15f); Haptics.Tap(); Fx.I.Bubbles(p + Vector3.up * r, 6, r * 0.3f, r); Fx.I.Stars(p + Vector3.up * r, Feel.Gold, 4, r, r * 5);
        }
        float _petT;

        // ------------------------------------------------------------------ pieces

        static readonly uint[] LogoColors = { 0xFFE23A, 0xFFAE2B, 0xFF6F5A, 0xFF5AB8, 0xB06BFF, 0x4FB6FF };

        /// <summary>OMNIVEX in fat sticker letters. The O is a mouth.</summary>
        VisualElement Logo(float size)
        {
            var row = Row(Justify.Center); var all = new System.Collections.Generic.List<VisualElement>(); var o = Icon("ui_bite", size * 0.95f); o.style.marginRight = -size * 0.02f; row.Add(o); all.Add(o);
            for (int i = 0; i < 6; i++) { var l = new Big("MNIVEX"[i].ToString(), size, Palette.Hex(LogoColors[i]), TextAnchor.MiddleCenter, 0.2f); l.style.marginLeft = -size * 0.075f; l.style.marginRight = -size * 0.075f; row.Add(l); all.Add(l); }
            float[] tilt = { -8, 5, -4, 3, -5, 4, 7 }; float born = _fresh ? Time.unscaledTime : -9;
            Loop(t =>
            {
                for (int i = 0; i < all.Count; i++)
                {
                    float u = Mathf.Clamp01((t - born - 0.07f * i) / 0.45f), drop = u < 1 ? (1 - Tw.Bounce(u)) * -size * 2.2f : 0; all[i].style.translate = new Translate(0, drop + Mathf.Sin(t * 2.3f + i * 0.7f) * size * 0.035f);
                    all[i].style.rotate = new Rotate(tilt[i] + Mathf.Sin(t * 1.6f + i) * 1.5f); if (i == 0) { float b = 1 + 0.10f * Mathf.Max(0, Mathf.Sin(t * 5.2f)) * Mathf.Clamp01(Mathf.Sin(t * 0.9f) * 4); all[i].style.scale = new Scale(new Vector3(b, 2 - b, 1)); }
                }
            });
            return row;
        }

        /// <summary>Which world to start in, with the next one to unlock always in sight. Ascension sits beside it once it exists.</summary>
        VisualElement Worlds(SaveData s, bool open)
        {
            var both = Row(Justify.Center, true); both.style.marginBottom = 2; if (s.runs == 0) return both;   // a first run needs no choices
            void Turn(int by) { int most = Mathf.Min(Stages.Count, Mathf.Max(1, s.bestStage) + 1); _pick = (_pick - 1 + by + most) % most + 1; if (_pick <= s.bestStage) { s.startStage = _pick; Services.Persist(); } ShowLair(); }
            var row = Row(Justify.Center); row.Add(IconBtn("ui_back", () => Turn(-1), Skin.Blue, 46, "swish")); var card = Row(); card.style.backgroundColor = Skin.A(Skin.Ink, 0.66f); Radius(card, 22); card.style.height = 58; card.style.minWidth = 222; card.style.paddingRight = 16; card.style.paddingLeft = 4;
            var pic = Icon("w_" + WorldIcon[_pick], 68); pic.style.marginTop = -8; pic.style.marginRight = 6; if (!open) pic.style.unityBackgroundImageTintColor = Palette.Hex(0x2A2C66); card.Add(pic); var w = Box(); w.pickingMode = PickingMode.Ignore; w.Add(new Big(Stages.Name(_pick).ToUpperInvariant(), 22, open ? Color.white : Skin.Dim, TextAnchor.MiddleLeft, 0.13f));
            w.Add(Text(open ? "World " + _pick + " of " + Stages.Count : "Beat " + Stages.Bosses[_pick - 1] + " to get here", 12.5f, open ? Skin.Soft : Skin.Yellow)); card.Add(w); row.Add(card); row.Add(IconBtn("ui_next", () => Turn(1), Skin.Blue, 46, "swish")); both.Add(row);
            if (s.ascensionUnlocked > 0)
            {
                void Set(int to) { Rebirth.SetLevel(s, to); Services.Persist(); ShowLair(); } var a = Row(); a.style.marginLeft = 10;
                a.Add(IconBtn("ui_minus", () => Set(s.ascension - 1), Skin.Purple, 40, "swish")); a.Add(Pill("ui_eon", s.ascension == 0 ? "ASCENSION OFF" : "ASCENSION " + s.ascension, 18)); a.Add(IconBtn("ui_plus", () => Set(s.ascension + 1), Skin.Purple, 40, "swish")); both.Add(a);
            }
            return both;
        }
        static readonly string[] WorldIcon = { "", "pond", "town", "city", "planet", "space" };

        VisualElement EggButton(SaveData s)
        {
            var b = Bare(ShowEggs); b.style.width = 92; b.style.height = 92; b.style.marginRight = 10; bool some = s.eggs > 0; if (some) Rays(b, 150, Skin.A(Skin.Yellow, 0.75f), 30); var e = Icon("ui_egg", 88); e.pickingMode = PickingMode.Ignore; b.Add(e); if (!some) e.style.opacity = 0.75f;
            if (some) { b.Add(Badge(s.eggs.ToString(), 28, -2, 4)); Loop(t => { float hop = Mathf.Max(0, Mathf.Sin(t * 6)) * Mathf.Clamp01(Mathf.Sin(t * 1.5f) * 3); e.style.translate = new Translate(0, -14 * hop); e.style.rotate = new Rotate(Mathf.Sin(t * 12) * 7 * hop); }); } return b;
        }

        /// <summary>A yellow bubble next to a tile, bobbing until it is followed.</summary>
        void Hint(VisualElement page, VisualElement at, string text, bool right)
        {
            var b = Row(); b.style.position = Position.Absolute; b.style.backgroundColor = Skin.Yellow; Radius(b, 14); Border(b, Skin.Ink, 3); b.style.paddingLeft = 11; b.style.paddingRight = 11; b.style.height = 32; b.Add(Text(text, 14.5f, Skin.Ink)); b.style.opacity = 0; page.Add(b);
            Loop(t => { if (at.panel == null) return; var q = page.WorldToLocal(at.worldBound.center); float bob = Mathf.Abs(Mathf.Sin(t * 3)) * 6; b.style.left = right ? at.worldBound.width / Mathf.Max(0.01f, page.worldTransform.lossyScale.x) + 12 + bob : Mathf.Clamp(q.x - b.layout.width * 0.5f, 4, PanelW - b.layout.width - 4); b.style.top = right ? q.y - 26 : q.y - at.layout.height * 0.5f - 34 - bob; b.style.opacity = 1; });
        }

        // ------------------------------------------------------------------ daily gift and the brood

        void ShowGift()
        {
            Open("gift", ShowGift); var s = Services.Save; var now = DateTime.UtcNow; var p = Panel(18); p.style.width = Mathf.Min(560, PanelW - 20); p.style.alignItems = Align.Center; bool due = Daily.Claimable(s, now); int brood = Brood.Pending(s, now);
            var no = IconBtn("ui_close", Closes(ShowLair), Skin.Red, 46, "back"); no.style.position = Position.Absolute; no.style.right = 8; no.style.top = 6; var pic = Box(); pic.pickingMode = PickingMode.Ignore; pic.style.height = Wide ? 118 : 150; pic.style.width = 200; pic.style.alignItems = Align.Center; pic.style.justifyContent = Justify.Center; pic.style.marginTop = Wide ? -52 : -40; Rays(pic, 330, Skin.A(Skin.Yellow, 0.6f)); var g = Icon("ui_gift", Wide ? 130 : 150); pic.Add(g); p.Add(pic); Loop(t => g.style.rotate = new Rotate(Mathf.Sin(t * 8) * 6 * Mathf.Clamp01(Mathf.Sin(t * 1.6f) * 3)));
            void Paid(int n) { Audio.Play("coins", 1f); Haptics.Bump(); Services.Persist(); _giftSeen = true; ShowLair(); Toast("+" + n.ToString("N0") + " ESSENCE", null, Skin.Yellow, "ui_essence"); }
            if (due)
            {
                int day = s.lastDailyUtc == now.AddDays(-1).ToString("yyyy-MM-dd") ? s.dailyStreak + 1 : 0, amount = Payout.DailyGift(day); p.Add(new Big("DAY " + (day + 1) + " GIFT", 38, Skin.Yellow)); var week = Row(Justify.Center); week.style.marginTop = 4; p.Add(week); int first = Mathf.Max(0, day - 6);
                for (int i = 0; i < 7; i++)
                {
                    int d = first + i; bool now1 = d == day, got = d < day; var c = Box(); c.style.width = Mathf.Min(66, (PanelW - 90) / 7); c.style.height = 82; c.style.marginRight = 4; c.style.alignItems = Align.Center; c.style.justifyContent = Justify.Center; c.style.backgroundColor = now1 ? Skin.Yellow : Skin.A(Skin.Ink, got ? 0.25f : 0.5f); Radius(c, 14); if (now1) Border(c, Color.white, 3);
                    c.Add(Text("Day " + (d + 1), 11.5f, now1 ? Skin.Ink : Skin.Soft, TextAnchor.MiddleCenter)); c.Add(Icon(got ? "ui_check" : "ui_essence", 32)); c.Add(Text(Payout.DailyGift(d).ToString(), 15, now1 ? Skin.Ink : Color.white, TextAnchor.MiddleCenter)); week.Add(c); In(c, 0.1f + 0.05f * i, 0.4f, 0, 0.25f);
                }
                p.Add(Text("Come back tomorrow for a bigger one.", 14, Skin.Soft, TextAnchor.MiddleCenter)); var r = Row(Justify.Center, true); r.style.marginTop = 6; p.Add(r);
                r.Add(Btn("TAKE " + amount, () => Paid(Daily.Claim(s, now)), Skin.Green, 26, "ui_essence", 0, null)); r.Add(AdBtn("TAKE " + amount * 2, "Watch a video", Placements.DailyBoost, () => Services.Ads.ShowRewarded(Placements.DailyBoost, _ => { int got = Daily.Claim(s, now); s.essence += got; Paid(got * 2); }), 23));
            }
            if (brood > 0)
            {
                var l = Line("ui_egg_bottom", "YOUR BROOD WAS BUSY", "Essence gathered while you were away", Color.white, out _, 50); l.style.alignSelf = Align.Stretch; l.style.marginTop = 8; p.Add(l); var r = Row(); l.Add(r);
                r.Add(Btn("+" + brood, () => Paid(Brood.Collect(s, now)), Skin.Green, 21, "ui_essence", 0, null)); if (!due) r.Add(AdBtn("+" + brood * 2, null, Placements.DailyBoost, () => Services.Ads.ShowRewarded(Placements.DailyBoost, _ => Paid(Brood.Collect(s, now, 2f))), 21));
            }
            if (!due && brood <= 0) { p.Add(new Big("ALL COLLECTED", 34, Color.white)); p.Add(Text("The next gift comes at midnight (UTC).", 16, Skin.Soft, TextAnchor.MiddleCenter)); p.Add(Btn("OK", ShowLair, Skin.Green, 24, null, 160)); }
            p.Add(no); Backdrop(0.55f).Add(p); In(p, 0, 0.6f, 40, 0.4f); if (_fresh) { Audio.Play("sting", 0.4f, 1.3f); }
        }
    }
}
