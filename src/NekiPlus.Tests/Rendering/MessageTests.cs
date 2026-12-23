using System.Globalization;
using NekiPlus.Runtime.Rendering;
using NekiPlus.Runtime.Rendering.Audio;
using NekiPlus.Runtime.Rendering.Messages;
using Xunit;

namespace NekiPlus.Tests.Rendering;

public sealed class MessageTests
{
    [Theory]
    [InlineData("en-US")]
    [InlineData("de-DE")]
    [InlineData("sv-SE")]
    [InlineData("fa-IR")]
    public void Every_report_comes_out_as_it_went_in(string culture)
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo(culture);
        try
        {
            RunNews news = Read(
                ReportLines.Progress(0.25, 118.5),
                ReportLines.Speed(1.0 / 3),
                ReportLines.Sound(new SoundReading(-14.25, -0.5, 0.75, 1.125)),
                ReportLines.Mistakes(new ReplayMistakes(new[] { 5, -7 }, new[] { 60, 1200 })));

            Assert.Equal((0.25, 118.5, 1.0 / 3), (news.Share, news.FramesPerSecond, news.Speed));
            Assert.Equal((-14.25, -0.5, 0.75, 1.125),
                (news.Sound!.Lufs, news.Sound.Peak, news.Sound.Left, news.Sound.Right));
            Assert.Equal(new[] { 5, -7 }, news.Mistakes!.Misses);
            Assert.Equal(new[] { 60, 1200 }, news.Mistakes.SliderBreaks);
            Assert.False(news.IsDone);
            Assert.Null(news.Problem);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Theory]
    [InlineData(new int[0], new int[0])]
    [InlineData(new[] { 5 }, new int[0])]
    [InlineData(new int[0], new[] { 5 })]
    public void Mistakes_of_one_kind_or_none_stay_apart(int[] misses, int[] sliderBreaks)
    {
        ReplayMistakes mistakes = Read(
            ReportLines.Mistakes(new ReplayMistakes(misses, sliderBreaks))).Mistakes!;

        Assert.Equal(misses, mistakes.Misses);
        Assert.Equal(sliderBreaks, mistakes.SliderBreaks);
    }

    [Fact]
    public void The_ends_come_out_as_they_went_in()
    {
        Assert.True(Read(ReportLines.Done).IsDone);
        Assert.Equal("the map  is gone", Read(ReportLines.Failed("the map\r\nis gone")).Problem);
        Assert.Equal("", Read(ReportLines.Failed("")).Problem);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("hello there")]
    [InlineData("score 1 2 3")]
    [InlineData("progress")]
    [InlineData("progress 0.9")]
    [InlineData("progress 0.9 x")]
    [InlineData("progress 0.9 1 2")]
    [InlineData("progress NaN 1")]
    [InlineData("speed")]
    [InlineData("speed 1,5")]
    [InlineData("speed Infinity")]
    [InlineData("speed 1e999")]
    [InlineData("sound 1 2 3")]
    [InlineData("sound 1 2 3 x")]
    [InlineData("mistakes 1 2")]
    [InlineData("mistakes 1 | 2 | 3")]
    [InlineData("mistakes 1 | 2x")]
    [InlineData("mistakes 99999999999 | 2")]
    [InlineData("done?")]
    [InlineData("done 1")]
    [InlineData("failedx")]
    public void A_report_that_makes_no_sense_changes_nothing(string line)
    {
        string[] good =
        {
            ReportLines.Progress(0.5, 60), ReportLines.Speed(1.5),
            ReportLines.Sound(new SoundReading(-14, -1, 0.5, 0.5)),
            ReportLines.Mistakes(new ReplayMistakes(new[] { 7 }, new[] { 8 })),
        };

        Assert.Equal(Describe(Read(good)), Describe(Read(good.Append(line).ToArray())));
    }

    [Fact]
    public void Every_command_comes_out_as_it_went_in()
    {
        PreviewWish wish = Obey(CommandLines.Pause(true), CommandLines.Seek(-1500),
            CommandLines.Set("DimLevel", 40), CommandLines.Set("VolumeMusic", 5),
            CommandLines.Set("DimLevel", 60));

        Assert.Equal((true, -1500), (wish.Paused, wish.SeekMs));
        Assert.Equal(new Dictionary<string, int> { ["DimLevel"] = 60, ["VolumeMusic"] = 5 },
            wish.Settings);
        Assert.False(Obey(CommandLines.Pause(true), CommandLines.Pause(false)).Paused);
    }

    [Theory]
    [InlineData("")]
    [InlineData("dance")]
    [InlineData("play now")]
    [InlineData("pause now")]
    [InlineData("seek")]
    [InlineData("seek soon")]
    [InlineData("seek 99999999999")]
    [InlineData("set DimLevel")]
    [InlineData("set DimLevel dark")]
    [InlineData("set DimLevel 5 6")]
    public void A_command_that_makes_no_sense_changes_nothing(string line)
    {
        foreach (bool paused in new[] { true, false })
        {
            PreviewWish wish = Obey(
                CommandLines.Pause(paused), "seek 12", "set DimLevel 40", line);

            Assert.Equal((paused, 12), (wish.Paused, wish.SeekMs));
            Assert.Equal(40, Assert.Single(wish.Settings).Value);
        }
    }

    private static RunNews Read(params string[] lines)
    {
        RunNews news = new RunNews();
        foreach (string line in lines)
        {
            ReportLines.Read(line, news);
        }
        return news;
    }

    private static PreviewWish Obey(params string[] lines)
    {
        PreviewWish wish = new PreviewWish();
        foreach (string line in lines)
        {
            CommandLines.Read(line, wish);
        }
        return wish;
    }

    private static string Describe(RunNews news)
    {
        return string.Join(" ", news.Share, news.FramesPerSecond, news.Speed, news.Sound!.Lufs,
            news.Sound.Right, string.Join(",", news.Mistakes!.Misses),
            string.Join(",", news.Mistakes.SliderBreaks), news.IsDone, news.Problem ?? "fine");
    }
}
