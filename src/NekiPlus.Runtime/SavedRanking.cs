namespace NekiPlus.Runtime
{
    // The three settings a pick is saved in: neki's own ranking, and nekiplus's "by pp" and "friends".
    public sealed class SavedRanking
    {
        public SavedRanking(int ranking, bool byPp, bool friends)
        {
            Ranking = ranking;
            ByPp = byPp;
            Friends = friends;
        }

        public int Ranking { get; }
        public bool ByPp { get; }
        public bool Friends { get; }
    }
}
