namespace NekiPlus.Runtime
{
    public interface INekiScore
    {
        long OnlineId { get; }

        long Points { get; }

        int Combo { get; }

        INekiScore CopyAtRank(int rank);
    }
}
