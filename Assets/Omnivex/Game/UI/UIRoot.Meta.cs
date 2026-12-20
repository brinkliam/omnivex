using System;
using OMX.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static OMX.Game.UIKit;

namespace OMX.Game
{
    /// <summary>The long-term screens: stage select, Ascension, Daily Seed, goals, achievements, Primordial Traits, brood.</summary>
    public sealed partial class UIRoot
    {
        static readonly Color Gold = Palette.Hex(0xFFE04A);
        static readonly Color EonColor = Palette.Hex(0xB89AFF);
        int _pickStage = 1;

        /// <summary>The run options row under HATCH: which world to start in, and at what Ascension.</summary>
        VisualElement RunOptions(SaveData s)
        {
            var row = Box(true); row.style.flexWrap = Wrap.Wrap; row.style.justifyContent = Justify.Center; row.style.alignItems = Align.Center;
            _pickStage = Mathf.Clamp(_pickStage, 1, Mathf.Max(1, s.bestStage));
            if (s.bestStage > 1)
            {
                row.Add(Btn("<", () => { _pickStage = _pickStage <= 1 ? s.bestStage : _pickStage - 1; ShowLair(); }, false, 16, 44));
                var label = Chip("START: " + (_pickStage == 1 ? "THE POOL" : Stages.Name(_pickStage).ToUpperInvariant()), Palette.Accent, 15);
                label.style.minWidth = 210;
                row.Add(label);
                row.Add(Btn(">", () => { _pickStage = _pickStage >= s.bestStage ? 1 : _pickStage + 1; ShowLair(); }, false, 16, 44));
            }
            if (s.ascensionUnlocked > 0)
            {
                row.Add(Spacer(10));
                row.Add(Btn("-", () => { Rebirth.SetLevel(s, s.ascension - 1); Services.Persist(); ShowLair(); }, false, 16, 44));
                var a = Chip(s.ascension == 0 ? "ASCENSION OFF" : "ASCENSION " + s.ascension, EonColor, 15);
                a.style.minWidth = 160;
                row.Add(a);
                row.Add(Btn("+", () => { Rebirth.SetLevel(s, s.ascension + 1); Services.Persist(); ShowLair(); }, false, 16, 44));
            }
            return row;
        }

        void Hatch() => Run.StartRun(_pickStage, false);

        /// <summary>Brood Chamber: Essence gathered while you were away.</summary>
        VisualElement BroodPanel(SaveData s)
        {
            Brood.Touch(s, DateTime.UtcNow);
            int pending = Brood.Pending(s, DateTime.UtcNow);
            if (pending <= 0) return null;
            var p = Panel(12); p.style.alignItems = Align.Center; p.style.marginBottom = 8;
            p.Add(Text($"YOUR BROOD GATHERED {pending} ESSENCE", 17, Gold, true, TextAnchor.MiddleCenter));
            var r = Box(true);
            r.Add(Btn("COLLECT", () => { Brood.Collect(s, DateTime.UtcNow); Services.Persist(); Audio.Play("reward"); ShowLair(); }, false, 15));
            var dbl = Btn("COLLECT x2 (AD)", () => Services.Ads.ShowRewarded(Placements.DailyBoost, g => { Brood.Collect(s, DateTime.UtcNow, 2f); Services.Persist(); Audio.Play("reward"); ShowLair(); }), false, 15);
            SetBtnEnabled(dbl, Services.Ads.CanShow(Placements.DailyBoost, out _));
            r.Add(dbl);
            p.Add(r);
            return p;
        }

        /// <summary>The second row of lair buttons (daily, goals, feats, traits), with badges for anything waiting.</summary>
        VisualElement MetaRow(SaveData s)
        {
            var now = DateTime.UtcNow;
            DailyGoals.EnsureToday(s, now);
            var row = Box(true); row.style.flexWrap = Wrap.Wrap; row.style.justifyContent = Justify.Center;
            bool dailyDone = DailyChallenge.Completed(s, now);
            var daily = Btn(dailyDone ? "DAILY SEED: DONE" : "DAILY SEED", ShowDaily, false, 17);
            row.Add(daily);
            int goalsReady = 0; foreach (var g in s.goals) if (!g.claimed && g.progress >= g.target) goalsReady++;
            row.Add(Btn(goalsReady > 0 ? $"GOALS ({goalsReady})" : "GOALS", ShowGoals, false, 17));
            int feats = Achievements.CountReady(s);
            row.Add(Btn(feats > 0 ? $"FEATS ({feats})" : "FEATS", ShowAchievements, false, 17));
            if (s.stage5Clears > 0 || s.eons > 0) row.Add(Btn("TRAITS", ShowTraits, false, 17));
            return row;
        }

        // ------------------------------------------------------------------ daily seed

        void ShowDaily()
        {
            var bg = Modal(0.7f);
            var s = Services.Save;
            var now = DateTime.UtcNow;
            var mu = DailyChallenge.MutatorFor(now);
            var p = Panel(24); p.style.alignItems = Align.Center; p.style.width = Length.Percent(92); p.style.maxWidth = 620;
            p.Add(Text("DAILY SEED", 32, Palette.Accent, true, TextAnchor.MiddleCenter));
            p.Add(Text(now.ToString("dddd d MMMM"), 15, Palette.UiDim, false, TextAnchor.MiddleCenter));
            p.Add(Spacer(10));
            p.Add(Text(mu.Name.ToUpperInvariant(), 26, Gold, true, TextAnchor.MiddleCenter));
            p.Add(Text(mu.Blurb + ".", 17, Palette.Ui, false, TextAnchor.MiddleCenter));
            p.Add(Spacer(8));
            p.Add(Text("Everyone gets the same pool today. Consume it (beat the Matriarch) to complete the seed. Ascension is off for daily runs.", 15, Palette.UiDim, false, TextAnchor.MiddleCenter));
            p.Add(Spacer(10));
            bool done = DailyChallenge.Completed(s, now);
            int streak = s.dailyChallengeDay == DailyChallenge.DayKey(now.AddDays(-1)) ? s.dailyChallengeStreak : done ? s.dailyChallengeStreak - 1 : 0;
            p.Add(Text(done ? $"Completed today  ·  streak {s.dailyChallengeStreak}" : $"Reward: {DailyChallenge.Reward(Mathf.Max(0, streak))} Essence  ·  streak {Mathf.Max(0, streak)}", 17, done ? Palette.Accent : Gold, true, TextAnchor.MiddleCenter));
            p.Add(Spacer(12));
            var go = Btn(done ? "PLAY AGAIN (NO REWARD)" : "PLAY TODAY'S SEED", () => Run.StartRun(1, true), !done, 20, 320);
            p.Add(go);
            p.Add(Btn("BACK", ShowLair, false, 17, 320));
            bg.Add(p);
        }

        // ------------------------------------------------------------------ daily goals

        void ShowGoals()
        {
            var bg = Modal(0.7f);
            var s = Services.Save;
            DailyGoals.EnsureToday(s, DateTime.UtcNow);
            var p = Panel(22); p.style.width = Length.Percent(92); p.style.maxWidth = 700;
            var head = Box(true); head.style.justifyContent = Justify.SpaceBetween; head.style.alignItems = Align.Center;
            head.Add(Text("TODAY'S GOALS", 28, Palette.Accent, true));
            head.Add(Chip($"ESSENCE {s.essence}", Gold, 16));
            p.Add(head);
            p.Add(Text("Three new goals every day (UTC). Progress counts across all your runs.", 15, Palette.UiDim));
            p.Add(Spacer(8));
            float mul = s.traits.Contains("hoarder") ? 1.5f : 1f;
            for (int i = 0; i < s.goals.Count; i++)
            {
                int idx = i;
                var g = s.goals[i];
                var row = Box(true); row.style.alignItems = Align.Center; row.style.marginBottom = 8;
                row.style.backgroundColor = new Color(1, 1, 1, 0.04f); Radius(row, 12); Pad(row, 10);
                var info = Box(); info.style.flexGrow = 1; info.style.flexShrink = 1;
                info.Add(Text(g.text, 19, g.claimed ? Palette.UiDim : Palette.Ui, true));
                info.Add(Text($"{Mathf.Min(g.progress, g.target):N0} / {g.target:N0}   ·   {Mathf.RoundToInt(g.reward * mul)} Essence", 15, Palette.UiDim));
                var bar = Box(); bar.style.height = 6; bar.style.marginTop = 4; bar.style.backgroundColor = new Color(1, 1, 1, 0.08f); Radius(bar, 3);
                var fill = Box(); fill.style.height = 6; fill.style.width = Length.Percent(100f * Mathf.Clamp01(g.progress / (float)g.target)); fill.style.backgroundColor = Palette.Accent; Radius(fill, 3);
                bar.Add(fill); info.Add(bar);
                row.Add(info);
                if (g.claimed) row.Add(Chip("DONE", Palette.Accent));
                else if (g.progress >= g.target)
                    row.Add(Btn("CLAIM", () => { DailyGoals.Claim(s, idx, mul); Services.Persist(); Audio.Play("reward"); ShowGoals(); }, true, 16));
                else
                {
                    bool free = s.goalRerolls == 0;
                    var rr = Btn(free ? "SWAP" : "SWAP (AD)", () =>
                    {
                        if (free) { DailyGoals.Reroll(s, idx, s.goalRerolls + 1); Services.Persist(); ShowGoals(); }
                        else Services.Ads.ShowRewarded(Placements.MutationReroll, gr => { DailyGoals.Reroll(s, idx, s.goalRerolls + 1); Services.Persist(); ShowGoals(); });
                    }, false, 14);
                    if (!free) SetBtnEnabled(rr, Services.Ads.CanShow(Placements.MutationReroll, out _));
                    row.Add(rr);
                }
                p.Add(row);
            }
            p.Add(Btn("BACK", ShowLair, false, 17));
            bg.Add(p);
        }

        // ------------------------------------------------------------------ achievements

        void ShowAchievements()
        {
            var bg = Modal(0.7f);
            var s = Services.Save;
            var p = Panel(22); p.style.width = Length.Percent(92); p.style.maxWidth = 760; p.style.maxHeight = Length.Percent(92);
            int got = s.achievements.Count;
            var head = Box(true); head.style.justifyContent = Justify.SpaceBetween; head.style.alignItems = Align.Center;
            head.Add(Text("FEATS", 30, Palette.Accent, true));
            head.Add(Chip($"{got} / {Achievements.All.Count}", Gold, 16));
            p.Add(head);
            var list = new ScrollView(); list.style.flexGrow = 1; list.style.marginTop = 8;
            // ready first, then in progress, then done
            foreach (int pass in new[] { 0, 1, 2 })
                foreach (var a in Achievements.All)
                {
                    bool done = s.achievements.Contains(a.Id), ready = Achievements.Ready(s, a);
                    if ((pass == 0 && !ready) || (pass == 1 && (ready || done)) || (pass == 2 && !done)) continue;
                    long have = Math.Min(Achievements.Stat(s, a.Stat), a.Target);
                    var row = Box(true); row.style.alignItems = Align.Center; row.style.marginBottom = 6;
                    row.style.backgroundColor = new Color(1, 1, 1, done ? 0.02f : 0.05f); Radius(row, 10); Pad(row, 8);
                    var info = Box(); info.style.flexGrow = 1; info.style.flexShrink = 1;
                    info.Add(Text(a.Name, 18, done ? Palette.UiDim : Palette.Ui, true));
                    string reward = $"{a.Reward} Essence" + (string.IsNullOrEmpty(a.Skin) ? "" : " + form: " + Skins.Get(a.Skin).Name);
                    info.Add(Text(done ? a.Text : $"{a.Text}   ·   {have:N0}/{a.Target:N0}   ·   {reward}", 14, Palette.UiDim));
                    row.Add(info);
                    if (ready) row.Add(Btn("CLAIM", () => { Achievements.Claim(s, a); Services.Persist(); Audio.Play("reward"); ShowAchievements(); }, true, 15));
                    else if (done) row.Add(Chip("DONE", Palette.Accent));
                    list.Add(row);
                }
            p.Add(list);
            p.Add(Btn("BACK", ShowLair, false, 17));
            bg.Add(p);
        }

        // ------------------------------------------------------------------ primordial traits

        void ShowTraits()
        {
            var bg = Modal(0.7f);
            var s = Services.Save;
            var p = Panel(22); p.style.width = Length.Percent(92); p.style.maxWidth = 760; p.style.maxHeight = Length.Percent(92);
            var head = Box(true); head.style.justifyContent = Justify.SpaceBetween; head.style.alignItems = Align.Center;
            head.Add(Text("PRIMORDIAL TRAITS", 28, EonColor, true));
            head.Add(Chip($"EONS {s.eons}", EonColor, 16));
            p.Add(head);
            p.Add(Text($"Earn Eons by consuming The Hungering Dark. Higher Ascension pays more. Best Ascension: {s.bestAscension}.", 15, Palette.UiDim));
            var list = new ScrollView(); list.style.flexGrow = 1; list.style.marginTop = 8;
            foreach (var t in Traits.All)
            {
                bool owned = s.traits.Contains(t.Id);
                var row = Box(true); row.style.alignItems = Align.Center; row.style.marginBottom = 6;
                row.style.backgroundColor = new Color(1, 1, 1, owned ? 0.07f : 0.03f); Radius(row, 10); Pad(row, 8);
                var info = Box(); info.style.flexGrow = 1; info.style.flexShrink = 1;
                info.Add(Text(t.Name, 18, owned ? EonColor : Palette.Ui, true));
                info.Add(Text(t.Blurb, 14, Palette.UiDim));
                row.Add(info);
                if (owned) row.Add(Chip("OWNED", EonColor));
                else
                {
                    var b = Btn($"{t.Cost} EONS", () =>
                    {
                        if (Traits.TryBuy(s, t.Id)) { Achievements.SetStat(s, "traits", s.traits.Count); Services.Persist(); Audio.Play("reward"); Services.Analytics.Track("trait_buy", ("id", t.Id)); ShowTraits(); }
                        else Audio.Play("error");
                    }, false, 15, 120);
                    SetBtnEnabled(b, s.eons >= t.Cost);
                    row.Add(b);
                }
                list.Add(row);
            }
            p.Add(list);
            p.Add(Text("Ascension levels add one twist each: " + Ascension.Modifier(Mathf.Max(1, s.ascension)) + (s.ascension > 1 ? " (and everything below)." : "."), 14, Palette.UiDim));
            p.Add(Btn("BACK", ShowLair, false, 17));
            bg.Add(p);
        }

        // ------------------------------------------------------------------ shop

        void ShowShop()
        {
            var bg = Modal(0.7f);
            var s = Services.Save;
            var p = Panel(22); p.style.width = Length.Percent(92); p.style.maxWidth = 720; p.style.maxHeight = Length.Percent(92);
            var head = Box(true); head.style.justifyContent = Justify.SpaceBetween; head.style.alignItems = Align.Center;
            head.Add(Text("SHOP", 30, Palette.Accent, true));
            head.Add(Chip($"ESSENCE {s.essence}", Gold, 16));
            p.Add(head);
            p.Add(Text(Services.Purchases.IsTestStore ? "Test store: nothing is charged." : "Purchases support development. Nothing here is needed to finish the game.", 14, Palette.UiDim));
            var list = new ScrollView(); list.style.flexGrow = 1; list.style.marginTop = 8;
            void Item(string id, string name, string blurb, bool owned)
            {
                var row = Box(true); row.style.alignItems = Align.Center; row.style.marginBottom = 8;
                row.style.backgroundColor = new Color(1, 1, 1, 0.04f); Radius(row, 12); Pad(row, 10);
                var info = Box(); info.style.flexGrow = 1; info.style.flexShrink = 1;
                info.Add(Text(name, 19, Palette.Ui, true));
                info.Add(Text(blurb, 14, Palette.UiDim));
                row.Add(info);
                if (owned) row.Add(Chip("OWNED", Palette.Accent));
                else row.Add(Btn(Services.Purchases.PriceLabel(id), () => Services.Buy(id, ok => { if (ok) Audio.Play("reward"); ShowShop(); }), false, 15, 110));
                list.Add(row);
            }
            if (!s.starterGranted) Item(Products.StarterPack, "Starter Pack", "1,500 Essence and the Golden Hatchling form. One per player.", false);
            Item(Products.RemoveAds, "No Ads", "Removes between-run ads forever. Optional reward videos stay available.", Services.Entitlements.Has(Products.RemoveAds));
            Item(Products.SupporterPack, "Supporter Pack", "The Regal Leviathan form and a brood that gathers twice as fast.", s.supporter);
            Item(Products.EssenceSmall, "Essence Vial", "500 Essence for the Genome Lab.", false);
            Item(Products.EssenceMedium, "Essence Flask", "3,000 Essence.", false);
            Item(Products.EssenceLarge, "Essence Reservoir", "7,500 Essence. Best value.", false);
            p.Add(list);
            var r = Box(true); r.style.justifyContent = Justify.Center;
            r.Add(Btn("RESTORE PURCHASES", () => Services.RestorePurchases(() => ShowShop()), false, 15));
            r.Add(Btn("BACK", ShowLair, false, 16));
            p.Add(r);
            bg.Add(p);
        }
    }
}
