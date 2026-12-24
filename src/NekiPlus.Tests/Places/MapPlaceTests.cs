using NekiPlus.Runtime;
using NekiPlus.Runtime.Places;
using Xunit;

namespace NekiPlus.Tests.Places;

public sealed class MapPlaceTests
{
    private readonly FakeMap map = new();
    private readonly List<Action> waiting = new();
    private readonly List<double> sleeps = new();
    private readonly MapPlace mapPlace;
    private DateTime clock = new(2026, 12, 23, 12, 0, 0, DateTimeKind.Utc);
    private int redraws;

    public MapPlaceTests()
    {
        map.ListStarts["NF"] = 1_000;
        mapPlace = new MapPlace(
            waiting.Add, new RequestPacer(() => clock), time => sleeps.Add(time.TotalSeconds), () => clock);
    }

    private NekiCalls Calls(Func<string, string>? get = null)
    {
        return new NekiCalls(
            get ?? map.Get, _ => new(), _ => Array.Empty<string>(), work => work(), () => redraws++, new());
    }

    private static PlaceQuestion Question(int beatmapId = 42)
    {
        KnownPlace lastListed = new(FakeMap.PointsAt(100), 100);
        return new PlaceQuestion(beatmapId, 0, FakeMap.PointsAt(1_305), FakeMap.Total, lastListed);
    }

    private void RunWaiting()
    {
        List<Action> work = waiting.ToList();
        waiting.Clear();
        work.ForEach(job => job());
    }

    [Fact]
    public void The_row_never_waits_for_the_place()
    {
        int? first = mapPlace.PlaceOf(Question(), Calls());
        int askedAtOnce = map.Asked.Count;
        RunWaiting();
        int? second = mapPlace.PlaceOf(Question(), Calls());

        Assert.Null(first);
        Assert.Equal(0, askedAtOnce);
        Assert.Equal(0, redraws);
        Assert.Equal(1_300, second);
        Assert.Empty(waiting);
    }

    [Fact]
    public void The_place_only_changes_the_name_that_waits_for_it()
    {
        List<string> own = new();
        List<string> other = new();

        string first = mapPlace.LabelOf(Question(), "me", Calls());
        mapPlace.KeepRow(own.Add);
        mapPlace.KeepRow(other.Add);
        RunWaiting();

        string shown = PlaceGuess.Text(1_300, FakeMap.Total);
        Assert.Equal("me", first);
        Assert.Equal(new[] { shown }, own);
        Assert.Empty(other);
        Assert.Equal(0, redraws);
        Assert.Equal(shown, mapPlace.LabelOf(Question(), "me", Calls()));
    }

    [Fact]
    public void A_row_that_was_drawn_again_gets_the_place()
    {
        List<string> old = new();
        List<string> current = new();
        mapPlace.LabelOf(Question(), "me", Calls());
        mapPlace.KeepRow(old.Add);

        mapPlace.LabelOf(Question(), "me", Calls());
        mapPlace.KeepRow(current.Add);
        RunWaiting();

        Assert.Empty(old);
        Assert.Single(current);
    }

    [Fact]
    public void Drawing_the_row_again_does_not_ask_twice()
    {
        mapPlace.PlaceOf(Question(), Calls());
        mapPlace.PlaceOf(Question(), Calls());

        Assert.Single(waiting);
    }

    [Fact]
    public void Scrolling_past_a_map_costs_no_request()
    {
        mapPlace.PlaceOf(Question(1), Calls());
        mapPlace.PlaceOf(Question(2), Calls());

        RunWaiting();

        Assert.All(map.Asked, url => Assert.Contains("/beatmaps/2/", url));
        Assert.Equal(MapPlace.BeforeAsking.TotalSeconds, sleeps[0]);
    }

    [Fact]
    public void A_failure_rests_for_a_minute_and_then_tries_again()
    {
        NekiCalls broken = Calls(_ => throw new InvalidOperationException("The osu! API could not be reached."));
        mapPlace.PlaceOf(Question(), broken);
        RunWaiting();

        mapPlace.PlaceOf(Question(), Calls());
        int startedWhileResting = waiting.Count;
        clock += MapPlace.AfterFailure;
        mapPlace.PlaceOf(Question(), Calls());
        RunWaiting();

        Assert.Equal(0, startedWhileResting);
        Assert.Equal(1_300, mapPlace.PlaceOf(Question(), Calls()));
    }

    [Theory]
    [InlineData(2, false, false, 100, 5_000)]
    [InlineData(1, true, false, 100, 5_000)]
    [InlineData(1, false, true, 100, 5_000)]
    [InlineData(1, false, false, 99, 5_000)]
    [InlineData(1, false, false, 100, 100)]
    public void Other_boards_and_small_maps_keep_the_name(int ranking, bool byPp, bool friends, int rows, int total)
    {
        FakeScore best = new(1);
        List<FakeScore> listed = Enumerable.Range(0, rows).Select(row => new FakeScore(1_000 - row)).ToList();

        string label = MapPlace.Label("me", best, listed, 42, total, ranking, byPp, friends, Calls());

        Assert.Equal("me", label);
    }

    private sealed class FakeScore : INekiScore
    {
        public FakeScore(long points)
        {
            Points = points;
        }

        public long OnlineId => 0;
        public long Points { get; }
        public int Combo => 0;
        public string Player => "me";
        public long PlayerId => 0;
        public int Mode => 0;

        public INekiScore CopyAtRank(int rank)
        {
            return this;
        }
    }
}
