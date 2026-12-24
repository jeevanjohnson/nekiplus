using NekiPlus.Runtime.Ranks;
using Xunit;

namespace NekiPlus.Tests.Ranks;

public sealed class RankCurveTests
{
    private static RankCurve Curve(params (double Pp, int Rank)[] points)
    {
        RankCurve curve = new();
        foreach ((double pp, int rank) in points)
        {
            curve.Add(new RankPoint { Mode = "osu", Pp = pp, Rank = rank });
        }
        return curve;
    }

    [Fact]
    public void Halfway_in_pp_is_halfway_in_the_ranks_size()
    {
        Assert.Equal(1_000, Curve((2_000, 100), (1_000, 10_000)).RankAt(1_500));
    }

    [Fact]
    public void Outside_the_points_a_rank_is_never_guessed()
    {
        RankCurve curve = Curve((2_000, 100), (1_000, 10_000));

        Assert.Equal(100, curve.RankAt(9_000));
        Assert.Equal(10_000, curve.RankAt(1_000));
        Assert.Null(curve.RankAt(999.99));
        Assert.Null(Curve().RankAt(5));
    }

    [Fact]
    public void A_newer_point_replaces_the_ones_it_disagrees_with()
    {
        RankCurve curve = Curve((3_000, 50), (2_000, 100), (1_900, 120), (1_000, 10_000), (1_950, 90));

        Assert.Equal(new[] { 10_000, 120, 90, 50 }, curve.Points.Select(point => point.Rank));
    }

    [Fact]
    public void More_pp_never_gives_a_worse_rank()
    {
        Random dice = new(7);
        RankCurve curve = new();
        for (int count = 0; count < 300; count++)
        {
            curve.Add(new RankPoint { Mode = "osu", Pp = dice.Next(1, 9_000), Rank = dice.Next(1, 3_000_000) });
        }

        int[] ranks = Enumerable.Range(1, 9_100).Select(pp => curve.RankAt(pp) ?? int.MaxValue).ToArray();

        Assert.Equal(ranks.OrderByDescending(rank => rank), ranks);
    }

    [Theory]
    [InlineData("osu")]
    [InlineData("taiko")]
    [InlineData("fruits")]
    [InlineData("mania")]
    public void The_shipped_points_cover_a_mode_from_the_top_to_the_bottom(string mode)
    {
        List<RankPoint> points = ShippedRanks.Read().Points!.Where(point => point.Mode == mode).ToList();

        Assert.All(points, point => Assert.True(point.MakesSense));
        Assert.True(points.Count >= 80, $"{points.Count} points");
        Assert.Equal(1, points.Min(point => point.Rank));
        Assert.True(points.Min(point => point.Pp) < 50);
    }
}
