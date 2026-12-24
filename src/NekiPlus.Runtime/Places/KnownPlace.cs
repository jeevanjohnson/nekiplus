namespace NekiPlus.Runtime.Places
{
    // A player's score on a map and its real place among all players.
    public sealed class KnownPlace
    {
        public KnownPlace(long points, int place)
        {
            Points = points;
            Place = place;
        }

        public long Points { get; }

        public int Place { get; }
    }
}
