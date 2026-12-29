using System;
using System.Globalization;

namespace OMX.Core
{
    /// <summary>Numbers as the player sees them: how big you are, in real units, and biomass in round points.</summary>
    public static class Fmt
    {
        /// <summary>The rules count small (a first bite is worth 0.3); the screen shows thirty times that.</summary>
        public const float MassScale = 30f;
        /// <summary>
        /// Every word in the game is English, so numbers and dates are too, whatever language the phone speaks: 12,345 and 2026-12-29, never
        /// 12.345 or the year 2569. Saves and daily rewards are written with them. Called once, before anything else.
        /// </summary>
        public static void SpeakEnglish() { CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture; }

        public static int Points(float biomass) => (int)Math.Round(biomass * MassScale);
        public static string Mass(float biomass) => Points(biomass).ToString("N0", CultureInfo.InvariantCulture);

        // per stage: creature radius and body length (metres) on arrival and at the end; in between growth is even in ratio, so every bite shows
        static readonly double[,] Range = { { 0, 0, 0, 0 }, { 0.5, 0.0002, 3.0, 0.06 }, { 2.4, 6, 4.3, 45 }, { 2.4, 60, 4.3, 420 }, { 2.4, 9.0e4, 4.05, 2.6e6 }, { 2.4, 1.2e7, 4.0, 1.4e9 } };

        /// <summary>Your length in metres: a speck of 0.2 mm in the pond, a car-eater in town, wider than a planet in the end.</summary>
        public static double Metres(int stage, float radius)
        {
            stage = Math.Max(1, Math.Min(5, stage)); double r0 = Range[stage, 0], s0 = Range[stage, 1], r1 = Range[stage, 2], s1 = Range[stage, 3];
            double u = Math.Log(Math.Max(0.05, radius) / r0) / Math.Log(r1 / r0); return s0 * Math.Pow(s1 / s0, Math.Max(-0.2, u));
        }

        public static string Size(int stage, float radius) => Length(Metres(stage, radius));

        /// <summary>Three figures and a unit that suits them: 0.24 mm, 3.1 cm, 27.5 m, 1,240 km.</summary>
        public static string Length(double m)
        {
            if (m < 0.01) return Three(m * 1000) + " mm";
            if (m < 1) return Three(m * 100) + " cm";
            if (m < 1000) return Three(m) + " m";
            if (m < 1e9) return Three(m / 1000) + " km";
            if (m < 1e12) return Three(m / 1e9) + " million km";
            if (m < 1e15) return Three(m / 1e12) + " billion km";
            return Three(m / 9.461e15) + " light years";
        }

        static string Three(double v) => v.ToString(v < 10 ? "0.00" : v < 100 ? "0.0" : "N0", CultureInfo.InvariantCulture);
    }
}
