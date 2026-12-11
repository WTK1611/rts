// Port of the time/season logic from shared/protocol.ts.
// Times in seconds since server start; a day = 240 s, a season = 4 days.
using System;

namespace JaegerUndSammler.Core
{
    public enum Season : byte { Spring, Summer, Autumn, Winter }

    public enum DayPhase : byte { Morning, Noon, Afternoon, Night }

    public struct PhaseLengths
    {
        public double morning, noon, afternoon, night, sunsetAt;
    }

    public static class GameClock
    {
        public static double MorningLenSec = 50;
        public static double NoonLenSec = 30;
        public static double AfternoonLenSec = 40;
        public static double NightLenSec = 120;
        public static double DayLengthSec => MorningLenSec + NoonLenSec + AfternoonLenSec + NightLenSec;

        public const int SeasonLenDays = 4;
        public const int YearLenDays = SeasonLenDays * 4;
        public const int FullMoonPeriodDays = 4;

        static int Mod(int a, int m) => ((a % m) + m) % m;

        public static int DayIndexAt(double timeSec) => (int)Math.Floor(timeSec / DayLengthSec);

        public static Season SeasonAt(double timeSec)
        {
            int idx = Mod(DayIndexAt(timeSec), YearLenDays);
            return (Season)(idx / SeasonLenDays);
        }

        public static int DayOfSeasonAt(double timeSec) => Mod(DayIndexAt(timeSec), YearLenDays) % SeasonLenDays + 1;

        public static int YearAt(double timeSec) => (int)Math.Floor((double)DayIndexAt(timeSec) / YearLenDays) + 1;

        public static double SeasonNightFactor(Season s) =>
            s == Season.Summer ? 0.5 : s == Season.Winter ? 1.6 : 1.0;

        public static PhaseLengths PhaseLengthsFor(Season season)
        {
            double baseDaylight = MorningLenSec + NoonLenSec + AfternoonLenSec;
            double total = baseDaylight + NightLenSec;
            double maxNight = total * 0.9, minNight = total * 0.1;
            double night = Math.Min(maxNight, Math.Max(minNight, NightLenSec * SeasonNightFactor(season)));
            double daylight = total - night;
            double ratio = baseDaylight > 0 ? daylight / baseDaylight : 0;
            var p = new PhaseLengths
            {
                morning = MorningLenSec * ratio,
                noon = NoonLenSec * ratio,
                afternoon = AfternoonLenSec * ratio,
                night = night,
            };
            p.sunsetAt = p.morning + p.noon + p.afternoon;
            return p;
        }

        public static double TimeOfDay(double timeSec)
        {
            double d = DayLengthSec;
            return ((timeSec % d) + d) % d;
        }

        public static DayPhase PhaseAt(double timeSec)
        {
            double t = TimeOfDay(timeSec);
            var p = PhaseLengthsFor(SeasonAt(timeSec));
            if (t < p.morning) return DayPhase.Morning;
            if (t < p.morning + p.noon) return DayPhase.Noon;
            if (t < p.sunsetAt) return DayPhase.Afternoon;
            return DayPhase.Night;
        }

        public static bool IsFullMoonNight(double timeSec) =>
            PhaseAt(timeSec) == DayPhase.Night && Mod(DayIndexAt(timeSec), FullMoonPeriodDays) == 0;

        /// <summary>
        /// Sun arc for rendering: 0 = sunrise, 0.5 = zenith, 1 = sunset while it is day;
        /// at night -1..-0 (moon arc). Daylight is the morning+noon+afternoon window.
        /// </summary>
        public static double SunArc(double timeSec)
        {
            double t = TimeOfDay(timeSec);
            var p = PhaseLengthsFor(SeasonAt(timeSec));
            if (t < p.sunsetAt) return t / p.sunsetAt;
            return -((t - p.sunsetAt) / p.night);
        }

        /// <summary>Start of the given season in game time (for demo jumps).</summary>
        public static double SeasonStart(Season s, int year = 1) =>
            ((year - 1) * YearLenDays + (int)s * SeasonLenDays) * DayLengthSec;

        public static string SeasonNameDe(Season s) =>
            s == Season.Spring ? "Frühling" : s == Season.Summer ? "Sommer" : s == Season.Autumn ? "Herbst" : "Winter";

        public static string PhaseNameDe(DayPhase p) =>
            p == DayPhase.Morning ? "Morgen" : p == DayPhase.Noon ? "Mittag" : p == DayPhase.Afternoon ? "Nachmittag" : "Nacht";
    }
}
