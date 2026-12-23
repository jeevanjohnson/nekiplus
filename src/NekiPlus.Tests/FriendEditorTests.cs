using NekiPlus.Runtime;
using Xunit;

namespace NekiPlus.Tests;

public sealed class FriendEditorTests : IDisposable
{
    private const string Profile = "me";
    private const string FoundAnn = "{\"id\":2,\"username\":\"ann\"}";
    private const string NobodyFound = "null";

    private readonly string folder = Path.Combine(
        Path.GetTempPath(), "nekiplus-editor-" + Guid.NewGuid());
    private readonly Queue<Action> gameThread = new();
    private readonly List<string> profiles = new() { "ME", "empty", "full" };
    private readonly FriendBook book;
    private readonly FriendEditor editor;
    private Func<string, string> lookUp = _ => FoundAnn;
    private int saves;
    private int added;

    public FriendEditorTests()
    {
        Directory.CreateDirectory(folder);
        book = new FriendBook(BookPath);
        book.Set("full", new List<Friend> { new(9, "zed") });
        editor = new FriendEditor(book, Profile, new FriendEditorCalls(
            name => lookUp(name), () => profiles,
            work => work(), gameThread.Enqueue, () => saves++));
        editor.Added += () => added++;
    }

    private string BookPath => Path.Combine(folder, FriendBook.FileName);

    private string[] Names => editor.Friends.Select(friend => friend.Name).ToArray();

    [Fact]
    public void A_found_player_is_added_saved_and_named()
    {
        editor.Add("  Ann ");
        Assert.Equal("looking up username…", editor.Note);
        Assert.Empty(editor.Friends);

        gameThread.Dequeue()();

        Assert.Equal(new[] { "ann" }, Names);
        Assert.Equal(("added ann.", FriendNoteTone.Good), (editor.Note, editor.Tone));
        Assert.Equal((1, 1), (added, saves));
        Assert.Equal(2, new FriendBook(BookPath).Of(Profile).Single().Id);
    }

    [Theory]
    [InlineData(NobodyFound, "username not found.")]
    [InlineData("{\"id\":4,\"username\":\"Me\"}", "you cannot add yourself.")]
    [InlineData("{\"id\":1,\"username\":\"renamed\"}", "already a friend.")]
    [InlineData("not an answer", "could not look up username.")]
    public void A_player_who_cannot_be_added_changes_nothing(string answer, string note)
    {
        Fill("bob");
        lookUp = _ => answer;

        editor.Add("someone");
        gameThread.Dequeue()();

        Assert.Equal(new[] { "bob" }, Names);
        Assert.Equal((note, FriendNoteTone.Bad), (editor.Note, editor.Tone));
        Assert.Equal(0, added);
    }

    [Fact]
    public void A_failed_request_is_told_and_the_next_one_works()
    {
        lookUp = _ => throw new InvalidOperationException();
        editor.Add("ann");
        gameThread.Dequeue()();
        Assert.Equal("could not look up username.", editor.Note);

        lookUp = _ => FoundAnn;
        editor.Add("ann");
        gameThread.Dequeue()();
        Assert.Equal(new[] { "ann" }, Names);
    }

    [Fact]
    public void Nothing_else_can_start_while_a_name_is_looked_up()
    {
        Fill("bob");
        editor.Add(" ");
        Assert.Empty(gameThread);

        editor.Add("ann");
        editor.Add("ann");
        editor.AskClear();
        editor.PickProfile();

        Assert.Single(gameThread);
        Assert.Equal(FriendEditorStep.List, editor.Step);
    }

    [Theory]
    [InlineData(2, new[] { "a", "c" })]
    [InlineData(3, new[] { "a", "b" })]
    public void Undo_puts_a_removed_friend_back_in_place(long id, string[] left)
    {
        Fill("a", "b", "c");
        Friend friend = editor.Friends.Single(one => one.Id == id);

        editor.Remove(friend);
        Assert.Equal(left, Names);
        Assert.Equal("removed " + friend.Name + ".", editor.Note);
        Assert.True(editor.CanUndo);

        editor.Undo();
        Assert.Equal(new[] { "a", "b", "c" }, Names);
        Assert.False(editor.CanUndo);
    }

    [Fact]
    public void Undo_is_gone_after_the_next_step()
    {
        Fill("a", "b");
        editor.Remove(editor.Friends[0]);
        editor.AskClear();
        editor.Cancel();
        Assert.False(editor.CanUndo);
        editor.Undo();
        Assert.Equal(new[] { "b" }, Names);
    }

    [Fact]
    public void Clearing_asks_first()
    {
        editor.AskClear();
        Assert.Equal(FriendEditorStep.List, editor.Step);
        Fill("a", "b");

        editor.AskClear();
        editor.Cancel();
        editor.Confirm();
        Assert.Equal(2, Names.Length);

        editor.AskClear();
        editor.Confirm();
        Assert.Empty(Names);
        Assert.Equal(FriendEditorStep.List, editor.Step);
    }

    [Fact]
    public void Cloning_asks_only_before_replacing_friends()
    {
        Fill("a", "b");
        editor.PickProfile();
        Assert.Equal(FriendEditorStep.PickProfile, editor.Step);
        Assert.Equal(new[] { "empty", "full" }, editor.OtherProfiles);

        editor.CloneTo("empty");
        Assert.Equal(2, editor.FriendsOf("empty"));
        Assert.Equal("copied to empty.", editor.Note);

        editor.CloneTo("full");
        Assert.Equal(FriendEditorStep.AskReplace, editor.Step);
        editor.Cancel();
        Assert.Equal(1, editor.FriendsOf("full"));

        editor.CloneTo("full");
        editor.Confirm();
        Assert.Equal(2, editor.FriendsOf("full"));
        Assert.Equal(new[] { "a", "b" }, Names);
    }

    [Fact]
    public void Cloning_without_another_profile_says_so()
    {
        Fill("a");
        profiles.RemoveAll(name => name != "ME");
        editor.PickProfile();
        Assert.Equal(FriendEditorStep.List, editor.Step);
        Assert.Equal("there is no other profile yet.", editor.Note);
    }

    [Fact]
    public void A_list_that_cannot_be_saved_is_told()
    {
        Fill("a", "b");
        Directory.CreateDirectory(BookPath + ".tmp");
        saves = 0;

        editor.Remove(editor.Friends[0]);

        Assert.Equal(("could not save the list.", FriendNoteTone.Bad), (editor.Note, editor.Tone));
        Assert.Equal(0, saves);
        Assert.False(editor.CanUndo);
    }

    [Fact]
    public void The_words_fit_one_friend_and_more()
    {
        Assert.Equal("me's list is empty", FriendWords.Whose("me", 0));
        Assert.Equal("1 friend on me's list", FriendWords.Whose("me", 1));
        Assert.Equal("remove all 3 friends?", FriendWords.AskClear(3));
        Assert.Equal("replace al's 1 friend with these 2?", FriendWords.AskReplace("al", 1, 2));
        Assert.Equal("replace al's 5 friends with this one?", FriendWords.AskReplace("al", 5, 1));
    }

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }

    private void Fill(params string[] names)
    {
        book.Set(Profile, names.Select(
            (name, index) => new Friend(index + 1, name)).ToList());
    }
}
