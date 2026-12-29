using System;

namespace OMX.Core
{
    /// <summary>
    /// Bite chains and the feast. Every bite inside a short window lengthens the chain; bites fill a meter, chains fill it faster,
    /// and a full meter turns into a few golden seconds in which you are quicker, pull food in and everything is worth double.
    /// Pure numbers, so tests can hold the pacing (a first feast after roughly a minute of steady eating).
    /// </summary>
    public sealed class FeastMeter
    {
        public const float FeastSeconds = 8f, LongestFeast = 14f, BiteExtends = 0.14f;
        /// <summary>What a feast does.</summary>
        public const float FeastBiomass = 2f, FeastSpeed = 1.22f, FeastArmor = 0.5f, FeastPull = 2.2f;

        public int Combo { get; private set; }
        public int Best { get; private set; }
        /// <summary>0..1 toward the next feast.</summary>
        public float Meter { get; private set; }
        /// <summary>Seconds of feast left.</summary>
        public float Feast { get; private set; }
        public int Feasts { get; private set; }
        float _left, _spent;

        public bool Feasting => Feast > 0;
        /// <summary>How long the next bite may take before the chain breaks: long chains ask for a little more haste.</summary>
        public static float Window(int combo) => Math.Max(1f, 1.9f - combo * 0.014f);
        /// <summary>1 right after a bite, 0 when the chain breaks.</summary>
        public float Combo01 => Combo == 0 ? 0 : Math.Max(0, Math.Min(1, _left / Window(Combo)));
        /// <summary>What the HUD draws: the meter filling, or the feast running out.</summary>
        public float Shown => Feasting ? Math.Min(1, Feast / FeastSeconds) : Meter;

        public static float Gain(float sizeRatio, bool small, int combo) =>
            (small ? 0.002f : 0.0055f + 0.011f * Math.Max(0, Math.Min(1, sizeRatio))) * (1 + Math.Min(combo, 30) * 0.02f);

        public void Reset() { Combo = 0; Best = 0; Meter = 0; Feast = 0; Feasts = 0; _left = 0; _spent = 0; }

        /// <summary>Something was eaten. Droplets (small) keep a chain alive without counting. Returns true when this bite starts a feast.</summary>
        public bool Bite(float sizeRatio, bool small, float gainMul = 1)
        {
            if (!small) { Combo++; Best = Math.Max(Best, Combo); }
            if (Combo > 0) _left = Window(Combo);
            if (Feasting)
            {
                float add = Math.Min(small ? BiteExtends * 0.4f : BiteExtends, LongestFeast - FeastSeconds - _spent);
                if (add > 0) { Feast += add; _spent += add; }
                return false;
            }
            return Fill(Gain(sizeRatio, small, Combo) * gainMul);
        }

        /// <summary>Add to the meter directly (hurting a boss, finishing a hunt).</summary>
        public bool Fill(float amount)
        {
            if (Feasting) return false;
            Meter = Math.Min(1, Meter + amount);
            if (Meter < 1) return false;
            Meter = 0; Feast = FeastSeconds; _spent = 0; Feasts++;
            return true;
        }

        public enum Ended { Nothing, Chain, Feast }

        public Ended Tick(float dt)
        {
            var r = Ended.Nothing;
            if (Feast > 0) { Feast -= dt; if (Feast <= 0) { Feast = 0; r = Ended.Feast; } }
            if (Combo > 0) { _left -= dt * (Feasting ? 0.6f : 1f); if (_left <= 0) { Combo = 0; if (r == Ended.Nothing) r = Ended.Chain; } }
            return r;
        }

        // ---------------------------------------------------------------- what a chain says

        static readonly (int at, string say)[] Words = { (5, "YUM!"), (12, "TASTY!"), (22, "DELICIOUS!"), (35, "RAVENOUS!"), (52, "INSATIABLE!"), (75, "UNSTOPPABLE!"), (105, "LEGENDARY!"), (150, "OMNIVORE!") };

        /// <summary>The word for exactly this chain length, or null. Tier 0.. grows with it.</summary>
        public static string Callout(int combo, out int tier)
        {
            for (int i = 0; i < Words.Length; i++) if (Words[i].at == combo) { tier = i; return Words[i].say; }
            tier = Words.Length - 1;
            return combo > 150 && combo % 50 == 0 ? "OMNIVORE!" : null;
        }

        /// <summary>A small thank-you on the results card for the longest chain of the run.</summary>
        public static int Essence(int best) => best < 20 ? 0 : Math.Min(60, best / 4);
    }
}
