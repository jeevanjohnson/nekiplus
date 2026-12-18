namespace NekiPlus.Runtime
{
    public static class MapStatus
    {
        private const int Ranked = 4;
        private const int Approved = 5;

        public static bool GivesPp(int status)
        {
            return status == Ranked || status == Approved;
        }

        // Ranked, approved, qualified and loved maps have an online leaderboard; pending, graveyard and WIP maps do not.
        public static bool HasLeaderboard(int status, int beatmapId)
        {
            return status >= Ranked && beatmapId > 0;
        }
    }
}
