using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace NekiPlus.Runtime.Places
{
    // The two osu! API calls behind a guess: the top 100 with some mods, and one player's place on the map.
    public static class PlaceRequest
    {
        private const string TopWithMods =
            "https://osu.ppy.sh/api/v2/beatmaps/{0}/scores?mode={1}&limit=100&legacy_only=1{2}";

        private const string PlaceOfPlayer =
            "https://osu.ppy.sh/api/v2/beatmaps/{0}/scores/users/{1}?mode={2}&legacy_only=1";

        private static readonly Regex ListedScore = new Regex(
            "\"score\":(\\d+).*?\"user_id\":(\\d+)", RegexOptions.Singleline);

        private static readonly Regex Place = new Regex("\"position\":(\\d+)");
        private static readonly Regex Points = new Regex("\"score\":(\\d+)");

        public static string TopUrl(PlaceQuestion question, string[] mods)
        {
            string chosen = string.Concat(mods.Select(mod => "&mods[]=" + mod));
            return string.Format(
                CultureInfo.InvariantCulture, TopWithMods, question.BeatmapId, question.Mode, chosen);
        }

        public static string PlaceUrl(PlaceQuestion question, long playerId)
        {
            return string.Format(
                CultureInfo.InvariantCulture, PlaceOfPlayer, question.BeatmapId, playerId, question.Mode);
        }

        public static List<PlayerScore> ReadTop(string answer)
        {
            return ListedScore.Matches(answer)
                .Cast<Match>()
                .Select(match => new PlayerScore(Number(match.Groups[2]), Number(match.Groups[1])))
                .ToList();
        }

        public static KnownPlace? ReadPlace(string answer)
        {
            long place = Number(Place.Match(answer).Groups[1]);
            long points = Number(Points.Match(answer).Groups[1]);
            return place > 0 && place <= int.MaxValue && points > 0 ? new KnownPlace(points, (int)place) : null;
        }

        private static long Number(Group digits)
        {
            long.TryParse(digits.Value, NumberStyles.None, CultureInfo.InvariantCulture, out long number);
            return number;
        }
    }
}
