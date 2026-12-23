using NekiPlus.Runtime.Rendering.Audio;
using NekiPlus.Runtime.Rendering.Client;
using Xunit;

namespace NekiPlus.Tests.Rendering;

public sealed class SoundTests
{
    // EBU Tech 3341, test 1: both sides at -23 dB read -23 LUFS.
    [Theory]
    [InlineData(48_000, -23)]
    [InlineData(44_100, -23)]
    [InlineData(48_000, -33)]
    public void A_known_tone_has_its_known_loudness(int rate, double decibels)
    {
        LoudnessMeter meter = new LoudnessMeter(rate);

        meter.Add(Tone(rate, 20, decibels));

        Assert.Equal(decibels, meter.Reading.Lufs, 1);
        Assert.Equal(decibels, meter.Reading.Peak, 1);
        Assert.Equal(Math.Pow(10, decibels / 20), meter.Reading.Left, 3);
    }

    // EBU Tech 3341, test 3: the quiet start and end do not count.
    [Fact]
    public void Quiet_parts_do_not_lower_the_loudness()
    {
        LoudnessMeter meter = new LoudnessMeter(48_000);

        meter.Add(Tone(48_000, 10, -36));
        meter.Add(Tone(48_000, 60, -23));
        meter.Add(Tone(48_000, 10, -36));

        Assert.Equal(-23, meter.Reading.Lufs, 1);
    }

    [Fact]
    public void Nothing_heard_is_silent()
    {
        LoudnessMeter meter = new LoudnessMeter(48_000);
        Assert.True(meter.Reading.IsSilent);

        meter.Add(Tone(48_000, 2, -20));
        Assert.False(meter.Reading.IsSilent);

        meter.Reset();
        Assert.True(meter.Reading.IsSilent);
        Assert.Equal("–", SoundAdvice.Lufs(meter.Reading));
    }

    [Fact]
    public void Half_the_master_volume_is_six_decibels_less()
    {
        SoundReading half = new SoundReading(-8, -0.2, 1, 0.5).At(50);

        Assert.Equal(-14.02, half.Lufs, 2);
        Assert.Equal(-6.22, half.Peak, 2);
        Assert.Equal((0.5, 0.25), (half.Left, half.Right));
        Assert.True(new SoundReading(-8, 0, 1, 1).At(0).IsSilent);
    }

    [Theory]
    [InlineData(-8.0)]
    [InlineData(-13.9)]
    [InlineData(-20.0)]
    public void The_offered_master_volume_is_never_too_loud(double lufs)
    {
        SoundReading full = new SoundReading(lufs, -1, 0, 0);
        double after = full.At(full.MasterFor(SoundReading.UsualLufs)).Lufs;

        Assert.True(after <= SoundReading.UsualLufs || lufs < SoundReading.UsualLufs);
        Assert.True(after > Math.Min(lufs, SoundReading.UsualLufs) - 0.3);
    }

    [Theory]
    [InlineData(-9.0, 0.4, AdviceKind.Crackles)]
    [InlineData(-9.0, -0.4, AdviceKind.TurnedDown)]
    [InlineData(-14.0, -1.0, AdviceKind.Good)]
    [InlineData(-24.0, -9.0, AdviceKind.Quiet)]
    [InlineData(-120.0, -120.0, AdviceKind.Unknown)]
    public void The_advice_fits_the_numbers(double lufs, double peak, AdviceKind kind)
    {
        Assert.Equal(kind, SoundAdvice.Judge(new SoundReading(lufs, peak, 0, 0)));
    }

    [Fact]
    public void Loudness_reads_well()
    {
        SoundReading sound = new SoundReading(-13.84, 0.25, 0, 0);

        Assert.Equal("−13.8 LUFS", SoundAdvice.Lufs(sound));
        Assert.StartsWith("+0.", SoundAdvice.Peak(sound));
        Assert.Equal("–", SoundAdvice.Peak(null));
    }

    private static float[] Tone(int rate, int seconds, double decibels)
    {
        const double frequency = 1000;
        double height = Math.Pow(10, decibels / 20);
        float[] mix = new float[rate * seconds * 2];
        for (int index = 0; index < mix.Length; index++)
        {
            mix[index] = (float)(height * Math.Sin(
                2 * Math.PI * frequency * (index / 2) / rate));
        }
        return mix;
    }
}
