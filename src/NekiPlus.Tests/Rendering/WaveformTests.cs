using NekiPlus.Runtime.Rendering;
using NekiPlus.Runtime.Rendering.Client;
using Xunit;

namespace NekiPlus.Tests.Rendering;

public sealed class WaveformTests
{
    [Fact]
    public void A_clip_stays_inside_the_song_and_at_least_a_second_long()
    {
        ClipRange clip = new ClipRange(60_000);
        Assert.Equal("0:00 to 1:00", clip.Text);

        clip.SetStart(10_000);
        clip.SetEnd(10_200);
        Assert.Equal((10_000, 11_000), (clip.StartMs, clip.EndMs));
        clip.SetEnd(90_000);
        clip.SetStart(-4);
        Assert.True(clip.IsWhole);
        clip.SetStart(59_900);
        Assert.Equal(59_000, clip.StartMs);
        Assert.Equal("0:59 to 1:00", clip.Text);
        clip.Reset();
        Assert.True(clip.IsWhole);
    }

    [Fact]
    public void Learning_the_real_length_keeps_a_chosen_clip()
    {
        ClipRange whole = new ClipRange(60_000);
        whole.SetLength(65_000);
        Assert.Equal(65_000, whole.EndMs);

        ClipRange part = new ClipRange(60_000);
        part.SetEnd(30_000);
        part.SetLength(65_000);
        Assert.Equal(30_000, part.EndMs);
    }

    [Fact]
    public void Zooming_keeps_the_spot_under_the_mouse()
    {
        WaveZoom zoom = new WaveZoom(100_000);
        zoom.Zoom(0.2, 0.5);
        double spot = zoom.MsAt(0.25);

        zoom.Zoom(0.5, 0.25);

        Assert.Equal(spot, zoom.MsAt(0.25), 6);
        Assert.Equal(10_000, zoom.LengthMs, 6);
    }

    [Fact]
    public void The_strip_never_leaves_the_song()
    {
        WaveZoom zoom = new WaveZoom(100_000);
        Assert.True(zoom.IsWhole);
        zoom.Zoom(0.1, 0);
        zoom.Scroll(-3);
        Assert.Equal(0, zoom.StartMs);
        zoom.Scroll(1000);
        Assert.Equal(100_000, zoom.EndMs, 6);
        zoom.Zoom(1000, 0.5);
        Assert.Equal((0.0, 100_000.0), (zoom.StartMs, zoom.EndMs));
        zoom.Zoom(0, 0.5);
        Assert.Equal(1_000, zoom.LengthMs);
    }

    [Fact]
    public void The_strip_follows_the_song_once_it_runs_out()
    {
        WaveZoom zoom = new WaveZoom(100_000);
        zoom.Zoom(0.1, 0);
        zoom.Follow(5_000);
        Assert.Equal(0, zoom.StartMs);
        zoom.Follow(50_000);
        Assert.Equal(49_000, zoom.StartMs, 6);
    }

    [Fact]
    public void A_zoomed_out_wave_keeps_the_loudest_moments()
    {
        WaveLevels levels = new WaveLevels(new[] { 0.2f, 0.8f, 0.4f, 0.6f, 1f }, 4);

        Assert.Equal(20, levels.LengthMs);
        Assert.Equal(new[] { 51, 204, 102, 153, 255 }, Loudness(levels, 0, 5));
        Assert.Equal(new[] { 204, 153, 255 }, Loudness(levels, 1, 3));
        Assert.Equal(new[] { 204, 255 }, Loudness(levels, 2, 2));
        Assert.Equal(new[] { 255 }, Loudness(levels, 3, 1));
    }

    [Theory]
    [InlineData(8_000, 4_000, 1000, 0, 2_000, 1_000)]
    [InlineData(8_000, 16_000, 1000, 2, 500, 1_000)]
    [InlineData(0, 40_000, 1000, 3, 0, 1_250)]
    public void The_wave_is_read_from_the_level_that_fits_the_zoom(
        double startMs, double lengthMs, float pixels, int level, float first, float moments)
    {
        WaveLevels levels = new WaveLevels(new float[10_000], 4);

        WaveSlice slice = levels.Slice(startMs, lengthMs, pixels);

        Assert.Equal(10_000 / (1 << level), slice.Level.Moments);
        Assert.Equal((first, moments), (slice.First, slice.Moments));
    }

    [Fact]
    public void A_song_without_sound_still_has_a_picture()
    {
        WaveLevels levels = new WaveLevels(Array.Empty<float>(), 4);

        Assert.Equal(WaveLevels.Columns * WaveLevels.ColourBytes, levels.Pixels.Length);
        Assert.Equal(0, levels.LengthMs);
    }

    [Theory]
    [InlineData(100, true, WaveHandle.Start)]
    [InlineData(130, true, WaveHandle.Start)]
    [InlineData(130, false, WaveHandle.None)]
    [InlineData(370, true, WaveHandle.End)]
    [InlineData(370, false, WaveHandle.None)]
    [InlineData(404, false, WaveHandle.End)]
    [InlineData(250, true, WaveHandle.None)]
    public void Handles_are_grabbed_by_their_line_or_their_label(
        float mouse, bool isOnLabels, WaveHandle handle)
    {
        Assert.Equal(handle, new WaveGrip(40, 5).At(mouse, 100, 400, isOnLabels));
    }

    [Theory]
    [InlineData(98, WaveHandle.Start)]
    [InlineData(112, WaveHandle.End)]
    public void Handles_close_together_can_both_be_grabbed(float mouse, WaveHandle handle)
    {
        Assert.Equal(handle, new WaveGrip(40, 5).At(mouse, 100, 110, true));
    }

    [Fact]
    public void A_jump_shows_the_wanted_time_until_its_picture_is_there()
    {
        SeekWait wait = new SeekWait();
        Assert.Equal(700, wait.Shown(700, 0));

        wait.Start(40_000, 100);
        Assert.Equal(40_000, wait.Shown(700, 200));
        Assert.Equal(40_010, wait.Shown(40_010, 300));
        Assert.Equal(41_000, wait.Shown(41_000, 400));

        wait.Start(5_000, 1_000);
        Assert.Equal(41_000, wait.Shown(41_000, 9_000));
    }

    [Fact]
    public void The_loading_bar_learns_from_the_last_load_and_never_looks_full()
    {
        LoadPace pace = new LoadPace();
        pace.Took(2_000);

        Assert.Equal(0.5, pace.Share(1_000));
        Assert.True(pace.Share(60_000) < 1);
    }

    [Fact]
    public void Misses_and_slider_breaks_are_told_apart()
    {
        ReplayMistakes mistakes = MistakeFinder.Of(new[]
        {
            new[] { 100, 0, 300 }, new[] { 200, 0, -131072 },
            new[] { 300, 0, -262144 }, new[] { 400, 0, -131072 },
        });

        Assert.Equal(new[] { 200, 400 }, mistakes.Misses);
        Assert.Equal(new[] { 300 }, mistakes.SliderBreaks);
    }

    private static int[] Loudness(WaveLevels levels, int level, int count)
    {
        return Enumerable.Range(0, count).Select(moment => (int)levels.Pixels[
            ((level * WaveLevels.Columns) + moment) * WaveLevels.ColourBytes]).ToArray();
    }
}
