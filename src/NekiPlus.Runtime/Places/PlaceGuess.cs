using System;

namespace NekiPlus.Runtime.Places
{
    // A straight line between a better and a worse score whose places are known.
    public static class PlaceGuess
    {
        public const int BestUnlisted = 101;

        public static int Between(PlaceQuestion question, KnownPlace better, KnownPlace worse)
        {
            double share = better.Points == worse.Points
                ? 0
                : (double)(better.Points - question.Points) / (better.Points - worse.Points);
            double place = better.Place + share * (worse.Place - better.Place);
            return Math.Max(BestUnlisted, Math.Min(question.Total, Rounded(place)));
        }

        public static string Text(int place, int total)
        {
            return string.Format("#{0:#,0} of {1:#,0}", place, total);
        }

        // More than two digits would look exact.
        private static int Rounded(double place)
        {
            double step = Math.Pow(10, Math.Max(0, Math.Floor(Math.Log10(Math.Max(1, place))) - 1));
            return (int)(Math.Round(place / step) * step);
        }
    }
}
