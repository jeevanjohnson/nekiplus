using NekiPlus.Runtime;
using Xunit;

namespace NekiPlus.Tests;

public sealed class RankingMenuTests
{
    [Theory]
    [InlineData(RankingMenu.Local, RankingMenu.Score, 0)]
    [InlineData(RankingMenu.Local, RankingMenu.Pp, 5)]
    [InlineData(RankingMenu.Local, RankingMenu.Mods, 0)]
    [InlineData(RankingMenu.Local, RankingMenu.PpMods, 5)]
    [InlineData(RankingMenu.Global, RankingMenu.Score, 1)]
    [InlineData(RankingMenu.Global, RankingMenu.Pp, 101)]
    [InlineData(RankingMenu.Global, RankingMenu.Mods, 2)]
    [InlineData(RankingMenu.Global, RankingMenu.PpMods, 102)]
    [InlineData(RankingMenu.Friends, RankingMenu.Score, 201)]
    [InlineData(RankingMenu.Friends, RankingMenu.PpMods, 302)]
    public void Two_menus_make_one_pick(int scope, int sort, int pick)
    {
        Assert.Equal(pick, RankingMenu.Combine(scope, sort));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(1)]
    [InlineData(101)]
    [InlineData(2)]
    [InlineData(102)]
    [InlineData(201)]
    [InlineData(301)]
    [InlineData(202)]
    [InlineData(302)]
    public void A_pick_splits_into_the_two_menus_and_back(int pick)
    {
        Assert.Equal(pick, RankingMenu.Combine(RankingMenu.Scope(pick), RankingMenu.Sort(pick)));
    }

    [Fact]
    public void Local_offers_only_score_and_pp_and_online_pp_follows_the_map()
    {
        Assert.True(RankingMenu.OffersPp(RankingMenu.Local, ppEntriesShown: false));
        Assert.False(RankingMenu.OffersMods(RankingMenu.Local));
        Assert.False(RankingMenu.OffersPpMods(RankingMenu.Local, ppEntriesShown: true));
        Assert.False(RankingMenu.OffersPp(RankingMenu.Friends, ppEntriesShown: false));
        Assert.True(RankingMenu.OffersMods(RankingMenu.Friends));
        Assert.True(RankingMenu.OffersPpMods(RankingMenu.Global, ppEntriesShown: true));
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(5, 5)]
    [InlineData(0, 0)]
    public void Offline_keeps_only_local_rankings(int ranking, int offline)
    {
        Assert.Equal(offline, RankingMenu.Offline(ranking));
    }
}
