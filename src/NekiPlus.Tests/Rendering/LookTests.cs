using NekiPlus.Runtime.Rendering.Client;
using NekiPlus.Runtime.Rendering.Jobs;
using Xunit;

namespace NekiPlus.Tests.Rendering;

public sealed class LookTests : IDisposable
{
    private readonly string folder = Directory.CreateDirectory(Path.Combine(
        Path.GetTempPath(), "nekiplus-look-" + Guid.NewGuid())).FullName;

    private string BookPath => Path.Combine(folder, LookBook.FileName);

    [Fact]
    public void A_saved_look_comes_back_whole()
    {
        Look look = new Look
        {
            Skin = "mine", CursorPercent = 40, Switches = new List<string> { "InstantFade" }, ShowMods = false,
            DimPercent = 80, HudParts = { "pp", "rank" },
        };

        new LookBook(BookPath).Save(" for shorts ", look);
        SavedLook saved = Assert.Single(new LookBook(BookPath).Looks);

        Assert.Equal("for shorts", saved.Name);
        Assert.True(saved.Look.IsSameAs(look));
    }

    [Fact]
    public void Changing_a_look_later_does_not_change_the_saved_one()
    {
        Look look = new Look { HudParts = { "pp" } };
        LookBook book = new LookBook(BookPath);
        book.Save("mine", look);

        look.HudParts.Add("rank");
        look.DimPercent = 50;

        Assert.False(book.Looks[0].Look.IsSameAs(look));
    }

    [Fact]
    public void A_look_with_a_taken_name_replaces_the_old_one()
    {
        LookBook book = new LookBook(BookPath);

        book.Save("Mine", new Look { DimPercent = 1 });
        book.Save("mine", new Look { DimPercent = 2 });
        book.Save("", new Look());

        Assert.Equal(new[] { "Mine", "my look 1" }, book.Looks.Select(look => look.Name));
        Assert.Equal(2, book.Looks[0].Look.DimPercent);
        Assert.Equal("my look 2", book.FreeName);
    }

    [Fact]
    public void A_removed_look_stays_removed()
    {
        LookBook book = new LookBook(BookPath);
        book.Save("one", new Look());
        book.Save("two", new Look());

        book.Remove(book.Looks[0]);

        Assert.Equal("two", Assert.Single(new LookBook(BookPath).Looks).Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("[{ half")]
    [InlineData("null")]
    public void A_broken_look_file_opens_empty(string text)
    {
        File.WriteAllText(BookPath, text);

        Assert.Empty(new LookBook(BookPath).Looks);
    }

    [Fact]
    public void A_look_whose_skin_was_deleted_uses_the_game_skin()
    {
        LookShelf shelf = new LookShelf(new Look { Skin = "now" },
            new[] { "Default", "now" }, Array.Empty<HudPart>(), new LookBook(BookPath), null!);

        Assert.Equal("now", shelf.Ready(new Look { Skin = "gone" }).Skin);
        Assert.Equal("Default", shelf.Ready(new Look { Skin = "Default" }).Skin);
    }

    [Fact]
    public void Skins_are_the_folders_in_osu_with_the_default_one_first()
    {
        Assert.Equal(new[] { "Default" }, SkinList.In(folder));
        foreach (string name in new[] { "zebra", "Apple", "default" })
        {
            Directory.CreateDirectory(Path.Combine(folder, "Skins", name));
        }

        Assert.Equal(new[] { "Default", "Apple", "zebra" }, SkinList.In(folder));
    }

    [Fact]
    public void Hud_parts_are_shown_and_hidden_one_by_one()
    {
        string[] layout =
        {
            "[pp]", "Visible = 1", "X = 3", "[rank]", "Visible = 0", "[image#2]", "Visible = 1",
        };
        Assert.Equal(new[] { "pp", "image" }, HudParts.ShownIn(layout));

        List<string> lines = HudParts.With(layout, new[] { "rank", "ur" });

        Assert.Equal(new[] { "ur", "rank" }, HudParts.ShownIn(lines));
        Assert.Contains("X = 3", lines);
        Assert.Equal(layout, HudParts.With(layout, new[] { "pp", "image" }));
    }

    [Fact]
    public void A_switch_takes_along_what_it_cannot_work_without()
    {
        GameSwitch shaders = GameSwitches.All.Single(one => one.Key == "Shaders");
        GameSwitch softening = GameSwitches.All.Single(one => one.Key == "BloomSoftening");

        List<string> on = GameSwitches.With(new[] { "InstantFade" }, softening, true);

        Assert.Equal(new[] { "InstantFade", "BloomSoftening", "Shaders" }, on);
        Assert.Equal(new[] { "InstantFade" }, GameSwitches.With(on, shaders, false));
        Assert.Equal(new[] { "InstantFade", "Shaders" }, GameSwitches.With(on, softening, false));
    }

    [Fact]
    public void Every_switch_reaches_the_hidden_neki()
    {
        RenderChoices choices = new RenderChoices { Look = new Look { Switches = { "Shaders" } } };

        Dictionary<string, string> values = WorkerSettings.For(choices, new WorkerJob());

        Assert.Equal(new[] { "CursorTrail", "Shaders", "SnakingSliders" }, GameSwitches.All
            .Select(one => one.Key).Where(key => values[key] == "1").OrderBy(key => key));
        Assert.All(GameSwitches.All, one => Assert.Contains(one.Key, values.Keys));
    }

    [Fact]
    public void The_players_gamma_can_be_left_out()
    {
        const string gamma = "GameplayGammaByAR";
        RenderChoices with = new RenderChoices();
        RenderChoices without = new RenderChoices { Look = new Look { IgnoresGamma = true } };

        Assert.DoesNotContain(gamma, WorkerSettings.For(with, new WorkerJob()).Keys);
        Assert.Equal("", WorkerSettings.For(without, new WorkerJob())[gamma]);
        Assert.Equal(new[] { SlowPart.Gamma }, with.SlowChanges(without));
        Assert.False(with.Look.IsSameAs(without.Look));
    }

    [Fact]
    public void Only_hud_parts_that_can_appear_are_offered()
    {
        string[] none = Array.Empty<string>();

        Assert.DoesNotContain(HudParts.For(none, 0), part => part.IsOwn);
        Assert.Contains(HudParts.For(new[] { "[text]" }, 0), part => part.Key == "text");
        Assert.Contains(HudParts.For(none, 0), part => part.Key == "aimerror");
        Assert.DoesNotContain(HudParts.For(none, 3), part => part.Key == "aimerror");
    }

    [Fact]
    public void Mistake_jumps_land_before_the_mistake_and_can_go_back_twice()
    {
        int[] mistakes = { 300, 10_000, 20_000 };

        Assert.Equal(0, MistakeJump.Next(mistakes, -500));
        Assert.Equal(9_300, MistakeJump.Next(mistakes, 5_000));
        Assert.Equal(19_300, MistakeJump.Next(mistakes, 9_300));
        Assert.Null(MistakeJump.Next(mistakes, 19_300));
        Assert.Equal(9_300, MistakeJump.Previous(mistakes, 19_500));
        Assert.Equal(19_300, MistakeJump.Previous(mistakes, 25_000));
        Assert.Null(MistakeJump.Previous(mistakes, 100));
    }

    [Fact]
    public void Typing_keeps_to_the_wanted_letters_and_length()
    {
        TextEntry entry = new TextEntry(4, char.IsDigit);
        entry.Open("1");

        entry.Type("2x34567");
        Assert.Equal("1234", entry.Text);

        entry.Type("\b\b\b\b\b\b9");
        Assert.Equal("9", entry.Text);
    }

    public void Dispose()
    {
        Directory.Delete(folder, true);
    }
}
