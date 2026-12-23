using NekiPlus.Runtime;
using NekiPlus.Runtime.Rendering.Client;
using NekiPlus.Runtime.Rendering.Jobs;
using Xunit;

namespace NekiPlus.Tests.Rendering;

public sealed class BoardTests
{
    private const int Ranked = 4;
    private const int Loved = 7;
    private const int Pending = 2;
    private const int Points = 5000;

    private readonly List<string> urls = new();
    private readonly Dictionary<long, double> ppById = new() { [1] = 222.5 };
    private readonly List<Friend> friends = new() { new Friend(11, "ann") };
    private List<string> answer = new() { Line(1, "ann", 9000), Line(2, "JAY", Points), Line(3, "jay", 4000) };

    [Fact]
    public void Everyones_scores_come_with_their_pp_and_without_the_replay_itself()
    {
        BoardSource source = Source(Ranked);

        source.Ask(new BoardPick { Scope = BoardScope.Global });
        Finish(source);

        Assert.Equal(new[] { Line(1, "ann", 9000), Line(3, "jay", 4000) }, source.Rows.Select(row => row.Line));
        Assert.Equal(new double?[] { 222.5, null }, source.Rows.Select(row => row.Pp));
        Assert.Equal("https://osu.ppy.sh/api/v2/beatmaps/75/scores?mode=osu&limit=100&legacy_only=1", Assert.Single(urls));
        Assert.Empty(source.Note);
    }

    [Fact]
    public void Same_mods_asks_for_the_mods_of_the_replay()
    {
        BoardSource source = Source(Ranked);

        source.Ask(new BoardPick { Scope = BoardScope.Global, SameMods = true });
        Finish(source);

        Assert.EndsWith("&mods[]=HD&mods[]=DT", Assert.Single(urls));
    }

    [Fact]
    public void Ranking_everyone_by_pp_does_not_ask_again()
    {
        BoardSource source = Source(Ranked);

        source.Ask(new BoardPick { Scope = BoardScope.Global });
        Finish(source);
        source.Ask(new BoardPick { Scope = BoardScope.Global, ByPp = true });

        Assert.False(source.IsLoading);
        Assert.Single(urls);
    }

    [Fact]
    public void Friends_are_asked_one_by_one()
    {
        BoardSource source = Source(Ranked);

        source.Ask(new BoardPick { Scope = BoardScope.Friends });
        Finish(source);

        Assert.Contains("/scores/users/11/all", Assert.Single(urls));
        Assert.Equal(9000, new ScoreLine(Assert.Single(source.Rows).Line).Score);
    }

    [Fact]
    public void A_map_without_online_scores_is_not_asked_about()
    {
        BoardSource source = Source(Pending);

        source.Ask(new BoardPick { Scope = BoardScope.Global });

        Assert.False(source.IsLoading);
        Assert.Empty(urls);
        Assert.Contains("no online scores", source.Note);
    }

    [Fact]
    public void No_answer_falls_back_to_local_scores_and_says_so()
    {
        BoardSource source = Source(Ranked, fails: true);

        source.Ask(new BoardPick { Scope = BoardScope.Global });
        Finish(source);

        Assert.Empty(source.Rows);
        Assert.Contains("did not send", source.Note);
    }

    [Fact]
    public void Failed_friends_are_named_instead_of_missing_scores()
    {
        BoardSource source = Source(Ranked, fails: true);

        source.Ask(new BoardPick { Scope = BoardScope.Friends });
        Finish(source);

        Assert.Equal("0 / 1 checked, 1 failed. showing your local ones.", source.Note);
    }

    [Fact]
    public void Pp_is_offered_online_only_where_osu_gives_it()
    {
        Assert.True(Source(Ranked).OffersPp(BoardScope.Global));
        Assert.False(Source(Loved).OffersPp(BoardScope.Friends));
        Assert.True(Source(Loved).OffersPp(BoardScope.Local));
    }

    [Theory]
    [InlineData(false, false, "Local", "0")]
    [InlineData(false, true, "LocalPerformance", "0")]
    [InlineData(true, false, "Top", "0")]
    [InlineData(true, true, "Top", "1")]
    public void The_hidden_neki_ranks_the_way_the_player_picked(
        bool isOnline, bool byPp, string ranking, string onlineByPp)
    {
        RenderChoices choices = new RenderChoices();
        choices.Look.Board.ByPp = byPp;
        if (isOnline)
        {
            choices.BoardRows.Add(new BoardRow(Line(1, "ann", 1), null));
        }

        Dictionary<string, string> values = WorkerSettings.For(choices, new WorkerJob());

        Assert.Equal(ranking, values["RankType"]);
        Assert.Equal(onlineByPp, values["NekiPlusRankingByPp"]);
        Assert.Equal(byPp ? "0" : "1", values["NekiPlusShowScoreOnPpBoards"]);
    }

    [Fact]
    public void Scores_restart_the_preview_only_while_the_scoreboard_shows()
    {
        RenderChoices before = new RenderChoices();
        RenderChoices after = before.Copy();
        after.BoardRows = new List<BoardRow> { new BoardRow(Line(1, "ann", 1), null) };

        Assert.Empty(before.SlowChanges(after));
        before.Look.ShowScoreboard = after.Look.ShowScoreboard = true;
        Assert.Equal(new[] { SlowPart.Scoreboard }, before.SlowChanges(after));
    }

    [Fact]
    public void The_job_file_keeps_the_scores()
    {
        string path = Path.GetTempFileName();
        List<BoardRow> rows = new() { new BoardRow(Line(1, "ann", 9), 12.5) };
        WorkerJob job = new WorkerJob { ReplayMode = 3, BoardRows = rows };

        job.Write(path);
        WorkerJob read = WorkerJob.Read(path);
        File.Delete(path);

        Assert.Equal(3, read.ReplayMode);
        Assert.Equal((rows[0].Line, 12.5), (read.BoardRows![0].Line, read.BoardRows[0].Pp));
    }

    private static string Line(long id, string player, long score)
    {
        return $"{id}|{player}|{score}|100|0|1|200|0|0|0|1|0|11|1|1700000000|1";
    }

    private static void Finish(BoardSource source)
    {
        Assert.True(SpinWait.SpinUntil(() => { source.Update(); return !source.IsLoading; }, 5000));
    }

    private BoardSource Source(int mapStatus, bool fails = false)
    {
        NekiCalls calls = new NekiCalls(
            url => { urls.Add(url); return fails ? throw new InvalidOperationException() : url; },
            _ => answer, _ => new[] { "HD", "DT" }, work => work(), () => { }, ppById);
        FriendRanking ranking = new FriendRanking(
            work => work(), new RequestPacer(() => DateTime.UtcNow), _ => { });
        return new BoardSource(new BoardAccess(calls, ranking.Twin(), () => friends, 75, mapStatus), Replay());
    }

    private static ReplayFile Replay()
    {
        using MemoryStream stream = new MemoryStream();
        BinaryWriter writer = new BinaryWriter(stream);
        writer.Write((byte)0);
        writer.Write(20240101);
        foreach (string text in new[] { "map", "jay", "hash" })
        {
            writer.Write((byte)0x0B);
            writer.Write(text);
        }
        for (int count = 0; count < 6; count++)
        {
            writer.Write((ushort)1);
        }
        writer.Write(Points);
        writer.Write((ushort)10);
        writer.Write(false);
        writer.Write(0);
        stream.Position = 0;
        return ReplayFile.Read("replay.osr", stream);
    }
}
