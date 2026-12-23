using System.Text;
using NekiPlus.Runtime.Rendering.Client;
using Xunit;

namespace NekiPlus.Tests.Rendering;

public sealed class MapAndReplayTests
{
    [Fact]
    public void A_map_file_gives_names_picture_breaks_and_the_last_object()
    {
        OsuMapFile map = OsuMapFile.Parse(new[]
        {
            "[General]", "AudioFilename: song.mp3",
            "[Metadata]", "Title:FREEDOM DiVE", "Artist:xi", "Version:FOUR: DIMENSIONS",
            "[Events]", "0,0,\"back, ground.jpg\",0,0", "2,1000,5000", "Break,8000,9000.5",
            "[HitObjects]", "256,192,500,1,0", "256,192,12000,2,0", "256,192,11000,1,0",
        });

        Assert.Equal("xi", map.Artist);
        Assert.Equal("FREEDOM DiVE", map.Title);
        Assert.Equal("FOUR: DIMENSIONS", map.Difficulty);
        Assert.Equal("song.mp3", map.SongPath);
        Assert.Equal("back, ground.jpg", map.PicturePath);
        Assert.Equal(12000, map.LastObjectMs);
        Assert.Equal(new[] { 1000, 8000 }, map.Breaks.Select(span => span.StartMs));
        Assert.Equal(new[] { 5000, 9000 }, map.Breaks.Select(span => span.EndMs));
    }

    [Theory]
    [InlineData(0, 91.67)]
    [InlineData(1, 93.75)]
    [InlineData(2, 88.89)]
    [InlineData(3, 88.89)]
    public void Accuracy_follows_the_rules_of_the_mode(byte mode, double percent)
    {
        ReplayFile replay = Replay(mode, mods: 72, 7, 1, 0, 0, 1, 0);

        Assert.Equal("cookiezi", replay.Player);
        Assert.Equal(72, replay.Mods);
        Assert.Equal(percent, replay.Accuracy * 100, 2);
    }

    [Fact]
    public void An_empty_play_has_no_accuracy()
    {
        Assert.Equal(0, Replay(0, 0, 0, 0, 0, 0, 0, 0).Accuracy);
    }

    [Theory]
    [InlineData(0, "", 1.0)]
    [InlineData(8 | 16, "HDHR", 1.0)]
    [InlineData(512 | 64, "NC", 1.5)]
    [InlineData(64 | 8, "HDDT", 1.5)]
    [InlineData(256, "HT", 0.75)]
    [InlineData(16384 | 32, "PF", 1.0)]
    public void Mods_have_a_short_name_and_a_speed(int mods, string name, double speed)
    {
        Assert.Equal(name, ModNames.Short(mods));
        Assert.Equal(speed, ModNames.Speed(mods));
    }

    private static ReplayFile Replay(byte mode, int mods, params ushort[] hits)
    {
        MemoryStream stream = new MemoryStream();
        using (BinaryWriter writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(mode);
            writer.Write(20260101);
            WriteText(writer, "map");
            WriteText(writer, "cookiezi");
            writer.Write((byte)0);
            foreach (ushort count in hits)
            {
                writer.Write(count);
            }
            writer.Write(1000);
            writer.Write((ushort)8);
            writer.Write(true);
            writer.Write(mods);
        }
        stream.Position = 0;
        return ReplayFile.Read("play.osr", stream);
    }

    private static void WriteText(BinaryWriter writer, string text)
    {
        writer.Write((byte)0x0B);
        writer.Write(text);
    }
}
