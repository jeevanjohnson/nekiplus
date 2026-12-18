using NekiPlus.Runtime;
using Xunit;

namespace NekiPlus.Tests;

public sealed class FriendRankingTests
{
    private const int Top = RankingChoice.Top;
    private const int SelectedMods = RankingChoice.SelectedMods;
    private const int Hidden = 8;

    private static string Line(long id, string player, long score, int mods, long userId)
    {
        return $"{id}|{player}|{score}|100|0|1|200|0|0|0|1|{mods}|{userId}|1|1700000000|1";
    }

    private static string[] ModNames(int mods)
    {
        return mods == Hidden ? new[] { "HD" } : new[] { "NM" };
    }

    private static FriendBoard Board(string[]? selectedMods, bool byPp, Dictionary<long, double> ppById)
    {
        return new FriendBoard(selectedMods, ModNames, byPp, ppById);
    }

    [Theory]
    [InlineData(Top, false, false, 1)]
    [InlineData(Top, true, false, 101)]
    [InlineData(Top, false, true, 201)]
    [InlineData(SelectedMods, true, true, 302)]
    public void A_pick_splits_back_into_ranking_pp_and_friends(int ranking, bool byPp, bool friends, int pick)
    {
        Assert.Equal(pick, RankingChoice.Pick(ranking, byPp, friends));
        Assert.Equal(ranking, RankingChoice.Base(pick));
        Assert.Equal(byPp, RankingChoice.IsPp(pick));
        Assert.Equal(friends, RankingChoice.IsFriend(pick));
    }

    [Fact]
    public void Shows_the_friend_twin_only_on_online_rankings()
    {
        Assert.Equal(301, RankingChoice.Shown(Top, byPp: true, friends: true, ppEntriesShown: true));
        Assert.Equal(201, RankingChoice.Shown(Top, byPp: true, friends: true, ppEntriesShown: false));
        Assert.Equal(0, RankingChoice.Shown(0, byPp: true, friends: true, ppEntriesShown: true));
    }

    [Fact]
    public void Only_a_global_pp_switch_skips_a_new_fetch()
    {
        Assert.True(RankingChoice.OnlyResorts(101, Top, savedByPp: false, savedFriends: false));
        Assert.False(RankingChoice.OnlyResorts(301, Top, savedByPp: false, savedFriends: true));
        Assert.False(RankingChoice.OnlyResorts(201, Top, savedByPp: false, savedFriends: false));
        Assert.False(RankingChoice.OnlyResorts(101, Top, savedByPp: false, savedFriends: true));
        Assert.False(RankingChoice.OnlyResorts(102, Top, savedByPp: false, savedFriends: false));
    }

    [Fact]
    public void A_friend_board_is_fetched_as_its_own_ranking()
    {
        Assert.Equal(Top, RankingChoice.FetchedAs(Top, byPp: true, friends: false));
        Assert.Equal(201, RankingChoice.FetchedAs(Top, byPp: false, friends: true));
        Assert.Equal(302, RankingChoice.FetchedAs(SelectedMods, byPp: true, friends: true));
        Assert.Equal(0, RankingChoice.FetchedAs(0, byPp: true, friends: true));
    }

    [Fact]
    public void Board_keeps_each_friends_best_score_highest_first_and_renumbers()
    {
        List<List<string>> answers = new()
        {
            new() { Line(1, "ann", 500, 0, 11), Line(2, "ann", 900, Hidden, 11) },
            new() { Line(3, "bob", 700, 0, 22) },
            new(),
        };

        List<string> rows = Board(null, byPp: false, new()).Rows(answers);

        Assert.Equal(new[] { 2L, 3L }, rows.Select(row => new ScoreLine(row).Id));
        Assert.Equal(new[] { "1", "2" }, rows.Select(row => row.Split('|')[13]));
    }

    [Fact]
    public void Board_by_pp_keeps_each_friends_best_pp_score()
    {
        Dictionary<long, double> ppById = new() { [1] = 300, [2] = 100, [3] = 200 };
        List<List<string>> answers = new()
        {
            new() { Line(1, "ann", 500, 0, 11), Line(2, "ann", 900, Hidden, 11) },
            new() { Line(3, "bob", 700, 0, 22) },
        };

        List<string> rows = Board(null, byPp: true, ppById).Rows(answers);

        Assert.Equal(new[] { 1L, 3L }, rows.Select(row => new ScoreLine(row).Id));
    }

    [Fact]
    public void Board_with_selected_mods_keeps_only_scores_with_those_mods()
    {
        List<List<string>> answers = new()
        {
            new() { Line(1, "ann", 500, Hidden, 11), Line(2, "ann", 900, 0, 11) },
            new() { Line(3, "bob", 700, 0, 22) },
        };

        List<string> rows = Board(new[] { "HD" }, byPp: false, new()).Rows(answers);

        Assert.Equal(new[] { 1L }, rows.Select(row => new ScoreLine(row).Id));
    }

    [Fact]
    public void Request_asks_one_friends_legacy_scores_on_one_map()
    {
        string url = FriendRequest.Url(75, 2, "osu");

        Assert.Equal("https://osu.ppy.sh/api/v2/beatmaps/75/scores/users/2/all?mode=osu&legacy_only=1", url);
    }

    [Fact]
    public void Answer_gets_the_friends_username_before_each_user_id()
    {
        string answer = "{\"scores\":[{\"id\":1,\"user_id\":2},{\"id\":3,\"user_id\":2}]}";

        string named = FriendRequest.WithUsername(answer, "a\"b");

        string expected = "{\"scores\":[{\"id\":1,\"user\":{\"username\":\"a\\\"b\"},\"user_id\":2},"
            + "{\"id\":3,\"user\":{\"username\":\"a\\\"b\"},\"user_id\":2}]}";
        Assert.Equal(expected, named);
    }

    [Theory]
    [InlineData(0, 0, 0, 0, "No friends yet.")]
    [InlineData(14, 8, 0, 3, "8 / 14 checked")]
    [InlineData(14, 13, 1, 3, "13 / 14 checked, 1 failed")]
    [InlineData(14, 14, 0, 0, "None of your 14 friends have played this map yet.")]
    [InlineData(14, 14, 0, 3, null)]
    public void Progress_note_explains_the_board(int friends, int done, int failed, int rows, string? note)
    {
        FriendProgress progress = new FriendProgress(75, friends) { Checked = done, Failed = failed, Rows = rows };

        Assert.Equal(note, progress.Note());
    }

    [Fact]
    public void Book_reads_each_profiles_list_ignoring_case_and_sees_edits()
    {
        using FakeFolder folder = new FakeFolder();
        string path = Path.Combine(folder.Path, FriendBook.FileName);
        File.WriteAllText(path, "{\"profiles\":{\"Me\":[{\"id\":2,\"name\":\"peppy\"}]}}");
        FriendBook book = new FriendBook(path);

        Assert.Equal("peppy", book.Of("me").Single().Name);
        Assert.True(book.Has("ME", 2, "renamed"));
        Assert.True(book.Has("me", 0, "PEPPY"));
        Assert.False(book.Has("me", 3, "peppy"));
        Assert.Empty(book.Of("someone else"));

        File.WriteAllText(path, "{\"profiles\":{\"me\":[]}}");
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddSeconds(5));
        Assert.Empty(book.Of("me"));
    }

    [Fact]
    public void Book_survives_a_broken_file_and_saves_a_readable_one()
    {
        using FakeFolder folder = new FakeFolder();
        string path = Path.Combine(folder.Path, FriendBook.FileName);
        File.WriteAllText(path, "not json");
        FriendBook book = new FriendBook(path);

        Assert.Empty(book.Of("me"));
        book.Set("me", new List<Friend> { new Friend(2, "peppy") });

        Assert.Equal(2, new FriendBook(path).Of("ME").Single().Id);
    }

    [Fact]
    public void Ranking_shows_the_cache_at_once_then_grows_with_each_answer()
    {
        List<string> urls = new();
        List<int> delivered = new();
        int redraws = 0;
        NekiCalls calls = new NekiCalls(
            url => { urls.Add(url); return url.Contains("/users/22/") ? throw new InvalidOperationException() : url; },
            answer => new List<string> { Line(answer.Length, "x", answer.Length, 0, 11) },
            ModNames,
            work => work(),
            () => redraws++,
            new Dictionary<long, double>());
        List<Friend> friends = new() { new Friend(11, "ann"), new Friend(22, "bob"), new Friend(33, "cy") };
        FriendRanking ranking = new FriendRanking(work => work(), new RequestPacer(() => DateTime.UtcNow), wait => { });
        FriendQuestion question = new FriendQuestion(75, "osu", null, byPp: false);

        ranking.Ask(question, friends, (rows, total, failure) => delivered.Add(total), calls);

        Assert.Equal(new[] { 0, 1, 1, 2 }, delivered);
        Assert.Equal(3, redraws);
        Assert.Equal("2 / 3 checked, 1 failed", ranking.Note(75));
        Assert.Null(ranking.Note(76));

        urls.Clear();
        delivered.Clear();
        ranking.Ask(question, friends, (rows, total, failure) => delivered.Add(total), calls);

        Assert.Equal(new[] { "https://osu.ppy.sh/api/v2/beatmaps/75/scores/users/22/all?mode=osu&legacy_only=1" }, urls);
        Assert.Equal(new[] { 2, 2 }, delivered);
    }

    [Fact]
    public void A_newer_question_stops_the_older_one()
    {
        FriendRanking ranking = null!;
        List<string> urls = new();
        FriendQuestion first = new FriendQuestion(75, "osu", null, byPp: false);
        FriendQuestion second = new FriendQuestion(76, "osu", null, byPp: false);
        List<Friend> friends = new() { new Friend(11, "ann"), new Friend(22, "bob") };
        NekiCalls calls = null!;
        calls = new NekiCalls(
            url =>
            {
                urls.Add(url);
                if (url.Contains("/75/"))
                {
                    ranking.Ask(second, new List<Friend>(), (rows, total, failure) => { }, calls);
                }
                return "{}";
            },
            answer => new List<string>(),
            ModNames,
            work => work(),
            () => { },
            new Dictionary<long, double>());
        ranking = new FriendRanking(work => work(), new RequestPacer(() => DateTime.UtcNow), wait => { });

        ranking.Ask(first, friends, (rows, total, failure) => { }, calls);

        Assert.Single(urls);
        Assert.Equal("No friends yet.", ranking.Note(76));
    }

    private sealed class FakeFolder : IDisposable
    {
        public FakeFolder()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "nekiplus-friends-" + Guid.NewGuid());
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            Directory.Delete(Path, recursive: true);
        }
    }
}
