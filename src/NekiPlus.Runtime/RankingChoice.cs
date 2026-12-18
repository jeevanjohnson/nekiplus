namespace NekiPlus.Runtime
{
    public static class RankingChoice
    {
        public const int Top = 1;
        public const int SelectedMods = 2;

        private const int PpOffset = 100;

        public static int PpTwin(int ranking)
        {
            return ranking + PpOffset;
        }

        public static bool IsPp(int pick)
        {
            return pick >= PpOffset;
        }

        public static int Base(int pick)
        {
            return IsPp(pick) ? pick - PpOffset : pick;
        }

        public static bool HasPpTwin(int ranking)
        {
            return ranking == Top || ranking == SelectedMods;
        }

        public static int Shown(int ranking, bool byPp, bool ppEntriesShown)
        {
            bool showPp = byPp && ppEntriesShown && HasPpTwin(ranking);
            return showPp ? PpTwin(ranking) : ranking;
        }
    }
}
