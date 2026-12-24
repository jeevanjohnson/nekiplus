using NekiPlus.Runtime.Ranks;
using Xunit;

namespace NekiPlus.Tests.Ranks;

public sealed class RankAnswerTests
{
    // A real answer, 2026-12-23. Many players share this pp.
    private const string Tied = "{\"pp\":2.98,\"rank\":3317533,\"exact\":false,\"between\":"
        + "[{\"pp\":2.98,\"rank\":3317506},{\"pp\":2.98,\"rank\":3317604}],\"dataAgeMinutes\":69}";

    [Fact]
    public void Players_with_the_same_pp_become_one_point()
    {
        RankPoint point = Assert.Single(RankAnswer.PointsIn(Tied, "osu", 5));

        Assert.Equal((2.98, 3317506, 5L), (point.Pp, point.Rank, point.Seen));
    }

    [Fact]
    public void The_answers_own_estimate_is_not_a_known_point()
    {
        Assert.Empty(RankAnswer.PointsIn("{\"pp\":2.98,\"rank\":3317533}", "osu", 5));
    }
}
