using NekiPlus.Runtime;
using Xunit;

namespace NekiPlus.Tests;

public sealed class ProfileBoardsTests
{
    private const int Global = 1;
    private const int FriendsPpMods = 302;

    [Fact]
    public void SameProfileReusesItsList()
    {
        Assert.Equal(ProfileBoards.Tag(Global, "ann"), ProfileBoards.Tag(Global, "ANN"));
    }

    [Fact]
    public void AnotherProfileNeverReusesTheList()
    {
        Assert.NotEqual(ProfileBoards.Tag(Global, "ann"), ProfileBoards.Tag(Global, "bob"));
        Assert.NotEqual(ProfileBoards.Tag(FriendsPpMods, "ann"), ProfileBoards.Tag(Global, "bob"));
    }

    [Fact]
    public void BoardsOfOneProfileStayApart()
    {
        Assert.NotEqual(ProfileBoards.Tag(Global, "ann"), ProfileBoards.Tag(FriendsPpMods, "ann"));
    }

    [Fact]
    public void NoProfileCountsAsOneProfile()
    {
        Assert.Equal(ProfileBoards.Tag(Global, null), ProfileBoards.Tag(Global, string.Empty));
    }
}
