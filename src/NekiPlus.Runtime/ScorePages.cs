using System.Globalization;

namespace NekiPlus.Runtime
{
    // The osu! web pages behind a leaderboard row. There is no page when neki does not know the id.
    public static class ScorePages
    {
        private const string Site = "https://osu.ppy.sh";

        private static readonly string[] ModeNames = { "osu", "taiko", "fruits", "mania" };

        // neki's score ids are the old kind, which repeat across modes, so the page needs the mode too.
        public static string? OfScore(INekiScore score)
        {
            string? mode = ModeName(score);
            return score.OnlineId > 0 && mode != null
                ? $"{Site}/scores/{mode}/{Digits(score.OnlineId)}"
                : null;
        }

        public static string? OfPlayer(INekiScore score)
        {
            string? mode = ModeName(score);
            return score.PlayerId > 0 && mode != null
                ? $"{Site}/users/{Digits(score.PlayerId)}/{mode}"
                : null;
        }

        private static string? ModeName(INekiScore score)
        {
            bool isKnown = score.Mode >= 0 && score.Mode < ModeNames.Length;
            return isKnown ? ModeNames[score.Mode] : null;
        }

        private static string Digits(long id)
        {
            return id.ToString(CultureInfo.InvariantCulture);
        }
    }
}
