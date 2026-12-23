using NekiPlus.Runtime.Rendering.Client;
using NekiPlus.Runtime.Rendering.Jobs;
using Xunit;

namespace NekiPlus.Tests.Rendering;

public sealed class ChoiceTests
{
    [Theory]
    [InlineData("1600x900", 1600, 900)]
    [InlineData("1281×721", 1280, 720)]
    [InlineData("1280X1024", 1280, 1024)]
    [InlineData("7680x4320", 7680, 4320)]
    public void A_typed_size_is_read_and_made_even(string text, int width, int height)
    {
        Assert.Equal((width, height), RenderChoices.ReadSize(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("1920")]
    [InlineData("1920x")]
    [InlineData("axb")]
    [InlineData("320x240")]
    [InlineData("8000x4000")]
    [InlineData("1080x1920")]
    [InlineData("900x900")]
    public void A_size_neki_cannot_draw_is_refused(string text)
    {
        Assert.Null(RenderChoices.ReadSize(text));
    }

    [Theory]
    [InlineData(1280, 720, "720p")]
    [InlineData(3840, 2160, "4K")]
    [InlineData(1280, 1024, "1280×1024")]
    public void Sizes_have_a_short_name(int width, int height, string name)
    {
        Assert.Equal(name, new RenderChoices { Width = width, Height = height }.SizeName);
    }

    [Fact]
    public void Auto_takes_the_first_working_graphics_card_or_else_the_cpu()
    {
        Assert.Equal(Encoder.Amf, EncoderBook.Pick(Encoder.Auto, new[] { Encoder.Qsv, Encoder.Amf }));
        Assert.Equal(Encoder.X264, EncoderBook.Pick(Encoder.Auto, Array.Empty<Encoder>()));
        Assert.Equal(Encoder.Qsv, EncoderBook.Pick(Encoder.Qsv, new[] { Encoder.Nvenc }));
    }

    [Fact]
    public void Every_encoder_has_settings_for_every_quality()
    {
        Encoder[] real = Enum.GetValues<Encoder>().Where(encoder => encoder != Encoder.Auto).ToArray();
        string[] all = real
            .SelectMany(encoder => Enum.GetValues<VideoQuality>()
                .Select(quality => EncoderBook.Arguments(encoder, quality)))
            .ToArray();

        Assert.Equal(all.Length, all.Distinct().Count());
        Assert.All(all, arguments => Assert.Contains("-c:v ", arguments));
    }

    [Theory]
    [InlineData(60, 1, 4)]
    [InlineData(30, 1, 8)]
    [InlineData(120, 1, 2)]
    [InlineData(60, 2, 4)]
    [InlineData(60, 16, 16)]
    [InlineData(30, 5, 10)]
    public void Replays_step_at_least_240_times_a_second(int rate, int subframes, int steps)
    {
        StepPlan plan = new StepPlan(rate, subframes);

        Assert.Equal(steps, plan.StepsPerFrame);
        Assert.True(Math.Round(1000 / plan.StepMs) >= StepPlan.LowestStepRate);
        Assert.Equal(1000.0 / rate, plan.StepMs * plan.StepsPerFrame, 6);
    }

    [Fact]
    public void Ffmpeg_next_to_the_game_comes_before_the_path()
    {
        string inGame = Path.Combine("game", "ffmpeg.exe");
        string inPath = Path.Combine("tools", "ffmpeg.exe");
        string searched = "\"tools\"" + Path.PathSeparator + " ";

        Assert.Equal(inGame, FfmpegFinder.Find("game", searched, _ => true));
        Assert.Equal(inPath, FfmpegFinder.Find("game", searched, path => path == inPath));
        Assert.Null(FfmpegFinder.Find("game", searched, _ => false));
    }

    [Theory]
    [InlineData(500L * 1024 * 1024, "500 MB")]
    [InlineData(1536L * 1024 * 1024, "1.5 GB")]
    [InlineData(250L * 1024 * 1024 * 1024, "250 GB")]
    public void Sizes_read_well(long bytes, string text)
    {
        Assert.Equal(text, SizeText.Of(bytes));
    }

    [Fact]
    public void Times_read_well()
    {
        Assert.Equal("1:05", TimeText.Clock(65_400));
        Assert.Equal("61:00", TimeText.Clock(3_660_000));
        Assert.Equal("1:05.400", TimeText.ExactClock(65_400));
        Assert.Equal("0:00", TimeText.Clock(-5));
        Assert.Equal("≈ 47 sec", TimeText.About(46.2));
        Assert.Equal("≈ 2 min", TimeText.About(125));
    }

    [Fact]
    public void Sound_dim_hud_and_file_settings_keep_the_preview_running()
    {
        RenderChoices changed = new RenderChoices
        {
            Width = 1280,
            Height = 720,
            FramesPerSecond = 120,
            MusicPercent = 5,
            HitsoundPercent = 6,
            EffectsPercent = 8,
            MasterPercent = 9,
            Look = new Look { DimPercent = 7, ShowHud = false },
        };

        Assert.Empty(new RenderChoices().SlowChanges(changed));
        Assert.Equal(new Dictionary<string, int>
        {
            ["VolumeMusic"] = 5, ["VolumeHitSound"] = 6, ["VolumeEffect"] = 8,
            ["DimLevel"] = 7, ["ShowInterface"] = 0,
        }, WorkerSettings.Live(changed));
    }

    [Fact]
    public void Parts_read_at_the_map_start_are_slow_to_change()
    {
        RenderChoices usual = new RenderChoices();
        RenderChoices changed = usual.Copy();
        changed.Width = 1440;
        changed.UsesMapSounds = !usual.UsesMapSounds;
        changed.Look = new Look
        {
            Skin = "another",
            UsesMapSkin = !usual.Look.UsesMapSkin,
            CursorPercent = 50,
            Switches = { "HitLighting", "SnakingOutSliders" },
            HudParts = { "pp" },
            ShowKeys = !usual.Look.ShowKeys,
            ShowScoreboard = !usual.Look.ShowScoreboard,
            ShowStoryboard = !usual.Look.ShowStoryboard,
            ShowVideo = !usual.Look.ShowVideo,
            ShowMods = !usual.Look.ShowMods,
            IgnoresGamma = !usual.Look.IgnoresGamma,
        };

        Assert.Equal(Enum.GetValues<SlowPart>().OrderBy(part => part),
            usual.SlowChanges(changed).OrderBy(part => part));
    }

    [Fact]
    public void A_preset_is_recognised_until_one_of_its_values_changes()
    {
        Assert.All(VideoPreset.All, preset =>
        {
            RenderChoices choices = new RenderChoices { Quality = VideoQuality.Fast };
            preset.ApplyTo(choices);
            Assert.Same(preset, VideoPreset.Of(choices));

            choices.FramesPerSecond = 30;
            Assert.Null(VideoPreset.Of(choices));
        });
    }

    [Fact]
    public void A_preset_leaves_sound_and_what_is_shown_alone()
    {
        RenderChoices choices = new RenderChoices
        {
            MusicPercent = 12, Look = new Look { DimPercent = 34, ShowMods = false },
        };

        VideoPreset.All[^1].ApplyTo(choices);

        Assert.Equal((12, 34, true, false), (choices.MusicPercent,
            choices.Look.DimPercent, choices.Look.ShowKeys, choices.Look.ShowMods));
    }
}
