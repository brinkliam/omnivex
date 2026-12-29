using System;
using OMX.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static OMX.Game.UIKit;

namespace OMX.Game
{
    /// <summary>The long-term screens: lab, daily run, goals, feats, traits, shop.</summary>
    public sealed partial class UIRoot
    {
        static readonly Color EonColor = Palette.Hex(0xC9A8FF);

        // ------------------------------------------------------------------ the lab

        static string LabIcon(string id) => id switch
        {
            "cytoplasm" => "ui_heart", "hunger" => "ui_bite", "nucleus" => "ui_shield", "helix" => "ui_dice", "memory" => "ui_star", "primer" => "ui_egg_crack", "flagella" => "ui_dash", "carapace" => "m_plates", "maw" => "m_maw", "brood" => "ui_egg_bottom",
            "relic" => "ui_essence", "metabolism" => "ui_flame", "apex" => "m_bulk", "brood_cap" => "ui_clock", "singularity" => "m_gravity", _ => "m_eyes",
        };

        void ShowLab()
        {
            Open("lab", ShowLab); var s = Services.Save; var list = Sheet("ui_flask", "LAB", ShowLair, 940, out var foot, Essence()); int cols = Mathf.Min(940, PanelW - 16) > 720 ? 2 : 1, ring = 0; VisualElement grid = null;
            list.Add(Text("Upgrades you keep forever. Every run starts stronger.", 15.5f, Skin.Soft)); list.Add(Spacer(6));
            foreach (var u in Lab.All)
            {
                int lvl = s.LabLevel(u.Id); bool open = Lab.RingOpen(s, u.Ring);
                if (u.Ring != ring)
                {
                    ring = u.Ring; if (ring > 1) { var h = Row(); h.style.marginTop = 6; h.style.marginBottom = 6; h.Add(Icon(open ? "w_" + WorldIcon[ring] : "ui_lock", 34)); var t = new Big(open ? "FROM " + Stages.Name(ring).ToUpperInvariant() : "EAT " + Stages.Name(ring).ToUpperInvariant() + " TO OPEN THESE", 19, open ? Skin.Yellow : Skin.Dim, TextAnchor.MiddleLeft, 0.13f); t.style.marginLeft = 6; h.Add(t); list.Add(h); }
                    grid = Row(Justify.SpaceBetween, true); grid.style.alignItems = Align.Stretch; list.Add(grid);
                }
                var row = Line(open ? LabIcon(u.Id) : "ui_lock", u.Name.ToUpperInvariant(), u.Blurb, open ? Color.white : Skin.Dim, out var words, 52); row.style.width = Length.Percent(cols == 2 ? 49.3f : 100); grid.Add(row); if (!open) { row.style.opacity = 0.55f; continue; }
                var pips = Row(); pips.style.marginTop = 4; for (int i = 0; i < u.MaxLevel; i++) { var d = Box(); d.style.width = 20; d.style.height = 9; d.style.marginRight = 3; Radius(d, 4); d.style.backgroundColor = i < lvl ? Skin.Yellow : Skin.A(Skin.Ink, 0.55f); pips.Add(d); } words.Add(pips);
                if (lvl >= u.MaxLevel) { row.Add(Chip("MAX", Skin.Yellow, 15)); continue; }
                int cost = u.Cost(lvl); bool can = s.essence >= cost; var def = u;
                var b = Btn(Money(cost), () =>
                {
                    if (!Lab.TryBuy(s, def.Id)) { Audio.Play("error"); return; }
                    int ranks = 0; foreach (var k in s.lab) ranks += k.level; Achievements.SetStat(s, "lab_ranks", ranks); Services.Persist(); Audio.Play("buy"); Haptics.Bump(); Services.Analytics.Track("lab_buy", ("id", def.Id), ("level", (lvl + 1).ToString())); ShowLab();
                }, can ? Skin.Green : Skin.Grey, 20, "ui_essence", 104, null); SetBtnEnabled(b, can); row.Add(b);
            }
            foot.Add(Btn("BACK", ShowLair, Skin.Blue, 22, null, 180, "back"));
        }

        // ------------------------------------------------------------------ the daily run

        void ShowDaily()
        {
            Open("daily", ShowDaily); var s = Services.Save; var now = DateTime.UtcNow; var mu = DailyChallenge.MutatorFor(now); bool done = DailyChallenge.Completed(s, now); int streak = s.dailyChallengeDay == DailyChallenge.DayKey(now.AddDays(-1)) ? s.dailyChallengeStreak : done ? s.dailyChallengeStreak - 1 : 0;
            var list = Sheet("ui_calendar", "DAILY RUN", ShowLair, 620, out var foot); list.contentContainer.style.alignItems = Align.Center;
            list.Add(Text(now.ToString("dddd d MMMM"), 15, Skin.Soft, TextAnchor.MiddleCenter)); var pic = Box(); pic.pickingMode = PickingMode.Ignore; pic.style.width = 200; pic.style.height = 118; pic.style.alignItems = Align.Center; pic.style.justifyContent = Justify.Center; Rays(pic, 260, Skin.A(Skin.Yellow, 0.5f)); pic.Add(Icon(TwistIcon(mu.Id), 112)); list.Add(pic);
            list.Add(new Big(mu.Name.ToUpperInvariant(), 36, Skin.Yellow)); list.Add(Text(mu.Blurb + ".", 17, Color.white, TextAnchor.MiddleCenter)); list.Add(Spacer(6));
            list.Add(Text("Everyone gets the same pond today. Beat " + Stages.Bosses[1] + " to finish it.", 14.5f, Skin.Soft, TextAnchor.MiddleCenter)); list.Add(Spacer(6));
            var pay = Row(Justify.Center); pay.Add(Pill("ui_essence", done ? "DONE FOR TODAY" : "+" + DailyChallenge.Reward(Mathf.Max(0, streak)), 21)); var st = Pill("ui_flame", (done ? s.dailyChallengeStreak : Mathf.Max(0, streak)) + " IN A ROW", 21); st.style.marginLeft = 16; pay.Add(st); list.Add(pay);
            foot.Add(Btn(done ? "PLAY AGAIN" : "PLAY", () => Run.StartRun(1, true), Skin.Green, 30, "ui_play", 230)); if (done) foot.Add(Text("No second reward today", 13, Skin.Soft));
        }

        static string TwistIcon(string id) => id switch { "glass" => "ui_bolt", "feast" => "ui_bite", "swift" => "ui_dash", "giants" => "ui_skull", "armored" => "ui_shield", "regen" => "ui_heart", "blitz" => "ui_siren", _ => "ui_dice" };

        // ------------------------------------------------------------------ goals of the day

        static string StatIcon(string stat) => stat switch
        {
            "eat" => "ui_bite", "cars" => "k_car", "buildings" => "b_house", "evolve" => "ui_bolt", "boss" => "ui_crown", "stage_clear" => "w_planet", "runs" => "ui_play", "military" => "k_tank", "daily_seed" => "ui_calendar", "daily_streak" => "ui_flame", "biomass_run" => "ui_leaf", "hunt" => "ui_target", "chain_run" => "ui_flame", "ascension" => "ui_eon", "codex" => "ui_book",
            "mutations_seen" => "ui_flask", "lab_ranks" => "ui_flask", "traits" => "ui_eon", "nodash_clear" => "ui_shield", "stealth_clear" => "ui_leaf", "flawless_boss" => "ui_heart", "fast_boss1" => "ui_clock", _ => stat.StartsWith("clear_s") ? "w_" + WorldIcon[Mathf.Clamp(stat[stat.Length - 1] - '0', 1, 5)] : "ui_star",
        };

        void ShowGoals()
        {
            Open("goals", ShowGoals); var s = Services.Save; DailyGoals.EnsureToday(s, DateTime.UtcNow); var list = Sheet("ui_target", "TODAY'S GOALS", ShowLair, 720, out var foot, Essence()); float mul = s.traits.Contains("hoarder") ? 1.5f : 1f;
            list.Add(Text("Three new ones every day. Everything you do in any run counts.", 15, Skin.Soft)); list.Add(Spacer(6));
            for (int i = 0; i < s.goals.Count; i++)
            {
                int idx = i; var g = s.goals[i]; bool ready = !g.claimed && g.progress >= g.target; var row = Line(StatIcon(g.stat), g.text.ToUpperInvariant(), null, g.claimed ? Skin.Dim : Color.white, out var words, 60); list.Add(row);
                var bar = Bar(ready || g.claimed ? Skin.Green : Skin.Teal, 20, g.progress / (float)g.target); bar.style.marginTop = 4; bar.style.marginRight = 8; bar.Add(At(Caption($"{Mathf.Min(g.progress, g.target):N0} / {g.target:N0}"), 0, 0, 0, 0)); words.Add(bar); int pay = Mathf.RoundToInt(g.reward * mul);
                if (g.claimed) { row.Add(Icon("ui_check", 48)); continue; }
                if (ready) { var b = Tall(Btn("+" + pay, () => { DailyGoals.Claim(s, idx, mul); Services.Persist(); Audio.Play("coins"); Haptics.Bump(); ShowGoals(); }, Skin.Orange, 23, "ui_essence", 120, null)); row.Add(b); Loop(t => { float k = 1 + 0.04f * Mathf.Sin(t * 6); b.style.scale = new Scale(new Vector3(k, k, 1)); }); continue; }
                row.Add(Pill("ui_essence", pay.ToString(), 17)); void Swap() { DailyGoals.Reroll(s, idx, s.goalRerolls + 1); Services.Persist(); Audio.Play("shake", 0.8f); ShowGoals(); }
                var sw = s.goalRerolls == 0 ? Btn("SWAP", Swap, Skin.Blue, 16, "ui_dice") : AdBtn("SWAP", null, Placements.MutationReroll, () => Services.Ads.ShowRewarded(Placements.MutationReroll, _ => Swap()), 16); sw.style.marginLeft = 10; row.Add(sw);
            }
            foot.Add(Btn("BACK", ShowLair, Skin.Blue, 22, null, 180, "back"));
        }

        static Label Caption(string s) { var l = Shade(Text(s, 12.5f, Color.white, TextAnchor.MiddleCenter), 1); l.style.whiteSpace = WhiteSpace.NoWrap; return l; }

        // ------------------------------------------------------------------ feats

        void ShowAchievements()
        {
            Open("feats", ShowAchievements); var s = Services.Save; var list = Sheet("ui_trophy", "FEATS", ShowLair, 800, out var foot, Pill("ui_star", $"{s.achievements.Count} / {Achievements.All.Count}"), Essence());
            foreach (int pass in new[] { 0, 1, 2 })   // ready first, then on the way, then done
                foreach (var a in Achievements.All)
                {
                    bool done = s.achievements.Contains(a.Id), ready = Achievements.Ready(s, a); if ((pass == 0 && !ready) || (pass == 1 && (ready || done)) || (pass == 2 && !done)) continue; long have = Math.Min(Achievements.Stat(s, a.Stat), a.Target);
                    var row = Line(StatIcon(a.Stat), a.Name.ToUpperInvariant(), a.Text + (string.IsNullOrEmpty(a.Skin) ? "" : "  ·  skin: " + Skins.Get(a.Skin).Name), done ? Skin.Dim : Color.white, out var words, 50); list.Add(row); if (done) { row.style.opacity = 0.7f; row.Add(Icon("ui_check", 42)); continue; }
                    if (ready) { row.Add(Btn("+" + a.Reward.ToString("N0"), () => { Achievements.Claim(s, a); Services.Persist(); Audio.Play("coins"); Haptics.Bump(); ShowAchievements(); }, Skin.Orange, 21, "ui_essence", 118, null)); continue; }
                    var bar = Bar(Skin.Teal, 17, have / (float)a.Target); bar.style.marginTop = 4; bar.style.marginRight = 10; bar.Add(At(Caption($"{have:N0} / {a.Target:N0}"), 0, -1, 0, 0)); words.Add(bar); row.Add(Pill("ui_essence", a.Reward.ToString("N0"), 16));
                }
            foot.Add(Btn("BACK", ShowLair, Skin.Blue, 22, null, 180, "back"));
        }

        // ------------------------------------------------------------------ primordial traits

        void ShowTraits()
        {
            Open("traits", ShowTraits); var s = Services.Save; var list = Sheet("ui_eon", "TRAITS", ShowLair, 800, out var foot, Pill("ui_eon", Money(s.eons)));
            list.Add(Text($"Eat all of space to earn Eons. Higher Ascension pays more. Your best Ascension: {s.bestAscension}.", 15, Skin.Soft)); list.Add(Text("Ascension adds a twist per level: " + Ascension.Modifier(Mathf.Max(1, s.ascension)) + ".", 14, Skin.Soft)); list.Add(Spacer(6));
            foreach (var t in Traits.All)
            {
                bool owned = s.traits.Contains(t.Id); var row = Line("ui_star", t.Name.ToUpperInvariant(), t.Blurb, owned ? EonColor : Color.white, out _, 44); list.Add(row); if (owned) { row.Add(Icon("ui_check", 42)); continue; }
                var b = Btn(t.Cost.ToString(), () => { if (!Traits.TryBuy(s, t.Id)) { Audio.Play("error"); return; } Achievements.SetStat(s, "traits", s.traits.Count); Services.Persist(); Audio.Play("buy"); Haptics.Bump(); Services.Analytics.Track("trait_buy", ("id", t.Id)); ShowTraits(); }, s.eons >= t.Cost ? Skin.Green : Skin.Grey, 20, "ui_eon", 104, null); SetBtnEnabled(b, s.eons >= t.Cost); row.Add(b);
            }
            foot.Add(Btn("BACK", ShowLair, Skin.Blue, 22, null, 180, "back"));
        }

        // ------------------------------------------------------------------ shop

        void ShowShop()
        {
            Open("shop", ShowShop); var s = Services.Save; var list = Sheet("ui_bag", "SHOP", ShowLair, 820, out var foot, Essence());
            list.Add(Text(Services.Purchases.IsTestStore ? "Test store: nothing is charged." : "Nothing here is needed to finish the game. Thank you for supporting it!", 14.5f, Skin.Soft)); list.Add(Spacer(6));
            void Item(string id, string icon, string name, string blurb, bool owned)
            {
                var row = Line(icon, name, blurb, Color.white, out _, 64); list.Add(row); if (owned) { row.Add(Icon("ui_check", 48)); return; }
                row.Add(Btn(Services.Purchases.PriceLabel(id), () => Services.Buy(id, ok => { if (ok) { Audio.Play("buy"); Haptics.Bump(); } ShowShop(); }), Skin.Green, 21, null, 118));
            }
            if (!s.starterGranted) Item(Products.StarterPack, "ui_gift", "STARTER PACK", "1,500 Essence and the Golden Hatchling skin. One per player.", false);
            Item(Products.RemoveAds, "ui_video", "NO ADS", "No more ad breaks between runs, ever. Reward videos stay your choice.", Services.Entitlements.Has(Products.RemoveAds));
            Item(Products.SupporterPack, "ui_crown", "SUPPORTER PACK", "The Regal Leviathan skin, and your brood gathers twice as fast.", s.supporter);
            Item(Products.EssenceSmall, "ui_essence", "500 ESSENCE", "A little something for the lab.", false); Item(Products.EssenceMedium, "ui_essence", "3,000 ESSENCE", "A big bowl.", false); Item(Products.EssenceLarge, "ui_essence", "7,500 ESSENCE", "The whole pot. Best value.", false);
            foot.Add(Btn("RESTORE PURCHASES", () => Services.RestorePurchases(ShowShop), Skin.Grey, 17)); foot.Add(Btn("BACK", ShowLair, Skin.Blue, 22, null, 180, "back"));
        }
    }
}
