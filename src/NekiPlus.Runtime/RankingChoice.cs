namespace NekiPlus.Runtime
{
    // The rankings nekiplus adds to: neki's Global and Global (Selected Mods).
    public static class RankingChoice
    {
        public const int Top = 1;
        public const int SelectedMods = 2;

        private const int PpOffset = 100;
        private const int FriendOffset = 200;

        public static bool HasPpTwin(int ranking)
        {
            return ranking == Top || ranking == SelectedMods;
        }

        public static bool IsFriendBoard(bool friends, int ranking)
        {
            return friends && HasPpTwin(ranking);
        }

        // neki keeps a map's online scores with the ranking they were fetched for and reuses them when it matches,
        // so a friend board is tagged as its own ranking.
        public static int FetchedAs(int ranking, bool byPp, bool friends)
        {
            if (!IsFriendBoard(friends, ranking))
            {
                return ranking;
            }
            return ranking + FriendOffset + (byPp ? PpOffset : 0);
        }
    }
}
