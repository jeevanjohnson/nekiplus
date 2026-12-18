using NekiPlus.Runtime;
using Xunit;

namespace NekiPlus.Tests;

public sealed class FriendProfileTests : IDisposable
{
    private readonly string folder = Path.Combine(
        Path.GetTempPath(), "nekiplus-profiles-" + Guid.NewGuid());
    private readonly string path;
    private readonly FriendBook book;

    public FriendProfileTests()
    {
        Directory.CreateDirectory(folder);
        path = Path.Combine(folder, FriendBook.FileName);
        book = new FriendBook(path);
    }

    [Fact]
    public void Rename_moves_list_and_case_only_rename_keeps_members()
    {
        book.Set("old", new() { new(2, "ann") });
        book.Rename("OLD", "new");
        FriendBook saved = new(path);
        Assert.Empty(saved.Of("old"));
        Assert.Equal(2, saved.Of("NEW").Single().Id);
        book.Rename("new", "NEW");
        Assert.Equal(2, new FriendBook(path).Of("new").Single().Id);
        Assert.Contains("NEW", File.ReadAllText(path));
    }

    [Fact]
    public void Clone_replaces_target_and_keeps_lists_independent()
    {
        book.Set("source", new() { new(2, "ann") });
        book.Set("target", new() { new(3, "bob") });
        book.Clone("SOURCE", "TARGET");
        book.Delete("source");
        Assert.Equal(2, new FriendBook(path).Of("target").Single().Id);
        book.Clone("missing", "target");
        Assert.Empty(new FriendBook(path).Of("target"));
    }

    [Fact]
    public void Merge_unions_ids_preserves_target_names_and_removes_source()
    {
        book.Set("source", new()
        {
            new(2, "old ann"), new(3, "bob"), new(3, "bob again")
        });
        book.Set("target", new() { new(2, "ann") });
        book.Merge("SOURCE", "TARGET");
        FriendBook saved = new(path);
        Assert.Empty(saved.Of("source"));
        Assert.Equal(new long[] { 2, 3 },
            saved.Of("target").Select(friend => friend.Id));
        Assert.Equal("ann", saved.Of("target")[0].Name);
        Assert.DoesNotContain("source", File.ReadAllText(path));
        book.Merge("missing", "target");
        Assert.Equal(2, new FriendBook(path).Of("target").Count);
    }

    [Fact]
    public void Same_identity_clone_and_merge_preserve_list()
    {
        book.Set("profile", new() { new(2, "ann") });
        string before = File.ReadAllText(path);
        book.Clone("profile", "PROFILE");
        book.Merge("PROFILE", "profile");
        Assert.Equal(before, File.ReadAllText(path));
        book.Delete("PROFILE");
        Assert.Empty(new FriendBook(path).Of("profile"));
        Assert.DoesNotContain("\"profile\":", File.ReadAllText(path));
        book.Delete("missing");
    }

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }
}

