using NekiPlus.Runtime;
using Xunit;

namespace NekiPlus.Tests;

public sealed class RankingMenuTests
{
    private const int Local = 0;
    private const int LocalPerformance = 5;

    [Theory]
    [InlineData(Local, false, false, "[Local] | Global | Friends", "[Score] | pp")]
    [InlineData(LocalPerformance, false, false, "[Local] | Global | Friends", "Score | [pp]")]
    [InlineData(RankingChoice.Top, false, false, "Local | [Global] | Friends", "[Score] | pp | Mods | pp + Mods")]
    [InlineData(RankingChoice.Top, true, false, "Local | [Global] | Friends", "Score | [pp] | Mods | pp + Mods")]
    [InlineData(
        RankingChoice.SelectedMods, false, false, "Local | [Global] | Friends", "Score | pp | [Mods] | pp + Mods")]
    [InlineData(
        RankingChoice.SelectedMods, true, false, "Local | [Global] | Friends", "Score | pp | Mods | [pp + Mods]")]
    [InlineData(RankingChoice.Top, true, true, "Local | Global | [Friends]", "Score | [pp] | Mods | pp + Mods")]
    [InlineData(
        RankingChoice.SelectedMods, false, true, "Local | Global | [Friends]", "Score | pp | [Mods] | pp + Mods")]
    public void A_saved_pick_is_selected_at_the_start(
        int ranking, bool byPp, bool friends, string scopes, string sorts)
    {
        MenuScreen screen = new MenuScreen(ranking, byPp, friends);

        Assert.Equal(scopes, screen.Scopes);
        Assert.Equal(sorts, screen.Sorts);
    }

    [Theory]
    [InlineData("Local", "Score", Local, false, false)]
    [InlineData("Local", "pp", LocalPerformance, false, false)]
    [InlineData("Global", "Score", RankingChoice.Top, false, false)]
    [InlineData("Global", "pp", RankingChoice.Top, true, false)]
    [InlineData("Global", "Mods", RankingChoice.SelectedMods, false, false)]
    [InlineData("Global", "pp + Mods", RankingChoice.SelectedMods, true, false)]
    [InlineData("Friends", "Score", RankingChoice.Top, false, true)]
    [InlineData("Friends", "pp", RankingChoice.Top, true, true)]
    [InlineData("Friends", "Mods", RankingChoice.SelectedMods, false, true)]
    [InlineData("Friends", "pp + Mods", RankingChoice.SelectedMods, true, true)]
    public void A_pick_is_saved_and_is_selected_after_a_restart(
        string scope, string sort, int ranking, bool byPp, bool friends)
    {
        MenuScreen screen = new MenuScreen();
        screen.PickScope(scope);
        screen.OpenRanked();
        screen.PickSort(sort);

        AssertSaved(screen, ranking, byPp, friends);
        MenuScreen restarted = new MenuScreen(ranking, byPp, friends);
        Assert.Contains($"[{scope}]", restarted.Scopes);
        Assert.Contains($"[{sort}]", restarted.Sorts);
    }

    [Fact]
    public void Friends_by_pp_comes_back_after_maps_without_it()
    {
        MenuScreen screen = new MenuScreen();
        screen.OpenRanked();
        screen.PickScope("Friends");
        screen.OpenRanked();
        screen.PickSort("pp");

        screen.OpenLoved();
        Assert.Equal("Local | Global | [Friends]", screen.Scopes);
        Assert.Equal("[Score] | Mods", screen.Sorts);

        screen.OpenGraveyard();
        Assert.Equal("Local | [Global]", screen.Scopes);
        Assert.Equal("[Score] | Mods", screen.Sorts);

        screen.OpenRanked();
        Assert.Equal("Local | Global | [Friends]", screen.Scopes);
        Assert.Equal("Score | [pp] | Mods | pp + Mods", screen.Sorts);
        AssertSaved(screen, RankingChoice.Top, byPp: true, friends: true);
    }

    [Theory]
    [InlineData(3, 75)]
    [InlineData(0, 75)]
    [InlineData(4, 0)]
    public void A_map_without_a_leaderboard_has_no_friends(int status, int beatmapId)
    {
        MenuScreen screen = new MenuScreen(friends: true);

        screen.Open(status, beatmapId);

        Assert.Equal("Local | [Global]", screen.Scopes);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    public void A_map_with_a_leaderboard_has_friends(int status)
    {
        MenuScreen screen = new MenuScreen(friends: true);

        screen.Open(status, beatmapId: 75);

        Assert.Equal("Local | Global | [Friends]", screen.Scopes);
    }

    [Fact]
    public void Going_offline_shows_at_the_next_fill()
    {
        MenuScreen screen = new MenuScreen(friends: true) { Offline = true };

        screen.OpenGraveyard();

        Assert.Equal("[Local]", screen.Scopes);
        AssertSaved(screen, Local, byPp: false, friends: true);
    }

    [Fact]
    public void Local_offers_pp_on_every_map()
    {
        MenuScreen screen = new MenuScreen(LocalPerformance);

        screen.OpenGraveyard();

        Assert.Equal("Score | [pp]", screen.Sorts);
    }

    [Fact]
    public void With_no_map_nothing_changes()
    {
        MenuScreen screen = new MenuScreen(byPp: true, friends: true) { Offline = true };

        screen.OpenNoMap();

        Assert.Equal(0, screen.Fills);
        AssertSaved(screen, RankingChoice.Top, byPp: true, friends: true);
    }

    [Fact]
    public void No_map_does_not_forget_what_the_menus_show()
    {
        MenuScreen screen = new MenuScreen();
        screen.OpenGraveyard();
        int fills = screen.Fills;

        screen.OpenNoMap();
        screen.OpenGraveyard();

        Assert.Equal(fills, screen.Fills);
    }

    [Fact]
    public void Menus_are_filled_only_when_they_change()
    {
        MenuScreen screen = new MenuScreen();

        screen.OpenRanked();
        Assert.Equal(0, screen.Fills);

        screen.OpenLoved();
        Assert.Equal(1, screen.Fills);

        screen.OpenLoved();
        Assert.Equal(1, screen.Fills);

        screen.OpenGraveyard();
        Assert.Equal(3, screen.Fills);
    }

    [Theory]
    [InlineData(RankingChoice.Top, Local, "[Score] | pp")]
    [InlineData(RankingChoice.SelectedMods, Local, "[Score] | pp")]
    [InlineData(Local, Local, "[Score] | pp")]
    [InlineData(LocalPerformance, LocalPerformance, "Score | [pp]")]
    public void Offline_only_local_is_offered_and_saved(int ranking, int saved, string sorts)
    {
        MenuScreen screen = new MenuScreen(ranking, offline: true);

        Assert.Equal("[Local]", screen.Scopes);
        Assert.Equal(sorts, screen.Sorts);
        AssertSaved(screen, saved, byPp: false, friends: false);
    }

    [Theory]
    [InlineData("Mods", Local, "[Score] | pp")]
    [InlineData("pp + Mods", LocalPerformance, "Score | [pp]")]
    public void Local_with_mods_becomes_plain_local(string sort, int saved, string sorts)
    {
        MenuScreen screen = new MenuScreen();
        screen.OpenRanked();
        screen.PickSort(sort);
        screen.OpenRanked();

        screen.PickScope("Local");
        screen.OpenRanked();

        AssertSaved(screen, saved, byPp: false, friends: false);
        Assert.Equal(sorts, screen.Sorts);
    }

    [Fact]
    public void Another_scope_on_a_map_without_pp_forgets_the_pp_pick()
    {
        MenuScreen screen = new MenuScreen(byPp: true);
        screen.OpenLoved();

        screen.PickScope("Friends");
        screen.OpenRanked();

        AssertSaved(screen, RankingChoice.Top, byPp: false, friends: true);
        Assert.Equal("[Score] | pp | Mods | pp + Mods", screen.Sorts);
    }

    [Theory]
    [InlineData(RankingChoice.Top, false, false, "pp", true)]
    [InlineData(RankingChoice.Top, true, false, "Score", true)]
    [InlineData(RankingChoice.SelectedMods, false, false, "pp + Mods", true)]
    [InlineData(RankingChoice.Top, false, false, "Score", false)]
    [InlineData(RankingChoice.Top, false, false, "Mods", false)]
    [InlineData(RankingChoice.Top, false, false, "pp + Mods", false)]
    [InlineData(RankingChoice.Top, false, true, "pp", false)]
    [InlineData(Local, false, false, "pp", false)]
    public void Only_a_pp_switch_on_a_global_board_just_sorts_again(
        int ranking, bool byPp, bool friends, string sort, bool onlyResorts)
    {
        MenuScreen screen = new MenuScreen(ranking, byPp, friends);

        screen.PickSort(sort);

        Assert.Equal(onlyResorts, screen.LastPickOnlyResorted);
    }

    [Theory]
    [InlineData(false, "Friends")]
    [InlineData(true, "Global")]
    public void Moving_between_global_and_friends_fetches_scores(bool friends, string scope)
    {
        MenuScreen screen = new MenuScreen(byPp: true, friends: friends);
        screen.OpenLoved();

        screen.PickScope(scope);

        Assert.False(screen.LastPickOnlyResorted);
    }

    private static void AssertSaved(MenuScreen screen, int ranking, bool byPp, bool friends)
    {
        Assert.Equal((ranking, byPp, friends), (screen.Saved.Ranking, screen.Saved.ByPp, screen.Saved.Friends));
    }
}
