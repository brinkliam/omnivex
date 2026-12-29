using System;

namespace OMX.Core
{
    /// <summary>
    /// Keeps every world about as long as it was made to be. How fast a creature can grow depends on its powers, on luck and on how full the world is, and the
    /// difference between two runs is more than tenfold: left alone, a strong creature empties a world in twenty seconds and stands there bigger than the boss.
    /// So growth is measured against a par time. Up to par every bite counts in full. Above it bites are worth less and less (skill and good powers still win,
    /// by a little), and once the boss is due there is hardly anything left to gain: the fight happens at the size it was built for.
    /// Everything that promises growth in so many words (feasts, growth powers, the lab, a boost) comes on top and is never cut.
    /// </summary>
    public sealed class GrowthPace
    {
        /// <summary>Seconds from the arrival in a world to its boss for somebody who eats well and has no growth bonus at all. Feasts and powers make it about 160 (more of them in the later worlds, so those have a longer par).</summary>
        public static readonly float[] Par = { 250, 250, 290, 300, 380, 460 };
        const float Memory = 9, Squeeze = 0.82f;

        float _rate;   // appetite: how much of a world is being eaten per second, before the limit
        /// <summary>How fast the last seconds were compared to par (1 = right on it).</summary>
        public float Appetite(int stage) => _rate * Par[Clamp(stage)];

        /// <summary>No limits: the boss is beaten and lies there in pieces. That meal counts in full.</summary>
        public bool Free;
        public void Reset() { _rate = 0; Free = false; }
        public void Tick(float dt) { if (dt > 0) _rate *= (float)Math.Exp(-dt / Memory); }

        /// <summary>How far along a world is, 0 on arrival and 1 when its boss is due. Growth is measured in ratios: from 5 to 10 is as much as from 50 to 100.</summary>
        public static float Progress(int stage, float biomass)
        {
            stage = Clamp(stage); double from = Stages.StartBiomass[stage] + 8; return (float)(Math.Log((Math.Max(0, biomass) + 8) / from) / Math.Log((Stages.BossAt[stage] + 8) / from));
        }

        /// <summary>The share of a meal that counts. Call it once for each meal, with what the meal would be worth.</summary>
        public float Share(int stage, float biomass, float gain)
        {
            stage = Clamp(stage); if (gain <= 0 || Free) return 1;
            float was = _rate * Par[stage]; _rate += (Progress(stage, biomass + gain) - Progress(stage, biomass)) / Memory; float now = _rate * Par[stage];
            // the average over the meal, so one big catch after a quiet minute is a big catch and not a rounding error
            float share = now - was < 1e-4f ? (now > 1 ? (float)Math.Pow(now, -Squeeze) : 1) : (Counted(now) - Counted(was)) / (now - was), over = biomass / Stages.BossAt[stage];
            // the pond spans a far wider range of sizes than the other worlds, so its lid has to be that much firmer
            return over > 1 ? share * (float)Math.Pow(over, -4.5 * Math.Log((Stages.BossAt[stage] + 8) / (Stages.StartBiomass[stage] + 8.0))) : share;
        }

        /// <summary>How much of an appetite counts: all of it up to par, less and less of what is on top.</summary>
        static float Counted(float fast) => fast <= 1 ? fast : 1 + ((float)Math.Pow(fast, 1 - Squeeze) - 1) / (1 - Squeeze);

        static int Clamp(int stage) => Math.Max(1, Math.Min(Stages.Count, stage));
    }
}
