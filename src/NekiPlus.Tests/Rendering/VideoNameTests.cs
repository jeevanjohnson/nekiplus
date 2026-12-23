using NekiPlus.Runtime.Rendering.Client;
using Xunit;

namespace NekiPlus.Tests.Rendering;

public sealed class VideoNameTests
{
    [Fact]
    public void The_usual_pattern_names_everything()
    {
        Assert.Equal("cookiezi - xi - FREEDOM DiVE [FOUR DIMENSIONS] (HDHR)",
            VideoName.Example.From(VideoName.UsualPattern));
        Assert.Equal(VideoName.Example.From(VideoName.UsualPattern), VideoName.Example.From("  "));
    }

    [Fact]
    public void No_mods_leave_no_empty_brackets()
    {
        VideoName name = new VideoName("jay", "xi", "song", "Hard", string.Empty);

        Assert.Equal("jay - xi - song [Hard]", name.From(VideoName.UsualPattern));
        Assert.Equal("jay", name.From("{player} {mods}"));
    }

    [Fact]
    public void Letters_windows_refuses_are_replaced()
    {
        VideoName name = new VideoName("a/b", "x:y", "who?", "<3>", "HD");

        Assert.Equal("a_b x_y who_ _3_ {other}", name.From("{player} {artist} {title} {diff} {other}"));
        Assert.Equal("replay", name.From("..."));
        Assert.Equal(150, name.From(new string('a', 400)).Length);
    }

    [Fact]
    public void A_taken_name_gets_a_number()
    {
        string[] taken = { Path.Combine("out", "a.mp4"), Path.Combine("out", "a (2).mp4") };

        Assert.Equal(Path.Combine("out", "a (3).mp4"),
            VideoName.FreePath("out", "a", path => taken.Contains(path)));
        Assert.Equal(Path.Combine("out", "b.mp4"),
            VideoName.FreePath("out", "b", path => taken.Contains(path)));
    }
}
