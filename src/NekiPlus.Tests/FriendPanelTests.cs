using NekiPlus.Runtime;
using Xunit;

namespace NekiPlus.Tests;

public sealed class FriendPanelTests : IDisposable
{
    private readonly string folder = Path.Combine(
        Path.GetTempPath(), "nekiplus-panel-" + Guid.NewGuid());
    private readonly FriendBook book;

    public FriendPanelTests()
    {
        Directory.CreateDirectory(folder);
        book = new FriendBook(Path.Combine(folder, FriendBook.FileName));
    }

    [Fact]
    public void Add_saves_only_known_other_players_without_duplicates()
    {
        Assert.Equal("username not found.", FriendPanel.Add(book, "me", null));
        Assert.Equal("username not found.",
            FriendPanel.Add(book, "me", new Friend(0, "ann")));
        Assert.Equal("username not found.",
            FriendPanel.Add(book, "me", new Friend(2, " ")));
        Assert.Equal("you cannot add yourself.",
            FriendPanel.Add(book, "me", new Friend(1, "ME")));
        Assert.Null(FriendPanel.Add(book, "me", new Friend(2, "ann")));
        Assert.Equal("already a friend.",
            FriendPanel.Add(book, "ME", new Friend(2, "renamed")));
        Assert.Equal("already a friend.",
            FriendPanel.Add(book, "me", new Friend(3, "ANN")));
        Assert.Equal(2, new FriendBook(Path.Combine(folder,
            FriendBook.FileName)).Of("me").Single().Id);
    }

    [Fact]
    public void Clone_replaces_target_and_later_changes_leave_source_alone()
    {
        FriendPanel.Add(book, "source", new Friend(2, "ann"));
        FriendPanel.Add(book, "target", new Friend(3, "bob"));
        FriendPanel.Clone(book, "SOURCE", "TARGET");
        Assert.Equal(2, book.Of("target").Single().Id);
        FriendPanel.Remove(book, "target", 2);
        Assert.Empty(book.Of("target"));
        Assert.Single(book.Of("source"));
        FriendPanel.Clear(book, "source");
        Assert.Empty(book.Of("source"));
    }

    [Fact]
    public void Refresh_updates_members_and_keeps_known_answers()
    {
        List<string> requests = new();
        List<string> shown = new();
        NekiCalls calls = new(
            url => { requests.Add(url); return url; },
                        answer => new List<string>
            {
                answer.Contains("/users/2/")
                    ? "1|ann|500|100|0|1|200|0|0|0|1|0|2|1|1700000000|1"
                    : "2|bob|700|100|0|1|200|0|0|0|1|0|3|1|1700000000|1"
            },
            mods => Array.Empty<string>(),
            work => work(),
            () => { },
            new Dictionary<long, double>());
        FriendRanking ranking = new(work => work(),
            new RequestPacer(() => DateTime.UtcNow), wait => { });
        ranking.Ask(new FriendQuestion(75, "osu", null, false),
            new List<Friend> { new(2, "ann") },
                        (rows, count, error) => shown = rows, calls);
        Assert.Equal(1, new ScoreLine(shown.Single()).Id);
        ranking.Refresh(new List<Friend> { new(3, "bob") });
        Assert.Equal(2, new ScoreLine(shown.Single()).Id);
        ranking.Refresh(new List<Friend> { new(2, "ann") });
        Assert.Equal(2, requests.Count);
        Assert.Equal(1, new ScoreLine(shown.Single()).Id);
        ranking.Refresh(new List<Friend>());
        Assert.Equal("No friends yet.", ranking.Note(75));
        Assert.Empty(shown);
    }
    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }
}
