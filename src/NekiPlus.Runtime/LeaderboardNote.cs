namespace NekiPlus.Runtime
{
    // The grey line under the leaderboard rows, or in neki's "no scores" spot when there are none.
    public static class LeaderboardNote
    {
        public static string? UnderRows(
            bool friends,
            int beatmapId,
            bool byPp,
            int ranking,
            int mapStatus,
            int rowCount)
        {
            if (RankingChoice.IsFriendBoard(friends, ranking))
            {
                return FriendRanking.SharedNote(beatmapId);
            }
            return PpOrder.Applies(byPp, ranking, mapStatus) ? PpOrder.Note(rowCount) : null;
        }

        public static string? WhenEmpty(bool friends, int beatmapId, int ranking)
        {
            return RankingChoice.IsFriendBoard(friends, ranking) ? FriendRanking.SharedNote(beatmapId) : null;
        }
    }
}
