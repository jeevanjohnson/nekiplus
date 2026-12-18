namespace NekiPlus.Runtime
{
    // Two menus side by side: whose scores (Local, Global, Friends) and how they are picked
    // (Score, pp, Mods, pp + Mods). Together they make one ranking pick.
    public static class RankingMenu
    {
        public const int Local = 0;
        public const int Global = RankingChoice.Top;
        public const int Friends = 201;

        public const int Score = 0;
        public const int Pp = 1;
        public const int Mods = 2;
        public const int PpMods = 3;

        private const int LocalPerformance = 5;

        public static int Scope(int pick)
        {
            if (pick == Local || pick == LocalPerformance)
            {
                return Local;
            }
            return RankingChoice.IsFriend(pick) ? Friends : Global;
        }

        public static int ScopeOf(int ranking, bool friends)
        {
            return Scope(RankingChoice.Shown(ranking, byPp: false, friends, ppEntriesShown: false));
        }

        public static int Sort(int pick)
        {
            if (pick == LocalPerformance)
            {
                return Pp;
            }
            if (pick == Local)
            {
                return Score;
            }
            bool mods = RankingChoice.Base(pick) == RankingChoice.SelectedMods;
            bool pp = RankingChoice.IsPp(pick);
            return (mods ? Mods : Score) + (pp ? Pp : Score);
        }

        public static int Combine(int scope, int sort)
        {
            bool pp = sort == Pp || sort == PpMods;
            if (Scope(scope) == Local)
            {
                return pp ? LocalPerformance : Local;
            }
            bool mods = sort == Mods || sort == PpMods;
            int ranking = mods ? RankingChoice.SelectedMods : RankingChoice.Top;
            return RankingChoice.Pick(ranking, pp, Scope(scope) == Friends);
        }

        public static bool OffersPp(int scope, bool ppEntriesShown)
        {
            return scope == Local || ppEntriesShown;
        }

        public static bool OffersMods(int scope)
        {
            return scope != Local;
        }

        public static bool OffersPpMods(int scope, bool ppEntriesShown)
        {
            return OffersMods(scope) && ppEntriesShown;
        }

        public static bool Visible(bool picked, bool offered)
        {
            return picked && offered;
        }

        public static int Offline(int ranking)
        {
            return ranking == LocalPerformance ? LocalPerformance : Local;
        }
    }
}
