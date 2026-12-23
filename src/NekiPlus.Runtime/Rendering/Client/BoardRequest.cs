using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Client
{
    public static class BoardRequest
    {
        // osu! gives no more than 100 scores.
        private const string TopScores =
            "https://osu.ppy.sh/api/v2/beatmaps/{0}/scores"
            + "?mode={1}&limit=100&legacy_only=1";

        private static readonly string[] Modes =
        {
            "osu", "taiko", "fruits", "mania",
        };

        public static string Mode(int mode)
        {
            return Modes[mode];
        }

        public static string Url(
            int beatmapId, int mode, IEnumerable<string>? mods)
        {
            string address = string.Format(CultureInfo.InvariantCulture,
                TopScores, beatmapId, Mode(mode));
            return address + string.Concat(
                (mods ?? new string[0]).Select(mod => "&mods[]=" + mod));
        }
    }
}
