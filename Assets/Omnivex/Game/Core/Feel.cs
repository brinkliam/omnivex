using System.Collections.Generic;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>
    /// What makes a bite feel good, in one place: the chain, the golden feast, the tiny freeze on a hard hit, the numbers that pop out,
    /// the hunts, and the voices of whatever is about to be eaten. Gameplay code says what happened; this decides how it lands.
    /// </summary>
    public sealed class Feel : MonoBehaviour
    {
        public static Feel I { get; private set; }
        public RunController Run; public PlayerCreature Player; public CameraRig Rig; public Ecosystem Eco; public Town Town;
        public AudioDirector Audio; public UIRoot UI; public ServicesHub Services;

        public readonly FeastMeter Meter = new FeastMeter();
        public bool Feasting => Meter.Feasting;
        /// <summary>The order of the moment, or null between two of them.</summary>
        public Hunt Hunt { get; private set; }
        public int HuntsDone { get; private set; }
        public int HuntEssence { get; private set; }

        public static readonly Color Gold = Palette.Hex(0xFFC83A), Cream = Palette.Hex(0xFFF6DC), Hot = Palette.Hex(0xFF7A3A);

        int _huntN; float _huntT, _feast, _glintT, _voiceT, _tooBigT; bool _wasOpen;
        Rng _rng = new Rng(11);

        public void Init()
        {
            I = this;
            Eco.OnScared += Yelp;
            Town.OnDestroyed += Toppled;
            Town.TooBig = b => TooBig(b.Orb ? "TOO BIG!" : "TOO SOLID!", b.Req, "boing");
            var pond = Run.Arena; pond.Swallowed = Swallowed; pond.Bumped = t => TooBig("TOO BIG!", t.Req, t.Thud); pond.Ripened = Ripened;
        }

        public void BeginRun(int seed)
        {
            Meter.Reset(); _ripe.Clear(); Hunt = null; _huntN = 0; _huntT = 12; HuntsDone = 0; HuntEssence = 0; _wasOpen = false; _rng = new Rng(seed * 7 + 3); UI.HuntClear();
        }

        /// <summary>New world, new menu: whatever was ordered in the old one is off.</summary>
        public void WorldChanged() { Hunt = null; _huntT = Mathf.Max(_huntT, 9); UI.HuntClear(); }

        // ---------------------------------------------------------------- the freeze on a hard hit

        const float Slow = 0.06f;
        float _stop, _normal = 1; bool _slow;

        /// <summary>Almost stop time for a few hundredths of a second. Only while playing; menus and dying have their own clocks.</summary>
        public void HitStop(float seconds)
        {
            if (Run.State != RunState.Playing || seconds <= 0) return;
            if (!_slow) { if (Time.timeScale < 0.99f) return; _normal = Time.timeScale; _slow = true; }
            _stop = Mathf.Max(_stop, seconds); Time.timeScale = Slow;
        }

        void TickStop(float real)
        {
            if (!_slow) return;
            _stop -= real; if (_stop > 0 && Run.State == RunState.Playing) return;
            _slow = false; _stop = 0; if (Mathf.Approximately(Time.timeScale, Slow)) Time.timeScale = _normal;   // somebody else may own the clock by now
        }

        // ---------------------------------------------------------------- eating

        /// <summary>A creature went down. <paramref name="ratio"/> is its size against yours, <paramref name="gained"/> the biomass it brought.</summary>
        public void Bite(Critter c, float ratio, float gained)
        {
            var k = c.Kind; bool small = k.Brain == Brain.Morsel, hard = Hard(k); ratio = Mathf.Clamp01(ratio);
            var mouth = Player.MouthPoint; float r = Player.Radius; var dna = Palette.Of(c.Dna);
            bool feast = Meter.Bite(ratio, small);
            Fx.I.Absorb(c.Pos, mouth, Palette.Hdr(Feasting ? Gold : dna, 2.2f), small ? 3 : 4 + (int)(ratio * 8), c.Radius);
            Audio.Bite(ratio, small, Meter.Combo, hard);
            Rig.Punch(0.008f + ratio * 0.022f);
            if (!small)
            {
                Fx.I.Chomp(mouth, Player.transform.forward, c.Body.A, c.Body.B, r, 0.25f + ratio * 0.75f);
                if (hard) Fx.I.Chips(mouth, c.Body.A, c.Body.B, 3 + (int)(ratio * 6), r * 6, r * 0.16f, 0.7f); else Fx.I.Bubbles(mouth, 2 + (int)(ratio * 4), r * 0.3f, r * 0.4f);
                if (ratio > 0.62f) { HitStop(0.03f + ratio * 0.03f); Haptics.Bump(); } else Haptics.Tap();
                if (c.Elite || k.Rare) Special(c, k.Rare);
                Ordered(k.Id);
            }
            UI.Number(c.Pos + Vector3.up * c.Radius, gained, Feasting ? Gold : Color.Lerp(dna, Color.white, 0.35f), 0.75f + ratio * 0.6f);
            Say();
            if (feast) StartFeast();
        }

        /// <summary>A tree, a lamp post, a swimming pool: scenery counts for the chain, but fills the meter more slowly.</summary>
        public void Snack(Vector3 at, Dna dna, float gained)
        {
            bool feast = Meter.Bite(0.3f, false, 0.55f);
            Audio.Bite(0.3f, false, Meter.Combo, false); Haptics.Tap(); Rig.Punch(0.012f);
            UI.Number(at, gained, Feasting ? Gold : Color.Lerp(Palette.Of(dna), Color.white, 0.35f), 0.85f);
            Ordered(null); Say();
            if (feast) StartFeast();
        }

        /// <summary>One crumb of a string: the notes climb, and the last one rings and counts as a bite of the chain.</summary>
        public void Nibble(Vector3 at, Dna dna, int step, bool last)
        {
            float r = Player.Radius; var c = Feasting ? Gold : Palette.Of(dna); bool feast = Meter.Bite(last ? 0.35f : 0.1f, !last);
            Audio.Bite(0.1f, true, step, false); Fx.I.Absorb(at, Player.MouthPoint, Palette.Hdr(c, 2.2f), 1, r * 0.2f);
            if (last) { Audio.Play("star", 0.45f, 1.25f); Fx.I.Stars(Player.MouthPoint + Vector3.up * r * 0.6f, Gold, 5, r * 0.8f, r * 5); Haptics.Tap(); Rig.Punch(0.015f); Say(); }
            if (feast) StartFeast();
        }

        void Say()
        {
            var word = FeastMeter.Callout(Meter.Combo, out int tier); if (word == null || word == _said) return; _said = word;
            UI.Callout(word, Color.Lerp(Gold, Hot, tier / 7f), 0.85f + tier * 0.06f); Audio.Play("callout", 0.5f + tier * 0.05f, 1 + tier * 0.05f);
            if (tier >= 3) Fx.I.Stars(Player.transform.position + Vector3.up * Player.Radius, Gold, 5 + tier * 2, Player.Radius, Player.Radius * 6);
        }
        string _said;

        void Special(Critter c, bool rare)
        {
            float r = Player.Radius; HitStop(0.09f); Haptics.Thud();
            UI.Callout(rare ? "RARE!" : "CHAMPION!", rare ? Palette.Rarity(Rarity.Legendary) : Gold, 1f); Audio.Play("rare", 0.7f, 1);
            Fx.I.Stars(c.Pos, Gold, 10, r, r * 7); Fx.I.Ring(c.Pos, Palette.Hdr(Gold, 2.4f), r * 0.4f, r * 5, 0.5f, 0.09f);
        }

        static bool Hard(CritterKind k) => k.Dna == Dna.Alloy || k.Dna == Dna.Mineral || k == Kinds.Robot || k == Kinds.Drone;

        // ---------------------------------------------------------------- the feast

        void StartFeast()
        {
            float r = Player.Radius; var p = Player.transform.position;
            Audio.Play("feast_on", 1f, 1); Haptics.Thud(); HitStop(0.08f); Rig.Punch(-0.10f);
            Look.Flash(p + Vector3.up * r, Gold, r * 12, 3, 0.7f); UI.Flash(Gold, 0.35f);
            Fx.I.Ring(p, Palette.Hdr(Gold, 3f), r, r * 9, 0.8f, 0.07f); Fx.I.Stars(p, Gold, 16, r * 1.2f, r * 9); Fx.I.Glints(p, Palette.Hdr(Gold, 2f), 10, r * 1.6f);
            UI.FeastOn(); Tip("feast", "GOLDEN FEAST", "Everything counts double. Eat fast!");
        }

        void FeastOver() { Audio.Play("feast_off", 0.8f, 1); UI.FeastOff(); }

        // ---------------------------------------------------------------- fights

        public enum Hit { Touch, Dash, Open }

        /// <summary>Your teeth in a boss.</summary>
        public void BossBite(Vector3 at, float damage, Hit how, Color blood)
        {
            float r = Player.Radius; bool open = how == Hit.Open;
            Audio.Gulp(open ? 1f : how == Hit.Dash ? 0.8f : 0.4f, false); if (open) Audio.Play("star", 0.45f, 1);
            Fx.I.Chomp(at, Vector3.up, blood, Color.Lerp(blood, Color.white, 0.4f), r * 1.3f, open ? 1 : 0.5f);
            if (how == Hit.Touch) { Haptics.Tap(); UI.Number(at, damage, Cream, 0.9f, false); return; }
            HitStop(open ? 0.075f : 0.05f); Haptics.Bump(); Rig.Punch(open ? 0.05f : 0.03f); Rig.Shake(open ? 0.16f : 0.08f);
            if (open) { Fx.I.Stars(at, Gold, 6, r * 1.1f, r * 7); Fx.I.Ring(at, Palette.Hdr(Gold, 2.2f), r * 0.4f, r * 4, 0.35f, 0.1f); }
            UI.Number(at, damage, open ? Gold : Cream, open ? 1.7f : 1.25f, false);
            if (Meter.Fill(open ? 0.06f : 0.03f)) StartFeast();
        }

        public void Hurt(float damage)
        {
            HitStop(0.055f); Haptics.Thud();
            UI.Number(Player.transform.position + Vector3.up * Player.Radius * 1.4f, damage / Fmt.MassScale, Palette.Hex(0xFF5A6A), 1.05f, false, "-");
        }

        /// <summary>Bigger than in any run before. The trophy on the growth bar has been showing how close this was.</summary>
        public void NewRecord()
        {
            float r = Player.Radius; var p = Player.transform.position + Vector3.up * r;
            UI.Callout("NEW RECORD!", Gold, 1.35f); UI.Toast("YOUR BIGGEST RUN", "Every bite from here sets a new record.", Gold, "ui_trophy"); Audio.Play("win", 0.6f, 1.12f);
            Fx.I.Stars(p, Gold, 20, r * 1.2f, r * 9); Fx.I.Confetti(p, r, 40); Look.Flash(p, Gold, r * 12, 2.4f, 0.8f); Rig.Punch(-0.1f); Haptics.Thud();
        }

        /// <summary>One size up. Every third one is a whole new body.</summary>
        public void TierUp(bool newBody)
        {
            float r = Player.Radius; var p = Player.transform.position;
            Fx.I.Confetti(p + Vector3.up * r, r, newBody ? 46 : 22); Fx.I.Stars(p, Gold, newBody ? 18 : 9, r * 1.2f, r * 8);
            Fx.I.Ring(p, Palette.Hdr(Palette.Accent, 3.2f), r, r * 12, 1f, 0.05f); Look.Flash(p + Vector3.up * r, Palette.Accent, r * 12, 2.6f, 0.7f);
            Rig.Punch(newBody ? -0.16f : -0.10f); Rig.Shake(newBody ? 0.35f : 0.2f); Haptics.Thud(); Audio.Play("tier", 0.9f, 1);
        }

        // ---------------------------------------------------------------- hunts

        void Ordered(string id)
        {
            if (Hunt == null) return;
            bool done = Hunt.Ate(id) || Hunt.Chain(Meter.Combo); if (done) HuntOver();
        }

        void TickHunt(float dt)
        {
            if (Hunt != null || Run.ActiveBoss.Active || Run.BossComing) return;   // the boss has the floor
            if ((_huntT -= dt) > 0) return;
            _around.Clear(); float r = Player.Radius;
            foreach (var c in Eco.Live)
            {
                var k = c.Kind; if (!c.Alive || c.Digest >= 0 || k.Brain == Brain.Morsel || k.Brain == Brain.Ally || k.Brain == Brain.Predator || k.Brain == Brain.Lancer || k.Rare || k.Altitude > 0 || c.Radius >= r * k.EatRatio) continue;
                _around.TryGetValue(k, out int n); _around[k] = n + 1;
            }
            var list = new List<(string, string, int)>(); foreach (var kv in _around) list.Add((kv.Key.Id, Kinds.Plural(kv.Key), kv.Value));
            Hunt = OMX.Core.Hunt.Next(_huntN++, Run.Stage, list, _rng); Audio.Play("card", 0.7f, 1); UI.HuntNew(Hunt);
        }
        readonly Dictionary<CritterKind, int> _around = new Dictionary<CritterKind, int>();

        void HuntOver()
        {
            var h = Hunt; Hunt = null; _huntT = 6.5f; HuntsDone++; HuntEssence += h.Pay; Services.Save.essence += h.Pay; Services.Save.hunts++; Run.Track("hunt");
            float r = Player.Radius; Fx.I.Confetti(Player.transform.position + Vector3.up * r, r, 26); Audio.Play("hunt", 0.9f, 1); Haptics.Thud(); UI.HuntDone(h);
            if (Meter.Fill(1)) StartFeast();
        }

        void Toppled(Building b)
        {
            if (!b.KilledByPlayer) return;
            HitStop(0.05f); Haptics.Thud(); if (Hunt != null && Hunt.Toppled()) HuntOver();
        }

        /// <summary>You pushed against something you can't break yet: say how big you have to be.</summary>
        void TooBig(string word, float req, string sound)
        {
            Audio.Play(sound, 0.45f, Random.Range(0.9f, 1.1f)); Haptics.Tap(); if (Time.time < _tooBigT) return; _tooBigT = Time.time + 7;
            var at = Player.transform.position + Vector3.up * Player.Radius * 1.5f; UI.Pop(at, word, Cream, 0.95f, "Come back at " + Fmt.Size(Run.Stage, req * 1.02f));
        }

        /// <summary>The duck you hid behind as a hatchling is small enough to eat now. Say so once per kind; the arrow shows the way.</summary>
        void Ripened(Lost t)
        {
            if (!_ripe.Add(t.Model)) return;
            Audio.Play("ding", 0.6f, 1); UI.Toast("BIG ENOUGH!", "You can swallow that " + t.Name + " now. Follow the arrow!", Gold, t.Icon);
        }
        readonly HashSet<string> _ripe = new HashSet<string>();

        void Swallowed(Lost t)
        {
            float r = Player.Radius; var p = Player.transform.position + Vector3.up * r;
            Player.Consume(t.Value, t.Dna, t.At + Vector3.up * t.Size * 0.4f, 1);
            HuntEssence += t.Essence; Services.Save.essence += t.Essence;
            HitStop(0.08f); Haptics.Thud(); Rig.Punch(-0.08f); Rig.Shake(0.25f); Audio.Play(t.Thud, 1, 0.9f); Audio.Play("rare", 0.55f, 1.1f);
            Fx.I.Stars(p, Gold, 14, r * 1.2f, r * 8); Fx.I.Ring(Player.transform.position, Palette.Hdr(Gold, 2.4f), r, r * 7, 0.6f, 0.07f); Fx.I.Bubbles(p, 12, r * 0.4f, r);
            UI.Toast(t.Title, "+" + t.Essence + " essence. " + t.Line, Gold, t.Icon);
        }

        // ---------------------------------------------------------------- voices

        static readonly Dictionary<CritterKind, string> Voices = new Dictionary<CritterKind, string>
        {
            { Kinds.Townsfolk, "eek" }, { Kinds.Car, "honk" }, { Kinds.Truck, "honk" }, { Kinds.Cow, "moo" }, { Kinds.Sheep, "baa" }, { Kinds.Pig, "oink" }, { Kinds.Chicken, "cluck" },
            { Kinds.Dog, "bark" }, { Kinds.Elephant, "toot" }, { Kinds.Robot, "bleep" }, { Kinds.Whale, "whale" },
        };

        void Yelp(Critter c)
        {
            if (Time.time < _voiceT || !Voices.TryGetValue(c.Kind, out var id)) return; _voiceT = Time.time + 0.25f;
            Audio.At(id, c.Pos, 0.7f, Random.Range(0.92f, 1.12f)); UI.Pop(c.Pos + Vector3.up * c.Radius * 2, "!", Palette.Hex(0xFFF0A0), 0.9f);
        }

        // ---------------------------------------------------------------- one-time tips

        /// <summary>Explain a thing the first time it happens, and never again.</summary>
        public void Tip(string id, string title, string line, string icon = null, Color? tint = null)
        {
            var seen = Services.Save.hints; if (seen.Contains(id)) return; seen.Add(id); UI.Toast(title, line, tint ?? Gold, icon);
        }

        // ---------------------------------------------------------------- every frame

        void Update()
        {
            float real = Mathf.Min(0.1f, Time.unscaledDeltaTime), dt = Time.deltaTime; TickStop(real);
            bool playing = Run.State == RunState.Playing, inRun = playing || Run.State == RunState.BossIntro || Run.State == RunState.Evolving || Run.State == RunState.Paused;
            if (playing && dt > 0)
            {
                int chain = Meter.Combo; var ended = Meter.Tick(dt);
                if (ended == FeastMeter.Ended.Feast) FeastOver();
                if (chain > 0 && Meter.Combo == 0) { _said = null; UI.ChainOver(chain); }
                TickHunt(dt);
                if (Feasting && (_glintT -= dt) <= 0) { _glintT = 0.07f; Fx.I.Glints(Player.transform.position, Palette.Hdr(Gold, 1.8f), 1, Player.Radius * 1.3f); }
                bool open = Run.ActiveBoss.Active && Run.ActiveBoss.Exposed;
                if (open && !_wasOpen) { UI.Callout("BITE NOW!", Gold, 1.05f); Audio.Play("star", 0.8f, 1); }
                _wasOpen = open;
                if (Meter.Meter > 0.45f) Tip("meter", "KEEP EATING", "Fill the gold bar to start a feast");
                if (Run.Stage == 1 && Player.Body.Fear > 0.4f) Tip("danger", "WATCH OUT!", "A red ring means: bigger than you. Swim away!", "ui_alert", Palette.Danger);
                if (Run.RunTime > 16 && Player.Dashes == 0) Tip("dash", "TRY A DASH", Bootstrap.IsMobileLike ? "Tap the orange button to shoot forward." : "Press SPACE to shoot forward.", "ui_dash");
            }
            _feast = Mathf.MoveTowards(_feast, inRun && Feasting ? 1 : 0, real * 3);
            Look.I.Feast = _feast; Player.Body.Feast = _feast;
            Audio.Feast = inRun && Feasting; Audio.Heat = inRun ? Mathf.Clamp01((Meter.Combo - 3) / 18f) : 0;
        }
    }
}
