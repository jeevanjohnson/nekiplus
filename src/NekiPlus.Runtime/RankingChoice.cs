namespace NekiPlus.Runtime
{
    // A dropdown pick is neki's own ranking plus offsets for the pp and friend twins.
    public static class RankingChoice
    {
        public const int Top = 1;
        public const int SelectedMods = 2;

        private const int PpOffset = 100;
        private const int FriendOffset = 200;

        public static int Pick(int ranking, bool byPp, bool friends)
        {
            int pick = ranking;
            if (byPp)
            {
                pick += PpOffset;
            }
            if (friends)
            {
                pick += FriendOffset;
            }
            return pick;
        }

        public static int PpTwin(int ranking)
        {
            return Pick(ranking, byPp: true, friends: false);
        }

        public static bool IsPp(int pick)
        {
            return pick % FriendOffset >= PpOffset;
        }

        public static bool IsFriend(int pick)
        {
            return pick >= FriendOffset;
        }

        public static int Base(int pick)
        {
            return pick % PpOffset;
        }

        public static bool HasPpTwin(int ranking)
        {
            return ranking == Top || ranking == SelectedMods;
        }

        public static bool IsFriendBoard(bool friends, int ranking)
        {
            return friends && HasPpTwin(ranking);
        }

        public static int Shown(int ranking, bool byPp, bool friends, bool ppEntriesShown)
        {
            if (!HasPpTwin(ranking))
            {
                return ranking;
            }
            return Pick(ranking, byPp && ppEntriesShown, friends);
        }

        // neki keeps a map's online scores with the ranking they were fetched for and reuses them when it matches,
        // so a friend board is tagged as its own ranking.
        public static int FetchedAs(int ranking, bool byPp, bool friends)
        {
            return IsFriendBoard(friends, ranking) ? Pick(ranking, byPp, friends: true) : ranking;
        }

        // Global boards share one answer, so a pp switch there only re-sorts; friend boards pick other scores.
        public static bool OnlyResorts(int pick, int savedRanking, bool savedByPp, bool savedFriends)
        {
            bool sameBoard = Base(pick) == savedRanking && !IsFriend(pick) && !savedFriends;
            return sameBoard && IsPp(pick) != savedByPp;
        }
    }
}
