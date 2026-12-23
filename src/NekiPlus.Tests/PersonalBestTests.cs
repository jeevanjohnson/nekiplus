using NekiPlus.Runtime;
using Xunit;

namespace NekiPlus.Tests;

public sealed class PersonalBestTests
{
    private const int Ranked = 4;
    private const int Loved = 7;
    private const string Me = "jay";

    private sealed class FakeScore : INekiScore
    {
        public FakeScore(string player, long onlineId, long points, int rank = 0)
        {
            Player = player;
            OnlineId = onlineId;
            Points = points;
            Rank = rank;
        }

        public string Player { get; }

        public long PlayerId => 0;

        public long OnlineId { get; }

        public long Points { get; }

        public int Rank { get; }

        public int Combo => 0;

        public int Mode => 0;

        public INekiScore CopyAtRank(int rank)
        {
            return new FakeScore(Player, OnlineId, Points, rank);
        }
    }

    private sealed class Board
    {
        public List<FakeScore> Rows { get; set; } = new();

        public Dictionary<FakeScore, double> Shown { get; } = new();

        public Dictionary<long, double> OnlinePp { get; } = new();

        public Dictionary<FakeScore, double> LocalPp { get; } = new();

        public void Online(string player, long id, long points, double pp)
        {
            Rows.Add(new FakeScore(player, id, points, Rows.Count + 1));
            OnlinePp[id] = pp;
        }

        public void Arrange()
        {
            Rows = PpOrder.Arrange(Rows, Shown, OnlinePp, byPp: true, RankingChoice.Top, Ranked);
        }

        public FakeScore Show(FakeScore? nekiBest, List<FakeScore> local, bool byPp = true, int status = Ranked)
        {
            return PersonalBest.Show(
                nekiBest!, local, Rows, Shown, OnlinePp, LocalPpOf, byPp, RankingChoice.Top, status);
        }

        private double? LocalPpOf(FakeScore score)
        {
            return LocalPp.TryGetValue(score, out double pp) ? pp : null;
        }
    }

    private static Board ThreePlayers()
    {
        Board board = new();
        board.Online("a", id: 1, points: 900, pp: 300);
        board.Online(Me, id: 2, points: 800, pp: 250);
        board.Online("c", id: 3, points: 700, pp: 200);
        board.Arrange();
        return board;
    }

    [Theory]
    [InlineData(false, Ranked)]
    [InlineData(true, Loved)]
    public void Keeps_neki_best_when_pp_order_does_not_apply(bool byPp, int status)
    {
        Board board = ThreePlayers();
        FakeScore nekiBest = new(Me, 9, 950);
        List<FakeScore> before = board.Rows.ToList();

        FakeScore shown = board.Show(nekiBest, new() { nekiBest }, byPp, status);

        Assert.Same(nekiBest, shown);
        Assert.Equal(before, board.Rows);
    }

    [Fact]
    public void Keeps_neki_best_when_the_player_has_no_local_scores()
    {
        Board board = ThreePlayers();

        FakeScore shown = board.Show(null, new());

        Assert.Null(shown);
    }

    [Fact]
    public void Shows_the_player_row_when_no_local_score_has_more_pp()
    {
        Board board = ThreePlayers();
        FakeScore weaker = new(Me, 0, 990);
        board.LocalPp[weaker] = 100;

        FakeScore shown = board.Show(null, new() { weaker });

        Assert.Equal(new[] { "a", Me, "c" }, board.Rows.Select(row => row.Player));
        Assert.Same(board.Rows[1], shown);
        Assert.Equal(2, shown.Rank);
        Assert.Equal(250, board.Shown[shown]);
    }

    [Fact]
    public void A_higher_pp_local_score_replaces_the_player_row_at_its_pp_place()
    {
        Board board = ThreePlayers();
        FakeScore lowScoreHighPp = new(Me, 0, 500);
        board.LocalPp[lowScoreHighPp] = 320;

        FakeScore shown = board.Show(null, new() { lowScoreHighPp });

        Assert.Equal(new[] { Me, "a", "c" }, board.Rows.Select(row => row.Player));
        Assert.Equal(new[] { 1, 2, 3 }, board.Rows.Select(row => row.Rank));
        Assert.Same(board.Rows[0], shown);
        Assert.Equal(500, shown.Points);
        Assert.Equal(320, board.Shown[shown]);
        Assert.Equal(3, board.Shown.Count);
    }

    [Fact]
    public void A_player_row_without_online_pp_is_placed_by_its_local_pp()
    {
        Board board = new();
        board.Online("a", id: 1, points: 900, pp: 300);
        board.Online("c", id: 3, points: 700, pp: 200);
        board.Rows.Add(new FakeScore(Me, 0, 800, rank: 2));
        board.Arrange();
        FakeScore playerRow = board.Rows[2];
        board.LocalPp[playerRow] = 250;
        FakeScore sameLocalScore = new(Me, 0, 800);
        board.LocalPp[sameLocalScore] = 250;

        FakeScore shown = board.Show(null, new() { sameLocalScore });

        Assert.Equal(new[] { "a", Me, "c" }, board.Rows.Select(row => row.Player));
        Assert.Same(board.Rows[1], shown);
        Assert.Equal(2, shown.Rank);
        Assert.Equal(250, board.Shown[shown]);
    }

    [Fact]
    public void Online_pp_wins_over_the_local_calculation_for_a_submitted_score()
    {
        Board board = ThreePlayers();
        FakeScore submitted = new(Me, 50, 600);
        board.OnlinePp[50] = 280;
        board.LocalPp[submitted] = 999;

        FakeScore shown = board.Show(null, new() { submitted });

        Assert.Equal(280, board.Shown[shown]);
        Assert.Equal(2, shown.Rank);
    }

    [Fact]
    public void A_best_below_a_full_board_is_shown_without_a_rank()
    {
        Board board = new();
        for (int index = 1; index <= PersonalBest.ListLimit; index++)
        {
            board.Online("p" + index, id: index, points: 1000 - index, pp: 500 - index);
        }
        board.Arrange();
        FakeScore weak = new(Me, 0, 1);
        board.LocalPp[weak] = 10;

        FakeScore shown = board.Show(null, new() { weak });

        Assert.Equal(0, shown.Rank);
        Assert.Equal(10, board.Shown[shown]);
        Assert.Equal(PersonalBest.ListLimit, board.Rows.Count);
        Assert.DoesNotContain(board.Rows, row => row.Player == Me);
    }

    [Fact]
    public void A_best_that_makes_a_full_board_pushes_the_last_row_out()
    {
        Board board = new();
        for (int index = 1; index <= PersonalBest.ListLimit; index++)
        {
            board.Online("p" + index, id: index, points: 1000 - index, pp: 500 - index);
        }
        board.Arrange();
        FakeScore strong = new(Me, 0, 1);
        board.LocalPp[strong] = 450;

        FakeScore shown = board.Show(null, new() { strong });

        Assert.Equal(PersonalBest.ListLimit, board.Rows.Count);
        Assert.Equal(51, shown.Rank);
        Assert.DoesNotContain(board.Rows, row => row.Player == "p100");
        Assert.Equal(Enumerable.Range(1, PersonalBest.ListLimit), board.Rows.Select(row => row.Rank));
    }

    [Theory]
    [InlineData(PersonalBest.LocalPerformance, false, Loved, true)]
    [InlineData(RankingChoice.Top, true, Ranked, true)]
    [InlineData(RankingChoice.Top, false, Ranked, false)]
    [InlineData(RankingChoice.Top, true, Loved, false)]
    public void Wants_local_pp_on_local_pp_and_pp_boards(int ranking, bool byPp, int status, bool wanted)
    {
        Assert.Equal(wanted, PersonalBest.WantsLocalPp(ranking, byPp, status));
    }
}
