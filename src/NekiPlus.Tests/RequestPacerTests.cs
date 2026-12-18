using NekiPlus.Runtime;
using Xunit;

namespace NekiPlus.Tests;

public sealed class RequestPacerTests
{
    private DateTime clock = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);

    private RequestPacer Pacer()
    {
        return new RequestPacer(() => clock);
    }

    private static List<double> TakeMany(RequestPacer pacer, int count)
    {
        return Enumerable.Range(0, count).Select(_ => pacer.Take().TotalMilliseconds).ToList();
    }

    [Fact]
    public void A_quiet_minute_sends_at_once()
    {
        List<double> waits = TakeMany(Pacer(), 20);

        Assert.All(waits, wait => Assert.Equal(0, wait));
    }

    [Fact]
    public void A_filling_minute_spaces_requests_out_more_and_more()
    {
        RequestPacer pacer = Pacer();
        List<double> waits = TakeMany(pacer, 40);

        Assert.Equal(0, waits[19]);
        Assert.Equal(500, waits[21] - waits[20]);
        Assert.Equal(1500, waits[37] - waits[36]);
    }

    [Fact]
    public void Never_more_than_the_budget_in_one_minute()
    {
        RequestPacer pacer = Pacer();
        List<double> waits = TakeMany(pacer, RequestPacer.Budget + 1);

        Assert.True(waits[RequestPacer.Budget] >= 60_000);
    }

    [Fact]
    public void Too_many_requests_adds_a_growing_pause_that_quiet_time_undoes()
    {
        RequestPacer pacer = Pacer();
        pacer.Take();
        pacer.TooManyRequests();
        double first = pacer.Take().TotalMilliseconds;
        pacer.TooManyRequests();
        double second = pacer.Take().TotalMilliseconds;

        clock = clock.AddMinutes(3);

        Assert.Equal(2000, first);
        Assert.Equal(4000, second);
        Assert.Equal(0, pacer.Take().TotalMilliseconds);
        Assert.Equal(1, pacer.UsedThisMinute());
    }

    [Theory]
    [InlineData(4, 75, true)]
    [InlineData(7, 75, true)]
    [InlineData(2, 75, false)]
    [InlineData(0, 75, false)]
    [InlineData(-2, 75, false)]
    [InlineData(4, 0, false)]
    public void Only_ranked_approved_qualified_and_loved_maps_have_a_leaderboard(int status, int beatmapId, bool has)
    {
        Assert.Equal(has, MapStatus.HasLeaderboard(status, beatmapId));
    }
}
