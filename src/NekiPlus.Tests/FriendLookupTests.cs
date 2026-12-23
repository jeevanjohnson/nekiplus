using System.Collections.Concurrent;
using NekiPlus.Runtime;
using Xunit;

namespace NekiPlus.Tests;

public sealed class FriendLookupTests : IDisposable
{
    private const string Profile = "me";
    private const string FoundAnn = "{\"id\":2,\"username\":\"ann\"}";
    private const string NobodyFound = "null";

    private readonly string folder = Path.Combine(
        Path.GetTempPath(), "nekiplus-lookup-" + Guid.NewGuid());
    private readonly BlockingCollection<Action> gameThread = new();
    private readonly FakeProfileScreen screen = new();
    private string answer = FoundAnn;

    public FriendLookupTests()
    {
        Directory.CreateDirectory(folder);
        NekiCalls calls = new(
            url => "", lines => new List<string>(), mods => Array.Empty<string>(),
            gameThread.Add, () => { }, new Dictionary<long, double>());
        FriendPanelView.Attach(screen, StorePath, Profile, calls,
            FakeProfileScreen.Names, name => answer, () => new List<string>());
        FriendPanelView.Open(screen);
    }

    private string StorePath => Path.Combine(folder, "neki.profile");

    private List<Friend> SavedFriends => FriendBook.Shared(StorePath).Of(Profile);

    [Fact]
    public void A_lookup_that_ends_in_the_friends_view_clears_the_box_and_redraws()
    {
        Action finish = LookUp("ann");
        int before = screen.Redraws;

        finish();

        Assert.Equal("ann", SavedFriends.Single().Name);
        Assert.Equal("", screen.Input.GetText());
        Assert.Equal(before + 1, screen.Redraws);
    }

    [Theory]
    [InlineData(FoundAnn, 1)]
    [InlineData(NobodyFound, 0)]
    public void A_lookup_that_ends_after_leaving_the_view_changes_nothing_on_screen(string found, int friends)
    {
        answer = found;
        Action finish = LookUp("ann");
        FriendPanelView.Leave(screen);
        screen.Input.SetText("my filter");
        int before = screen.Redraws;

        finish();

        Assert.Equal(friends, SavedFriends.Count);
        Assert.Equal("my filter", screen.Input.GetText());
        Assert.Equal(before, screen.Redraws);
    }

    [Fact]
    public void A_lookup_that_ends_after_the_screen_closed_still_adds_the_friend()
    {
        Action finish = LookUp("ann");
        screen.Closed = true;
        int before = screen.Redraws;

        finish();

        Assert.Equal("ann", SavedFriends.Single().Name);
        Assert.Equal(before, screen.Redraws);
    }

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }

    private Action LookUp(string name)
    {
        const int enter = 13;
        screen.Input.SetText(name);
        Assert.True(FriendPanelView.HandleKey(screen, enter));
        Assert.True(gameThread.TryTake(out Action? finish, TimeSpan.FromSeconds(10)));
        return finish!;
    }
}
