using System.Collections.Generic;

namespace NekiPlus.Runtime
{
    // Two menus side by side: whose scores (Local, Global, Friends) and how they are picked
    // (Score, pp, Mods, pp + Mods). Every decision about them is made here, from plain facts.
    public static class RankingMenu
    {
        private const int Local = 0;
        private const int LocalPerformance = 5;
        private const int Global = RankingChoice.Top;
        private const int Friends = 201;

        private const int Score = 0;
        private const int Pp = 1;
        private const int Mods = 2;
        private const int PpMods = 3;

        // The map is not known yet, so both menus offer everything.
        public static RankingMenus AtStart(SavedRanking saved, bool offline)
        {
            return Refill(saved, friendsFit: true, ppFits: true, offline);
        }

        // Friends needs a map with a leaderboard, and online pp a map that gives pp.
        // A pick that does not fit stays saved, so it is back on the next map where it does.
        public static RankingMenus OnMap(
            RankingMenus now,
            SavedRanking saved,
            bool hasMap,
            int mapStatus,
            int beatmapId,
            bool offline)
        {
            MenuState shown = now.Shown;
            if (!hasMap)
            {
                return Keep(shown);
            }
            bool friendsFit = MapStatus.HasLeaderboard(mapStatus, beatmapId);
            bool ppFits = MapStatus.GivesPp(mapStatus);
            if (friendsFit != shown.FriendsFit)
            {
                return Refill(saved, friendsFit, ppFits, offline);
            }
            MenuState wanted = new MenuState(friendsFit, ppFits, ScopeOf(saved, friendsFit));
            bool sortsFit = wanted.PpFits == shown.PpFits && wanted.Scope == shown.Scope;
            return sortsFit ? Keep(shown) : new RankingMenus(wanted, null, SortsFor(wanted, saved), null);
        }

        // Local has no Mods, so it only takes over the pp part of a pick.
        public static SavedRanking Pick(int scope, int sort)
        {
            bool pp = sort == Pp || sort == PpMods;
            if (scope == Local)
            {
                return new SavedRanking(pp ? LocalPerformance : Local, byPp: false, friends: false);
            }
            bool mods = sort == Mods || sort == PpMods;
            return new SavedRanking(mods ? RankingChoice.SelectedMods : RankingChoice.Top, pp, scope == Friends);
        }

        // Global boards share one answer, so a pp switch there only re-sorts; friend boards pick other scores.
        public static bool OnlyResorts(SavedRanking before, SavedRanking picked)
        {
            bool sameBoard = before.Ranking == picked.Ranking && !before.Friends && !picked.Friends;
            return sameBoard && before.ByPp != picked.ByPp;
        }

        private static RankingMenus Keep(MenuState shown)
        {
            return new RankingMenus(shown, scopes: null, sorts: null, offlineRanking: null);
        }

        private static RankingMenus Refill(SavedRanking saved, bool friendsFit, bool ppFits, bool offline)
        {
            int? offlineRanking = null;
            if (offline)
            {
                offlineRanking = saved.Ranking == LocalPerformance ? LocalPerformance : Local;
                saved = new SavedRanking(offlineRanking.Value, saved.ByPp, saved.Friends);
            }
            MenuState wanted = new MenuState(friendsFit, ppFits, ScopeOf(saved, friendsFit));
            return new RankingMenus(
                wanted, ScopesFor(wanted, offline), SortsFor(wanted, saved), offlineRanking);
        }

        private static MenuOffer ScopesFor(MenuState wanted, bool offline)
        {
            List<MenuItem> items = new List<MenuItem> { new MenuItem("Local", Local) };
            if (!offline)
            {
                items.Add(new MenuItem("Global", Global));
            }
            if (!offline && wanted.FriendsFit)
            {
                items.Add(new MenuItem("Friends", Friends));
            }
            return new MenuOffer(items, wanted.Scope);
        }

        private static MenuOffer SortsFor(MenuState wanted, SavedRanking saved)
        {
            bool online = wanted.Scope != Local;
            List<MenuItem> items = new List<MenuItem> { new MenuItem("Score", Score) };
            if (!online || wanted.PpFits)
            {
                items.Add(new MenuItem("pp", Pp));
            }
            if (online)
            {
                items.Add(new MenuItem("Mods", Mods));
            }
            if (online && wanted.PpFits)
            {
                items.Add(new MenuItem("pp + Mods", PpMods));
            }
            return new MenuOffer(items, SortOf(saved, wanted.PpFits));
        }

        private static int ScopeOf(SavedRanking saved, bool friendsFit)
        {
            if (saved.Ranking == Local || saved.Ranking == LocalPerformance)
            {
                return Local;
            }
            return friendsFit && RankingChoice.IsFriendBoard(saved.Friends, saved.Ranking) ? Friends : Global;
        }

        private static int SortOf(SavedRanking saved, bool ppFits)
        {
            if (!RankingChoice.HasPpTwin(saved.Ranking))
            {
                return saved.Ranking == LocalPerformance ? Pp : Score;
            }
            bool pp = saved.ByPp && ppFits;
            bool mods = saved.Ranking == RankingChoice.SelectedMods;
            return mods ? (pp ? PpMods : Mods) : (pp ? Pp : Score);
        }
    }
}
