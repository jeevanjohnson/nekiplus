using NekiPlus.Runtime.Pictures;
using Xunit;

namespace NekiPlus.Tests;

public sealed class GifPictureTests : IDisposable
{
    private const string Gif = "GIF89a";

    private readonly string folder = Directory.CreateTempSubdirectory("nekiplus-gif-").FullName;

    [Fact]
    public void Frames_show_for_as_long_as_the_gif_says()
    {
        GifTimes times = new(new[] { 5, 20 });

        Assert.Equal((0, 0, 50), Read(times.At(0)));
        Assert.Equal((0, 0, 50), Read(times.At(49)));
        Assert.Equal((1, 50, 250), Read(times.At(50)));
        Assert.Equal((1, 50, 250), Read(times.At(249)));
    }

    [Fact]
    public void The_gif_starts_again_after_the_last_frame()
    {
        GifTimes times = new(new[] { 5, 20 });

        Assert.Equal((0, 250, 300), Read(times.At(250)));
        Assert.Equal((1, 2550, 2750), Read(times.At(2600)));
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(1, 100)]
    [InlineData(2, 20)]
    public void Frames_without_a_real_time_show_as_long_as_in_a_browser(int units, int milliseconds)
    {
        Assert.Equal(milliseconds, new GifTimes(new[] { units, 5 }).At(0).Ends);
    }

    [Fact]
    public void A_picked_gif_is_found_by_its_still_picture()
    {
        string still = Save("profile_a.jpg", "still");

        GifShelf.Put(Save("cat.gif", Gif + "cat"), still);

        Assert.Equal(Gif + "cat", Shelved(still));
    }

    [Fact]
    public void A_renamed_or_cloned_profile_keeps_the_gif()
    {
        string still = Save("profile_a.jpg", "still");
        GifShelf.Put(Save("cat.gif", Gif + "cat"), still);

        string clone = Path.Combine(folder, "profile_b.jpg");
        File.Copy(still, clone);
        File.Delete(still);

        Assert.Equal(Gif + "cat", Shelved(clone));
    }

    [Fact]
    public void Another_gif_with_the_same_first_frame_takes_the_old_ones_place()
    {
        string still = Save("profile_a.jpg", "still");

        GifShelf.Put(Save("cat.gif", Gif + "cat"), still);
        GifShelf.Put(Save("dog.gif", Gif + "dog"), still);

        Assert.Equal(Gif + "dog", Shelved(still));
    }

    [Fact]
    public void A_still_pick_ends_the_movement()
    {
        string still = Save("profile_a.jpg", "still");
        GifShelf.Put(Save("cat.gif", Gif + "cat"), still);

        GifShelf.Put(Save("same look.png", "png"), still);

        Assert.Null(GifShelf.Read(still));
    }

    [Fact]
    public void A_file_that_only_says_it_is_a_gif_is_not_saved()
    {
        string still = Save("profile_a.jpg", "still");

        GifShelf.Put(Save("fake.gif", "png"), still);
        GifShelf.Put(Save("empty.gif", ""), still);

        Assert.Null(GifShelf.Read(still));
    }

    [Fact]
    public void The_saved_gif_itself_can_be_picked()
    {
        string still = Save("profile_a.jpg", "still");
        GifShelf.Put(Save("cat.gif", Gif + "cat"), still);
        string saved = Directory.GetFiles(folder, "nekiplus_*.gif").Single();

        GifShelf.Put(saved, still);

        Assert.Equal(Gif + "cat", Shelved(still));
    }

    [Fact]
    public void Only_gifs_without_a_still_picture_are_dropped()
    {
        string still = Save("profile_a.jpg", "still");
        string removed = Save("profile_b.jpg", "other still");
        string cat = Save("cat.gif", Gif + "cat");
        GifShelf.Put(cat, still);
        GifShelf.Put(cat, removed);
        File.Delete(removed);

        GifShelf.DropUnused(folder);

        Assert.Single(Directory.GetFiles(folder, "nekiplus_*.gif"));
        Assert.Equal(Gif + "cat", Shelved(still));
        Assert.True(File.Exists(cat));
    }

    [Theory]
    [InlineData(@"c:\data\profiles\profile_4f94.jpg", true)]
    [InlineData(@"c:\data\profiles\nekiplus_4f94.gif", false)]
    [InlineData(@"c:\skins\profile\cursor.png", false)]
    public void Only_nekis_profile_pictures_are_followed(string path, bool isStill)
    {
        Assert.Equal(isStill, GifShelf.IsStill(path));
    }

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }

    private static (int, long, long) Read(GifMoment moment)
    {
        return (moment.Frame, moment.Starts, moment.Ends);
    }

    private static string Shelved(string still)
    {
        return System.Text.Encoding.ASCII.GetString(GifShelf.Read(still)!);
    }

    private string Save(string name, string content)
    {
        string path = Path.Combine(folder, name);
        File.WriteAllText(path, content);
        return path;
    }
}
