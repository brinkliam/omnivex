using System;
using System.Collections.Generic;
using OMX.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static OMX.Game.UIKit;
using Random = UnityEngine.Random;

namespace OMX.Game
{
    /// <summary>Things to collect: looks to wear, eggs to open, and the album of everything you have eaten.</summary>
    public sealed partial class UIRoot
    {
        // ------------------------------------------------------------------ the dressing room

        int _tab, _body; string _try; readonly HashSet<string> _newHats = new HashSet<string>();
        bool NewHat(SaveData s) { foreach (var h in _newHats) if (s.hats.Contains(h)) return true; return false; }

        /// <summary>Put a skin and a hat on the creature without saving anything.</summary>
        void Dress(string skin, string hat) { Player.Body.ApplySkin(Skins.Get(skin)); Player.Body.SetHat(string.IsNullOrEmpty(hat) ? null : "hat_" + hat); }

        void ShowStyle(int tab = -1)
        {
            var s = Services.Save; bool turned = tab >= 0 && tab != _tab; if (tab >= 0) _tab = tab; if (_screen != "style") { _try = null; _body = 0; if (NewHat(s)) _tab = 1; } if (turned) _try = null;
            Open("style", () => ShowStyle()); if (turned) _scrollAt = Vector2.zero; bool wide = Wide, hats = _tab == 1; _modalOpen = true;
            float w = wide ? Mathf.Clamp(PanelW * 0.56f, 420, 700) : PanelW - 12, h = wide ? PanelH - 12 : PanelH * 0.56f; View(wide ? 3.5f : 5.2f, 14, 75, wide ? -w / PanelW : 0, wide ? 0 : h / PanelH);
            foreach (var sk in Skins.All) if (sk.Product != null && Services.Entitlements.Has(sk.Product) && !s.skins.Contains(sk.Id)) s.skins.Add(sk.Id);
            Dress(!hats && _try != null ? _try : s.skin, hats && _try != null ? _try : s.hat);

            var page = Page(); var pet = Fill(Box()); page.Add(pet); pet.RegisterCallback<PointerDownEvent>(_ => Pet());
            var p = At(Panel(0), null, null, 6, 6); p.style.width = w; p.style.height = h; p.style.paddingLeft = 16; p.style.paddingRight = 16; p.style.paddingTop = 10; p.style.paddingBottom = 14; page.Add(p); In(p, 0, 0.9f, wide ? 0 : 80);
            var head = Row(Justify.SpaceBetween); head.style.flexShrink = 0; p.Add(head); var tabs = Row(); head.Add(tabs); int skinsGot = 0; foreach (var sk in Skins.All) if (s.skins.Contains(sk.Id)) skinsGot++;
            tabs.Add(Btn2("SKINS", skinsGot + " of " + Skins.All.Count, () => ShowStyle(0), hats ? Skin.Grey : Skin.Orange, 21, "ui_palette", 0, "swish")); tabs.Add(Btn2("HATS", s.hats.Count + " of " + Hats.All.Count, () => ShowStyle(1), hats ? Skin.Orange : Skin.Grey, 21, "h_top", 0, "swish"));
            var right = Row(); if (!hats && w > 500) right.Add(Shards()); var no = IconBtn("ui_close", Closes(ShowLair), Skin.Red, 50, "back"); no.style.marginRight = -4; right.Add(no); head.Add(right);
            var sv = Scroll(); sv.style.flexGrow = 1; sv.style.marginTop = 6; p.Add(sv); var grid = Row(Justify.FlexStart, true); sv.Add(grid); float cell = Mathf.Floor((w - 52) / Mathf.Max(4, Mathf.Floor((w - 52) / 100))) - 8;

            VisualElement Cell(string id, VisualElement pic, bool owned, bool worn, Color rim)
            {
                var b = Bare(() => { _try = id; if (owned) { if (hats) s.hat = id; else s.skin = id; _newHats.Remove(id); Services.Persist(); Player.Body.Swallow(0.6f); Audio.Play("pick", 0.7f); } ShowStyle(); }, owned ? null : "tap"); bool shown = _try != null ? _try == id : worn;
                b.style.width = cell; b.style.height = cell; b.style.marginLeft = 4; b.style.marginRight = 4; b.style.marginTop = 4; b.style.marginBottom = 4; b.style.backgroundColor = Skin.A(shown ? Palette.Hex(0x6A72E8) : Skin.Ink, shown ? 1 : 0.45f); Radius(b, 18); Border(b, shown ? Skin.Yellow : Skin.A(rim, owned ? 0.9f : 0.35f), shown ? 4 : 2.5f); b.Add(pic);
                if (worn) { var c = At(Icon("ui_check", 30), null, null, -4, -4); b.Add(c); } else if (!owned) { var c = At(Icon("ui_lock", 28), null, null, 1, 1); b.Add(c); } if (_newHats.Contains(id)) b.Add(Badge("NEW", 20, -5, -5)); grid.Add(b); return b;
            }
            bool shop = Services.Audience.Shop;
            if (!hats) foreach (var sk in Skins.All) { bool own = s.skins.Contains(sk.Id); if (!own && !shop && sk.Product != null && sk.Shards == 0) continue; var pic = new VisualElement { pickingMode = PickingMode.Ignore }; pic.style.width = cell * 0.86f; pic.style.height = cell * 0.86f; pic.style.backgroundImage = new StyleBackground(Skin.Face(sk)); if (!own) pic.style.opacity = 0.75f; Cell(sk.Id, pic, own, s.skin == sk.Id, Palette.Hex(sk.Main)); }
            else
            {
                Cell("", Icon("ui_close", cell * 0.5f), true, string.IsNullOrEmpty(s.hat), Skin.Rim);
                foreach (var ht in Hats.All) { bool own = s.hats.Contains(ht.Id); var pic = Icon("h_" + ht.Id, cell * 0.84f); if (!own) pic.style.unityBackgroundImageTintColor = Palette.Hex(0x3A3D86); Cell(ht.Id, pic, own, s.hat == ht.Id, RimOf(ht.Rarity)); }
            }

            // ---- what you are looking at
            var foot = Row(Justify.SpaceBetween, w < 500); foot.style.flexShrink = 0; foot.style.minHeight = 62; foot.style.marginTop = 6; p.Add(foot); var words = Box(); words.pickingMode = PickingMode.Ignore; words.style.flexShrink = 1; words.style.flexGrow = 1; words.style.flexBasis = 0; words.style.minWidth = 170; foot.Add(words); var act = Row(); foot.Add(act);
            if (!hats)
            {
                var sk = Skins.Get(_try ?? s.skin); bool own = s.skins.Contains(sk.Id); words.Add(new Big(sk.Name.ToUpperInvariant(), 26, Skin.Yellow, TextAnchor.MiddleLeft, 0.14f)); words.Add(Text(own ? "You're wearing it. Looks only, no extra power." : shop ? sk.Unlock : sk.Unlock.Replace(", or buy it", ""), 14, Skin.Soft));
                if (!own && sk.Shards > 0) { bool can = s.skinShards >= sk.Shards; var b = Btn(s.skinShards + " / " + sk.Shards, () => { if (s.skinShards < sk.Shards) return; s.skinShards -= sk.Shards; s.skins.Add(sk.Id); s.skin = sk.Id; Services.Persist(); Got(); }, can ? Skin.Green : Skin.Grey, 20, "ui_shard", 0, null); SetBtnEnabled(b, can); act.Add(b); }
                if (!own && sk.Product != null && Services.Audience.Shop) act.Add(Btn(Services.Purchases.PriceLabel(sk.Product), () => Services.Buy(sk.Product, ok => { if (ok) { if (!s.skins.Contains(sk.Id)) s.skins.Add(sk.Id); s.skin = sk.Id; Services.Persist(); Got(); } else ShowStyle(); }), Skin.Green, 20));
                if (own || sk.Shards > 0) act.Add(AdBtn("+1 SHARD", null, Placements.CosmeticProgress, () => Services.Ads.ShowRewarded(Placements.CosmeticProgress, _ => { s.skinShards++; Services.Persist(); Audio.Play("star"); ShowStyle(); }), 18));
            }
            else
            {
                string id = _try ?? s.hat; var ht = string.IsNullOrEmpty(id) ? null : Hats.Get(id); bool own = ht == null || s.hats.Contains(ht.Id); words.Add(new Big(ht == null ? "NO HAT" : ht.Name.ToUpperInvariant(), 26, ht == null ? Color.white : RimOf(ht.Rarity), TextAnchor.MiddleLeft, 0.14f)); words.Add(Text(ht == null ? "Hats come out of eggs." : own ? "You're wearing it. Very smart." : ht.Rarity + " hat. Find it in an egg!", 14, Skin.Soft));
                act.Add(Btn2("EGGS", s.eggs == 0 ? "None left" : s.eggs + " to open", ShowEggs, s.eggs > 0 ? Skin.Orange : Skin.Blue, 20, "ui_egg"));
            }
            void Got() { Audio.Play("rare"); Haptics.Thud(); Player.Body.Swallow(1); var at = Player.transform.position + Vector3.up * Player.Radius; Fx.I.Confetti(at, Player.Radius, 40); Fx.I.Stars(at, Feel.Gold, 14, Player.Radius, Player.Radius * 6); ShowStyle(); }

            // ---- try it on the bodies you have grown so far
            int most = CreatureBody.FormFor(Genome.TierFor(s.bestBiomass)); if (most > 0)
            {
                void Turn(int by) { _body = (_body + by + most + 1) % (most + 1); Player.Body.SetForm(_body); ShowStyle(); }
                var f = At(Row(Justify.Center), 0, null, wide ? w : 0, null); if (wide) f.style.bottom = 14; else f.style.top = PanelH - h - 64; f.Add(IconBtn("ui_back", () => Turn(-1), Skin.Blue, 44, "swish")); f.Add(Pill(null, Genome.TierNames[_body * 3].ToUpperInvariant(), 19)); f.Add(IconBtn("ui_next", () => Turn(1), Skin.Blue, 44, "swish")); page.Add(f);
            }
            if (Player.Body.FormIndex != _body) Player.Body.SetForm(_body);
        }

        // ------------------------------------------------------------------ eggs

        int _cracks;

        void ShowEggs()
        {
            var s = Services.Save; if (s.eggs <= 0) { NoEggs(); return; }
            Open("egg" + s.eggsOpened, ShowEggs); if (_fresh) _cracks = 0; bool wide = Wide; View(3.9f, 19, 30); var bg = Backdrop(0.74f); EggTop(bg); float size = Mathf.Min(wide ? PanelH * 0.5f : PanelW * 0.56f, 330);
            var title = new Big("TAP THE EGG!", wide ? 50 : 54, Skin.Yellow); bg.Add(title); In(title, 0, 1.8f, 0); var nest = Box(); nest.pickingMode = PickingMode.Ignore; nest.style.width = size; nest.style.height = size * 1.06f; nest.style.alignItems = Align.Center; nest.style.justifyContent = Justify.Center; bg.Add(nest); Rays(nest, size * 3.2f, Skin.A(Skin.Yellow, 0.55f));
            var egg = Bare(null, null); egg.style.width = size; egg.style.height = size; Fill(egg); egg.style.marginLeft = 0; egg.style.marginRight = 0; SetIcon(egg, _cracks > 0 ? "ui_egg_crack" : "ui_egg"); nest.Add(egg); In(nest, 0.05f, 0.2f, -200, 0.55f); float shake = 0;
            Loop(t => { shake = Mathf.MoveTowards(shake, 0, Time.unscaledDeltaTime * 2.2f); float idle = Mathf.Max(0, Mathf.Sin(t * 1.9f)) * 3; egg.style.rotate = new Rotate(Mathf.Sin(t * 34) * (shake * 15) + Mathf.Sin(t * 9) * idle); float k = 1 + shake * 0.10f + 0.015f * Mathf.Sin(t * 4); nest.style.scale = new Scale(new Vector3(k, k, 1)); });
            egg.clicked += () =>
            {
                if (_cracks >= 3) return; _cracks++; shake = 0.6f + 0.2f * _cracks; Audio.Play("crack", 0.9f, 0.85f + 0.12f * _cracks); Haptics.Bump(); SetIcon(egg, "ui_egg_crack"); Party(nest, size * 0.5f, size * 0.45f, 5 + 4 * _cracks, 0.5f + 0.15f * _cracks);
                if (_cracks < 3) { title.Say = _cracks == 1 ? "AGAIN!" : "ONE MORE!"; Bump(title, 1.4f, 0.25f); return; }
                var prize = Eggs.Open(s, new Rng(unchecked((int)DateTime.UtcNow.Ticks ^ s.eggsOpened * 7919))); if (prize.Kind == EggPrize.Hat) _newHats.Add(prize.Hat); Services.Persist(); Services.Analytics.Track("egg_open", ("kind", prize.Kind.ToString()), ("rarity", prize.Rarity.ToString()));
                title.style.display = DisplayStyle.None; egg.style.display = DisplayStyle.None; Flash(Color.white, 0.8f); Audio.Play("hatch", 1f);
                foreach (bool up in new[] { true, false }) { var half = Icon(up ? "ui_egg_top" : "ui_egg_bottom", size); half.style.position = Position.Absolute; nest.Add(half); float side = up ? -1 : 1; Tw.Run(_screens, 0, 0.55f, u => { half.style.translate = new Translate(side * size * 0.3f * u, up ? -size * (0.15f + 1.5f * u) : size * (0.1f + 1.7f * u * u)); half.style.rotate = new Rotate(side * 90 * u); half.style.opacity = u > 0.6f ? (1 - u) / 0.4f : 1; }); }
                Tw.After(_screens, 0.42f, () => ShowPrize(prize));
            };
            bool left = s.hats.Count < Hats.All.Count; var odds = Text(left ? $"Inside: a hat {Eggs.HatPct}% (of those {Eggs.HatOdds[0]}% common, {Eggs.HatOdds[1]}% rare, {Eggs.HatOdds[2]}% legendary), skin shards {Eggs.ShardPct}%, Essence {Eggs.EssencePct}%. At least every {Eggs.SureHatEvery}rd egg holds a hat. Eggs are earned, never sold." : $"You own every hat! Inside: skin shards {Eggs.HatPct + Eggs.ShardPct}%, Essence {Eggs.EssencePct}%.", 13, Skin.Soft, TextAnchor.MiddleCenter); odds.style.maxWidth = Mathf.Min(660, PanelW - 40); odds.style.marginTop = wide ? 12 : 26; bg.Add(odds);
        }

        /// <summary>Eggs left on one side, the way out on the other.</summary>
        void EggTop(VisualElement bg)
        {
            var s = Services.Save; bg.Add(At(Pill("ui_egg", "x " + s.eggs, 24), 16, 14)); bg.Add(At(IconBtn("ui_close", Closes(ShowLair), Skin.Red, 54, "back"), null, 8, 10));
        }

        void ShowPrize(EggResult r)
        {
            Open("prize" + Services.Save.eggsOpened, () => ShowPrize(r)); var s = Services.Save; bool wide = Wide, hat = r.Kind == EggPrize.Hat; var bg = Backdrop(0.74f); EggTop(bg); var def = hat ? Hats.Get(r.Hat) : null; var c = hat ? RimOf(r.Rarity) : r.Kind == EggPrize.Shards ? Palette.Hex(0xE3A8FF) : Skin.Yellow; float size = Mathf.Min(wide ? PanelH * 0.42f : PanelW * 0.5f, 290);
            var top = new Big(hat ? "A NEW HAT!" : r.Kind == EggPrize.Shards ? "SKIN SHARDS!" : "ESSENCE!", wide ? 44 : 50, Color.white); bg.Add(top); In(top, 0.15f, 1.6f, 0); var box = Box(); box.pickingMode = PickingMode.Ignore; box.style.width = size; box.style.height = size; box.style.alignItems = Align.Center; box.style.justifyContent = Justify.Center; bg.Add(box); Rays(box, size * 3.4f, Skin.A(c, 0.8f), 26);
            var pic = Icon(hat ? "h_" + r.Hat : r.Kind == EggPrize.Shards ? "ui_shard" : "ui_essence", size); box.Add(pic); In(pic, 0, 0.1f, 60, 0.5f); Loop(t => { pic.style.rotate = new Rotate(Mathf.Sin(t * 1.8f) * 7); });
            if (hat) { var tag = Chip(r.Rarity.ToString().ToUpperInvariant(), c, 17); bg.Add(tag); } bg.Add(new Big(hat ? def.Name.ToUpperInvariant() : "+" + r.Amount, wide ? 40 : 46, c));
            bg.Add(Text(hat ? s.hats.Count + " of " + Hats.All.Count + " hats found" : r.Kind == EggPrize.Shards ? "You have " + s.skinShards + ". Trade them for skins in STYLE." : "For your next upgrade in the LAB.", 16, Skin.Soft, TextAnchor.MiddleCenter)); var row = Row(Justify.Center, true); row.style.marginTop = 10; bg.Add(row); In(row, 0.4f);
            if (hat) row.Add(Btn("WEAR IT", () => { s.hat = r.Hat; _newHats.Remove(r.Hat); Services.Persist(); Audio.Play("pick"); Haptics.Bump(); if (s.eggs > 0) ShowEggs(); else ShowLair(); }, Skin.Green, 27, null, 180, null)); if (s.eggs > 0) row.Add(Btn("NEXT EGG", ShowEggs, Skin.Orange, 27, "ui_egg", 0)); else if (!hat) row.Add(Btn("GREAT!", ShowLair, Skin.Green, 27, null, 180)); else row.Add(Btn("LATER", ShowLair, Skin.Blue, 27, null, 140, "back"));
            if (!_fresh) return; Audio.Play(r.Rarity == Rarity.Common ? hat ? "win" : "coins" : "rare", 0.9f); Haptics.Thud(); Party(bg, PanelW * 0.5f, PanelH * 0.42f, r.Rarity == Rarity.Common ? 26 : 46, r.Rarity == Rarity.Legendary ? 1.4f : 1.1f);
        }

        void NoEggs()
        {
            Open("noeggs", NoEggs); View(3.9f, 19, 30); var s = Services.Save; int today = DailyChallenge.DayKey(DateTime.UtcNow); bool bonus = s.eggDay != today; var p = Panel(20); p.style.width = Mathf.Min(520, PanelW - 24); p.style.alignItems = Align.Center;
            var pic = Icon("ui_egg_bottom", 120); pic.style.marginTop = -56; p.Add(pic); p.Add(new Big("NO EGGS LEFT", 40, Color.white)); p.Add(Text("Every new level brings one, and so do ten stars in your album.", 16, Skin.Soft, TextAnchor.MiddleCenter)); p.Add(Spacer(10));
            var row = Row(); row.style.alignSelf = Align.Stretch; row.Add(LevelBadge(s.level, 54, out _)); var mid = Box(); mid.pickingMode = PickingMode.Ignore; mid.style.flexGrow = 1; mid.style.marginLeft = 6; mid.style.marginRight = 6; mid.Add(Text($"{PlayerLevel.Need(s.level) - s.xp} XP to level {s.level + 1}", 14, Color.white)); mid.Add(Bar(Skin.Purple, 20, PlayerLevel.Progress(s))); row.Add(mid); row.Add(Icon("ui_egg", 50)); p.Add(row); p.Add(Spacer(8));
            var act = Row(Justify.Center, true); p.Add(act); act.Add(AdBtn("BONUS EGG", bonus ? "One a day, for a video" : "Back tomorrow", Placements.BonusEgg, () => Services.Ads.ShowRewarded(Placements.BonusEgg, _ => { s.eggDay = today; s.eggs++; Services.Persist(); ShowEggs(); }), 24, 0, bonus)); act.Add(Btn("OK", Closes(ShowLair), Skin.Green, 26, null, 130, "back"));
            Backdrop(0.6f).Add(p); In(p, 0, 0.6f, 40);
        }

        // ------------------------------------------------------------------ the album

        void ShowAlbum()
        {
            Open("album", ShowAlbum); var s = Services.Save; int stars = Album.TotalStars(s), all = Kinds.All.Length * 3; var list = Sheet("ui_book", "ALBUM", ShowLair, 940, out var foot, Pill("ui_star", stars + " / " + all)); float w = Mathf.Min(940, PanelW - 16) - 54, cell = Mathf.Floor(w / Mathf.Floor(w / 104)) - 8;
            var egg = Row(); egg.style.backgroundColor = Skin.A(Skin.Ink, 0.4f); Radius(egg, 18); egg.style.paddingLeft = 14; egg.style.paddingRight = 6; egg.style.height = 56; egg.style.marginBottom = 8; egg.style.flexShrink = 0; var mid = Box(); mid.pickingMode = PickingMode.Ignore; mid.style.flexGrow = 1; mid.style.marginRight = 8; mid.Add(Text($"{Album.EggEvery - stars % Album.EggEvery} more star{(Album.EggEvery - stars % Album.EggEvery == 1 ? "" : "s")} for an egg", 14.5f, Color.white)); mid.Add(Bar(Skin.Yellow, 18, stars % Album.EggEvery / (float)Album.EggEvery)); egg.Add(mid); egg.Add(Icon("ui_egg", 50)); list.Add(egg);
            for (int world = 1; world <= Stages.Count; world++)
            {
                var kinds = new List<CritterKind>(); foreach (var k in Kinds.All) if (k.World == world) kinds.Add(k); if (kinds.Count == 0) continue; int seen = 0; foreach (var k in kinds) if (Album.Count(s, k.Id) > 0) seen++; bool open = world <= Mathf.Max(1, s.bestStage);
                var h = Row(); h.style.marginTop = 6; h.style.flexShrink = 0; h.Add(Icon(open ? "w_" + WorldIcon[world] : "ui_lock", 42)); var t = new Big(Stages.Name(world).ToUpperInvariant(), 25, open ? Skin.Yellow : Skin.Dim, TextAnchor.MiddleLeft, 0.14f); t.style.marginLeft = 6; h.Add(t); var n = Text($"{seen} of {kinds.Count}", 15, Skin.Soft); n.style.marginLeft = 10; h.Add(n); list.Add(h); var grid = Row(Justify.FlexStart, true); grid.style.flexShrink = 0; list.Add(grid);
                foreach (var k in kinds)
                {
                    long ate = Album.Count(s, k.Id); int st = Album.Stars(ate); var c = Box(); c.style.width = cell; c.style.height = cell * 1.24f; c.style.marginRight = 8; c.style.marginBottom = 8; c.style.alignItems = Align.Center; c.style.backgroundColor = Skin.A(Skin.Ink, 0.42f); Radius(c, 16); if (st == 3) Border(c, Skin.Yellow, 3); grid.Add(c);
                    var pic = Icon("k_" + k.Id, cell * 0.72f); if (ate == 0) pic.style.unityBackgroundImageTintColor = Palette.Hex(0x363A8C); pic.style.marginTop = 2; c.Add(pic); var nm = OneLine(Text(ate == 0 ? "???" : k.Name, 11.5f, ate == 0 ? Skin.Dim : Color.white, TextAnchor.MiddleCenter)); nm.style.maxWidth = cell - 4; c.Add(nm);
                    var r = Row(Justify.Center); for (int i = 0; i < 3; i++) r.Add(Icon(i < st ? "ui_star" : "ui_star_off", 20)); c.Add(r); c.Add(Text(ate == 0 ? "" : st < 3 ? ate + " / " + Album.StarAt[st] : ate.ToString("N0"), 10.5f, Skin.Soft, TextAnchor.MiddleCenter));
                }
            }
            foot.Add(Btn("BACK", ShowLair, Skin.Blue, 22, null, 180, "back"));
        }
    }
}
