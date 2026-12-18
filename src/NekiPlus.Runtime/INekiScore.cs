namespace NekiPlus.Runtime
{
    public interface INekiScore
    {
        long OnlineId { get; }

        long Points { get; }

        int Combo { get; }

        string Player { get; }

        INekiScore CopyAtRank(int rank);
    }
}
