using NekiPlus.Runtime;
using Xunit;

namespace NekiPlus.Tests;

public sealed class RankingChoiceTests
{
    private const int Local = 0;
    private const int LocalPerformance = 5;

    [Theory]
    [InlineData(RankingChoice.Top)]
    [InlineData(RankingChoice.SelectedMods)]
    public void A_pp_twin_splits_back_into_its_ranking_and_the_pp_flag(int ranking)
    {
        int twin = RankingChoice.PpTwin(ranking);

        Assert.True(RankingChoice.IsPp(twin));
        Assert.Equal(ranking, RankingChoice.Base(twin));
        Assert.False(RankingChoice.IsPp(ranking));
        Assert.Equal(ranking, RankingChoice.Base(ranking));
    }

    [Fact]
    public void Shows_the_pp_twin_only_when_picked_and_offered()
    {
        int top = RankingChoice.Top;

        Assert.Equal(RankingChoice.PpTwin(top), RankingChoice.Shown(top, byPp: true, friends: false, ppEntriesShown: true));
        Assert.Equal(top, RankingChoice.Shown(top, byPp: true, friends: false, ppEntriesShown: false));
        Assert.Equal(top, RankingChoice.Shown(top, byPp: false, friends: false, ppEntriesShown: true));
        Assert.Equal(Local, RankingChoice.Shown(Local, byPp: true, friends: false, ppEntriesShown: true));
        Assert.Equal(LocalPerformance, RankingChoice.Shown(LocalPerformance, byPp: true, friends: false, ppEntriesShown: true));
    }

    [Theory]
    [InlineData(4, true)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    [InlineData(7, false)]
    [InlineData(2, false)]
    [InlineData(0, false)]
    public void Only_ranked_and_approved_maps_give_pp(int status, bool givesPp)
    {
        Assert.Equal(givesPp, MapStatus.GivesPp(status));
    }
}
