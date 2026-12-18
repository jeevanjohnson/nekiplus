namespace NekiPlus.Runtime
{
    // A row of the scoreboard beside gameplay. The player's live row has no score yet.
    public interface IScoreboardRow
    {
        INekiScore? Score { get; }

        bool IsPersonalBest { get; }

        void ShowPp(double? pp);

        void ShowScore(INekiScore score);

        void ShowRank(int rank);
    }
}
