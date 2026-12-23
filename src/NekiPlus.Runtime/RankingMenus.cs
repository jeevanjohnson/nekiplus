namespace NekiPlus.Runtime
{
    // What to do with the two menus: a menu without an offer stays as it is.
    public sealed class RankingMenus
    {
        private readonly int? offlineRanking;

        internal RankingMenus(MenuState shown, MenuOffer? scopes, MenuOffer? sorts, int? offlineRanking)
        {
            Shown = shown;
            Scopes = scopes;
            Sorts = sorts;
            this.offlineRanking = offlineRanking;
        }

        public MenuOffer? Scopes { get; }
        public MenuOffer? Sorts { get; }

        // True when neki's own ranking setting must become the one below.
        public bool SavesRanking => offlineRanking != null;
        public int Ranking => offlineRanking.GetValueOrDefault();

        internal MenuState Shown { get; }
    }

    // What the menus were last filled for.
    internal sealed class MenuState
    {
        public MenuState(bool friendsFit, bool ppFits, int scope)
        {
            FriendsFit = friendsFit;
            PpFits = ppFits;
            Scope = scope;
        }

        public bool FriendsFit { get; }
        public bool PpFits { get; }
        public int Scope { get; }
    }
}
