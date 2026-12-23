using NekiPlus.Runtime;
using Xunit;

namespace NekiPlus.Tests;

public sealed class InGameScoreboardTests
{
    private const int Ranked = 4;
    private const int Loved = 7;
    private const string Me = "jay";

    private sealed class FakeScore : INekiScore
    {
        public FakeScore(string player, long onlineId, long points)
        {
            Player = player;
            OnlineId = onlineId;
            Points = points;
        }

        public string Player { get; }

        public long PlayerId => 0;

        public long OnlineId { get; }

        public long Points { get; }

        public int Combo => 0;

        public int Mode => 0;

        public INekiScore CopyAtRank(int rank)
        {
            return new FakeScore(Player, OnlineId, Points);
        }
    }

    private sealed class FakeRow : IScoreboardRow
    {
        public FakeRow(FakeScore? score, bool isPersonalBest = false)
        {
            Score = score;
            IsPersonalBest = isPersonalBest;
        }

        public INekiScore? Score { get; private set; }

        public bool IsPersonalBest { get; }

        public bool InPpMode { get; private set; }

        public double? Pp { get; private set; }

        public int? Rank { get; private set; }

        public void ShowPp(double? pp)
        {
            InPpMode = true;
            Pp = pp;
        }

        public void ShowScore(INekiScore score)
        {
            Score = score;
        }

        public void ShowRank(int rank)
        {
            Rank = rank;
        }
    }

    private sealed class Game
    {
        public object Map { get; } = new();

        public FakeRow Live { get; } = new(null);

        public List<FakeRow> Rows { get; } = new();

        public Dictionary<long, double> OnlinePp { get; } = new();

        public Dictionary<FakeScore, double> LocalPp { get; } = new();

        public Game()
        {
            Rows.Add(Live);
        }

        public FakeRow Online(string player, long id, long points, double pp)
        {
            FakeRow row = new(new FakeScore(player, id, points));
            Rows.Add(row);
            OnlinePp[id] = pp;
            return row;
        }

        public FakeRow Best(FakeScore score)
        {
            FakeRow row = new(score, isPersonalBest: true);
            Rows.Add(row);
            return row;
        }

        public void Keep(FakeScore localScore)
        {
            PersonalBestPool.Add(Map, localScore);
        }

        public void Show(
            bool showScore = false,
            bool byPp = true,
            int ranking = RankingChoice.Top,
            int status = Ranked,
            bool canWorkOutPp = true)
        {
            InGameScoreboard.ShowPp<FakeScore>(
                Rows, Map, OnlinePp, LocalPpOf, canWorkOutPp, showScore, byPp, ranking, status);
        }

        private double? LocalPpOf(FakeScore score)
        {
            return LocalPp.TryGetValue(score, out double pp) ? pp : null;
        }
    }

    [Fact]
    public void Rows_show_online_pp_and_the_player_starts_live_at_zero()
    {
        Game game = new();
        FakeRow a = game.Online("a", id: 1, points: 900, pp: 300);
        FakeRow c = game.Online("c", id: 3, points: 700, pp: 200);

        game.Show();

        Assert.Equal(300, a.Pp);
        Assert.Equal(200, c.Pp);
        Assert.True(game.Live.InPpMode);
        Assert.Equal(0, game.Live.Pp);
    }

    [Fact]
    public void Selected_mods_pp_board_also_ranks_by_pp()
    {
        Game game = new();
        FakeRow a = game.Online("a", id: 1, points: 900, pp: 300);

        game.Show(ranking: RankingChoice.SelectedMods);

        Assert.Equal(300, a.Pp);
    }

    [Theory]
    [InlineData(true, true, RankingChoice.Top, Ranked, true)]
    [InlineData(false, false, RankingChoice.Top, Ranked, true)]
    [InlineData(false, true, RankingChoice.Top, Loved, true)]
    [InlineData(false, true, PersonalBest.LocalPerformance, Ranked, true)]
    [InlineData(false, true, RankingChoice.Top, Ranked, false)]
    public void Leaves_neki_score_order_off_a_hidden_score_pp_board(
        bool showScore,
        bool byPp,
        int ranking,
        int status,
        bool canWorkOutPp)
    {
        Game game = new();
        FakeRow a = game.Online("a", id: 1, points: 900, pp: 300);

        game.Show(showScore, byPp, ranking, status, canWorkOutPp);

        Assert.False(a.InPpMode);
        Assert.False(game.Live.InPpMode);
    }

    [Fact]
    public void A_row_without_online_pp_uses_the_local_calculation_or_shows_none()
    {
        Game game = new();
        FakeRow localOnly = new(new FakeScore("b", 0, 800));
        FakeRow unknown = new(new FakeScore("d", 0, 600));
        game.Rows.Add(localOnly);
        game.Rows.Add(unknown);
        game.LocalPp[(FakeScore)localOnly.Score!] = 150;

        game.Show();

        Assert.Equal(150, localOnly.Pp);
        Assert.True(unknown.InPpMode);
        Assert.Null(unknown.Pp);
    }

    [Fact]
    public void Personal_best_keeps_its_score_when_no_local_score_has_more_pp()
    {
        Game game = new();
        game.Online("a", id: 1, points: 900, pp: 300);
        game.Online("c", id: 3, points: 700, pp: 200);
        FakeScore online = new(Me, 2, 800);
        game.OnlinePp[2] = 250;
        FakeRow best = game.Best(online);
        FakeScore weaker = new(Me, 0, 990);
        game.LocalPp[weaker] = 100;
        game.Keep(weaker);

        game.Show();

        Assert.Same(online, best.Score);
        Assert.Equal(250, best.Pp);
        Assert.Equal(2, best.Rank);
    }

    [Fact]
    public void Personal_best_switches_to_a_higher_pp_local_score_and_its_pp_rank()
    {
        Game game = new();
        game.Online("a", id: 1, points: 900, pp: 300);
        game.Online("c", id: 3, points: 700, pp: 200);
        FakeRow best = game.Best(new FakeScore(Me, 2, 800));
        game.OnlinePp[2] = 150;
        FakeScore lowScoreHighPp = new(Me, 0, 500);
        game.LocalPp[lowScoreHighPp] = 320;
        game.Keep(lowScoreHighPp);

        game.Show();

        Assert.Same(lowScoreHighPp, best.Score);
        Assert.Equal(320, best.Pp);
        Assert.Equal(1, best.Rank);
    }

    [Fact]
    public void Personal_best_below_a_full_board_has_no_rank()
    {
        Game game = new();
        for (int index = 1; index <= PersonalBest.ListLimit; index++)
        {
            game.Online("p" + index, id: index, points: 1000 - index, pp: 500 - index);
        }
        FakeScore weak = new(Me, 0, 1);
        game.LocalPp[weak] = 10;
        FakeRow best = game.Best(weak);

        game.Show();

        Assert.Equal(0, best.Rank);
        Assert.Equal(10, best.Pp);
    }

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(false, false, false)]
    public void Local_ranking_pp_keeps_its_pp_mode_only_with_score_hidden(
        bool canWorkOutPp,
        bool showScore,
        bool expected)
    {
        Assert.Equal(expected, InGameScoreboard.KeepsLocalPp(canWorkOutPp, showScore));
    }
}
