using System;
using System.Globalization;

namespace NekiPlus.Runtime.Rendering.Client
{
    public static class TimeText
    {
        private const double SecondsPerMinute = 60.0;

        public static string Clock(int songMs)
        {
            TimeSpan time = Positive(songMs);
            return string.Format(CultureInfo.InvariantCulture,
                "{0}:{1:00}", (int)time.TotalMinutes, time.Seconds);
        }

        public static string ExactClock(int songMs)
        {
            return Clock(songMs) + string.Format(
                CultureInfo.InvariantCulture,
                ".{0:000}", Positive(songMs).Milliseconds);
        }

        public static string About(double seconds)
        {
            if (seconds < SecondsPerMinute)
            {
                return "≈ " + Math.Max(1, (int)Math.Ceiling(seconds))
                    + " sec";
            }
            return "≈ " + (int)Math.Round(seconds / SecondsPerMinute)
                + " min";
        }

        private static TimeSpan Positive(int songMs)
        {
            return TimeSpan.FromMilliseconds(Math.Max(0, songMs));
        }
    }
}
