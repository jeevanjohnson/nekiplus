using NekiPlus.Runtime;
using Xunit;

namespace NekiPlus.Tests;

public sealed class ScorePagesTests
{
    private const long ScoreId = 4_429_758_207;
    private const long PlayerId = 124_493;
    private const int Osu = 0;

    private sealed record FakeScore(long OnlineId, long PlayerId, int Mode) : INekiScore
    {
        public long Points => 0;

        public int Combo => 0;

        public string Player => "someone";

        public INekiScore CopyAtRank(int rank)
        {
            return this;
        }
    }

    [Theory]
    [InlineData(0, "osu")]
    [InlineData(1, "taiko")]
    [InlineData(2, "fruits")]
    [InlineData(3, "mania")]
    public void Each_mode_has_its_own_pages(int mode, string name)
    {
        FakeScore score = new(ScoreId, PlayerId, mode);

        Assert.Equal($"https://osu.ppy.sh/scores/{name}/4429758207", ScorePages.OfScore(score));
        Assert.Equal($"https://osu.ppy.sh/users/124493/{name}", ScorePages.OfPlayer(score));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void An_unknown_id_has_no_page(long unknown)
    {
        Assert.Null(ScorePages.OfScore(new FakeScore(unknown, PlayerId, Osu)));
        Assert.Null(ScorePages.OfPlayer(new FakeScore(ScoreId, unknown, Osu)));
    }

    [Fact]
    public void One_known_id_is_enough_for_its_own_page()
    {
        Assert.NotNull(ScorePages.OfScore(new FakeScore(ScoreId, 0, Osu)));
        Assert.NotNull(ScorePages.OfPlayer(new FakeScore(0, PlayerId, Osu)));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void An_unknown_mode_has_no_page(int mode)
    {
        FakeScore score = new(ScoreId, PlayerId, mode);

        Assert.Null(ScorePages.OfScore(score));
        Assert.Null(ScorePages.OfPlayer(score));
    }
}
