using System.Globalization;

namespace NekiPlus.Runtime.Places
{
    // Where would this score stand on this map, among all players with a score there?
    public sealed class PlaceQuestion
    {
        private static readonly string[] ModeNames = { "osu", "taiko", "fruits", "mania" };

        public PlaceQuestion(int beatmapId, int mode, long points, int total, KnownPlace lastListed)
        {
            BeatmapId = beatmapId;
            Mode = mode >= 0 && mode < ModeNames.Length ? ModeNames[mode] : ModeNames[0];
            Points = points;
            Total = total;
            LastListed = lastListed;
        }

        public int BeatmapId { get; }

        public string Mode { get; }

        public long Points { get; }

        public int Total { get; }

        // The score at place 100, the last one osu! shows.
        public KnownPlace LastListed { get; }

        public string Key => string.Join(
            "|",
            BeatmapId.ToString(CultureInfo.InvariantCulture),
            Mode,
            Points.ToString(CultureInfo.InvariantCulture));
    }
}
