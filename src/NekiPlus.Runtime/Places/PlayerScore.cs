namespace NekiPlus.Runtime.Places
{
    public sealed class PlayerScore
    {
        public PlayerScore(long playerId, long points)
        {
            PlayerId = playerId;
            Points = points;
        }

        public long PlayerId { get; }

        public long Points { get; }
    }
}
