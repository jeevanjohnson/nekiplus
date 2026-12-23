using NekiPlus.Runtime;
using Xunit;

namespace NekiPlus.Tests;

public sealed class PpOrderTests
{
    private const int Ranked = 4;
    private const int Loved = 7;
    private const int Local = 0;

    private sealed class FakeScore : INekiScore
    {
        public FakeScore(long onlineId, long points, int rank)
        {
            OnlineId = onlineId;
            Points = points;
            Rank = rank;
        }

        public long OnlineId { get; }

        public long Points { get; }

        public int Rank { get; }

        public int Combo => 0;

        public string Player => "";

        public long PlayerId => 0;

        public int Mode => 0;

        public INekiScore CopyAtRank(int rank)
        {
            return new FakeScore(OnlineId, Points, rank);
        }
    }

    private static List<FakeScore> ByScore()
    {
        return new List<FakeScore>
        {
            new(onlineId: 10, points: 900, rank: 1),
            new(onlineId: 20, points: 800, rank: 2),
            new(onlineId: 30, points: 700, rank: 3),
            new(onlineId: 40, points: 600, rank: 4),
        };
    }

    private static readonly Dictionary<long, double> Pp = new()
    {
        [10] = 300,
        [20] = 450,
        [30] = 450,
    };

    [Fact]
    public void Orders_by_pp_with_ties_to_the_higher_score_and_unknown_pp_last()
    {
        Dictionary<FakeScore, double> shown = new();

        List<FakeScore> result = PpOrder.Arrange(
            ByScore(), shown, Pp, byPp: true, RankingChoice.Top, Ranked);

        Assert.Equal(new long[] { 20, 30, 10, 40 }, result.Select(score => score.OnlineId));
        Assert.Equal(new[] { 1, 2, 3, 4 }, result.Select(score => score.Rank));
        Assert.Equal(new double[] { 450, 450, 300 }, result.Take(3).Select(score => shown[score]));
        Assert.False(shown.ContainsKey(result[3]));
    }

    [Fact]
    public void Leaves_the_original_scores_and_ranks_alone()
    {
        List<FakeScore> original = ByScore();

        PpOrder.Arrange(original, new(), Pp, byPp: true, RankingChoice.SelectedMods, Ranked);

        Assert.Equal(new long[] { 10, 20, 30, 40 }, original.Select(score => score.OnlineId));
        Assert.Equal(new[] { 1, 2, 3, 4 }, original.Select(score => score.Rank));
    }

    [Theory]
    [InlineData(false, RankingChoice.Top, Ranked)]
    [InlineData(true, Local, Ranked)]
    [InlineData(true, RankingChoice.Top, Loved)]
    public void Keeps_score_order_when_pp_does_not_apply(bool byPp, int ranking, int status)
    {
        List<FakeScore> original = ByScore();
        Dictionary<FakeScore, double> shown = new();

        List<FakeScore> result = PpOrder.Arrange(original, shown, Pp, byPp, ranking, status);

        Assert.Same(original, result);
        Assert.Empty(shown);
    }

    [Fact]
    public void Note_names_how_many_scores_were_sorted()
    {
        Assert.Equal("top 100 by score, sorted by pp", PpOrder.Note(100));
    }
}
