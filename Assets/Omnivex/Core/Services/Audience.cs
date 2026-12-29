using System;

namespace OMX.Core
{
    /// <summary>Child: under 13. Young teen: 13-15 (below the EU age of consent in some countries). Teen: 16-17. Unknown: not asked yet.</summary>
    public enum AgeBand { Unknown, Child, YoungTeen, Teen, Adult }

    /// <summary>
    /// The age question. A birthday goes in, an age group comes out, and only the group and the day of the question are kept,
    /// on this device. Players grow up, so the question comes back once a year.
    /// </summary>
    public static class Ages
    {
        public const int AskAgainDays = 365;

        public static AgeBand BandFor(int age) => age < 13 ? AgeBand.Child : age < 16 ? AgeBand.YoungTeen : age < 18 ? AgeBand.Teen : AgeBand.Adult;

        /// <summary>Whole years on <paramref name="today"/>, or -1 when that day never existed, lies ahead or is over 120 years ago.</summary>
        public static int AgeOn(int year, int month, int day, DateTime today)
        {
            if (year < 1000 || year > 9999 || month < 1 || month > 12 || day < 1 || day > DateTime.DaysInMonth(year, month)) return -1;
            if (new DateTime(year, month, day) > today.Date) return -1;
            bool had = today.Month > month || (today.Month == month && today.Day >= day);
            int age = today.Year - year - (had ? 0 : 1);
            return age <= 120 ? age : -1;
        }

        public static AgeBand Get(SettingsData s, DateTime now)
        {
            if (s.ageBand < (int)AgeBand.Child || s.ageBand > (int)AgeBand.Adult) return AgeBand.Unknown;
            int since = Day(now) - s.ageDay;
            return since < 0 || since >= AskAgainDays ? AgeBand.Unknown : (AgeBand)s.ageBand;
        }

        public static void Set(SettingsData s, AgeBand band, DateTime now) { s.ageBand = (int)band; s.ageDay = Day(now); }

        static int Day(DateTime t) => (int)(t.Date - new DateTime(2020, 1, 1)).TotalDays;
    }

    /// <summary>What the ad network is told about a player before the first request.</summary>
    public enum AdTreatment { Child, UnderConsentAge, Teen, None }

    /// <summary>
    /// How a player of a given age is treated: the one table for ads, consent, statistics and the shop. Change the rules here only.
    /// The rules are the same in all our games; the reasons are in docs/MONETIZATION.md.
    /// </summary>
    public sealed class Audience
    {
        /// <summary>Reward videos one session may hold for a player who gets them at all.</summary>
        public const int MaxRewardAds = 12;

        public AgeBand Band { get; private set; }
        /// <summary>False: nothing is requested from an ad network, not even a harmless ad.</summary>
        public bool Ads { get; private set; }
        /// <summary>0: no reward ad is offered and none is requested. Whatever a reward ad would give must then never be needed to go on.</summary>
        public int RewardAds { get; private set; }
        public AdTreatment Treatment { get; private set; } = AdTreatment.Child;
        public string MaxRating { get; private set; } = "G";
        /// <summary>Old enough to be asked about statistics. Anyone younger is never asked and nothing is recorded.</summary>
        public bool AsksConsent { get; private set; }
        public bool MayPersonalize { get; private set; }
        public bool Shop { get; private set; }

        /// <summary>
        /// The typed birthday and the store's age signal together. The signal can only take away: if it says "younger", there are no
        /// ads at all and the younger age counts everywhere. It never brings more ads or other ones (Google forbids that).
        /// </summary>
        public static Audience For(AgeBand typed, AgeBand signal = AgeBand.Unknown)
        {
            bool younger = typed != AgeBand.Unknown && signal != AgeBand.Unknown && signal < typed;
            var a = new Audience { Band = younger ? signal : typed };
            switch (a.Band)
            {
                case AgeBand.Adult: a.Ads = true; a.RewardAds = MaxRewardAds; a.Treatment = AdTreatment.None; a.MaxRating = "PG"; a.AsksConsent = a.MayPersonalize = a.Shop = true; break;
                case AgeBand.Teen: a.Ads = true; a.RewardAds = MaxRewardAds; a.Treatment = AdTreatment.Teen; a.MaxRating = "PG"; a.AsksConsent = a.Shop = true; break;
                case AgeBand.YoungTeen: a.Ads = true; a.RewardAds = MaxRewardAds; a.Treatment = AdTreatment.UnderConsentAge; a.MaxRating = "PG"; a.Shop = true; break;
                case AgeBand.Child: a.Ads = true; break;   // breaks between runs only, rated G, never personal
            }
            if (younger) { a.Ads = false; a.RewardAds = 0; a.MayPersonalize = false; }
            return a;
        }
    }

    /// <summary>
    /// New players get to love the game first: no ads, no questions and no shop until they have played a little. It counts once, over
    /// all days, not at every start.
    /// </summary>
    public static class FirstAds
    {
        public const int Runs = 2, AskRuns = 1;
        public const float Seconds = 240, AskSeconds = 150;

        /// <summary>The first ad may come: two finished runs and four minutes of play.</summary>
        public static bool Open(SaveData s) => s.runs >= Runs && s.playSeconds >= Seconds;

        /// <summary>Time for the age question. One step before the first ad, so that ad can load; always between two runs.</summary>
        public static bool AskAge(SaveData s, DateTime now) =>
            Ages.Get(s.settings, now) == AgeBand.Unknown && (s.runs > AskRuns || (s.runs == AskRuns && s.playSeconds >= AskSeconds));
    }
}
