using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace NekiPlus.Runtime.Ranks
{
    // The text neki's rank server sends:
    // {"pp":2823.41,"rank":344933,"exact":false,"between":[{"pp":2823.44,"rank":344929}, ...]}
    // neki itself reads only the first "rank" in it.
    public static class RankAnswer
    {
        private static readonly Regex Rank = new Regex("\"rank\"\\s*:\\s*0*[1-9]");

        private static readonly Regex Between = new Regex("\"between\"\\s*:\\s*\\[([^\\]]*)\\]");

        private static readonly Regex Point = new Regex(
            "\"pp\"\\s*:\\s*([0-9.]+)\\s*,\\s*\"rank\"\\s*:\\s*([0-9]+)");

        public static bool HasRank(string? answer)
        {
            return answer != null && Rank.IsMatch(answer);
        }

        public static string Of(int rank)
        {
            return "{\"rank\":" + rank.ToString(CultureInfo.InvariantCulture) + "}";
        }

        // Players with equal pp have ranks next to each other; the best one stands for them all.
        public static List<RankPoint> PointsIn(string answer, string mode, long seen)
        {
            return Point.Matches(Between.Match(answer).Groups[1].Value)
                .Cast<Match>()
                .Select(match => ReadPoint(match, mode, seen))
                .Where(point => point.MakesSense)
                .GroupBy(point => point.Pp)
                .Select(samePp => samePp.OrderBy(point => point.Rank).First())
                .ToList();
        }

        private static RankPoint ReadPoint(Match match, string mode, long seen)
        {
            CultureInfo plain = CultureInfo.InvariantCulture;
            double.TryParse(match.Groups[1].Value, NumberStyles.AllowDecimalPoint, plain, out double pp);
            int.TryParse(match.Groups[2].Value, NumberStyles.None, plain, out int rank);
            return new RankPoint { Mode = mode, Pp = pp, Rank = rank, Seen = seen };
        }
    }
}
