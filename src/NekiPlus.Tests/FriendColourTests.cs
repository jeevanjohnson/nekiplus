using NekiPlus.Runtime;
using Xunit;

namespace NekiPlus.Tests;

public sealed class FriendColourTests : IDisposable
{
    private const int Local = 0;
    private const int LocalPp = 5;

    private readonly string folder = Path.Combine(
        Path.GetTempPath(), "nekiplus-colour-" + Guid.NewGuid());
    private readonly string profileStore;

    public FriendColourTests()
    {
        Directory.CreateDirectory(folder);
        profileStore = Path.Combine(folder, "profiles");
        string path = Path.Combine(folder, FriendBook.FileName);
        new FriendBook(path).Set("me", new List<Friend> { new(2, "jay") });
    }

    private sealed record FakeScore(string Player, long PlayerId) : INekiScore
    {
        public long OnlineId => 1;
        public long Points => 1;
        public int Combo => 1;
        public int Mode => 0;

        public INekiScore CopyAtRank(int rank)
        {
            return this;
        }
    }

    [Theory]
    [InlineData(RankingChoice.Top, false, true)]
    [InlineData(RankingChoice.SelectedMods, false, true)]
    [InlineData(RankingChoice.Top, true, false)]
    [InlineData(RankingChoice.SelectedMods, true, false)]
    [InlineData(Local, false, false)]
    [InlineData(LocalPp, false, false)]
    [InlineData(Local, true, false)]
    public void Friends_are_yellow_only_on_global_rankings(int ranking, bool friends, bool yellow)
    {
        FakeScore score = new("jay", 2);

        Assert.Equal(yellow, FriendColour.Shows(friends, ranking, profileStore, "me", score));
    }

    [Fact]
    public void Strangers_stay_white_on_global_rankings()
    {
        FakeScore score = new("stranger", 3);

        Assert.False(FriendColour.Shows(false, RankingChoice.Top, profileStore, "me", score));
    }

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }
}
