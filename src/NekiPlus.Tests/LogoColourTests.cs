using System.Drawing;
using NekiPlus.Runtime.Logo;
using Xunit;

namespace NekiPlus.Tests;

public sealed class LogoColourTests
{
    private static readonly LogoColours BlueAndGold = LogoColours.Read("#1B2A6B", "#FFD166");

    private readonly List<LogoColours> shown = new();
    private readonly List<LogoColours> saved = new();
    private readonly LogoColourEditor editor;
    private readonly ColourTyping typing;

    public LogoColourTests()
    {
        editor = new LogoColourEditor(BlueAndGold, shown.Add, saved.Add);
        typing = new ColourTyping(editor);
    }

    [Theory]
    [InlineData("#1B2A6B", "#1B2A6B")]
    [InlineData("1b2a6b", "#1B2A6B")]
    [InlineData("#3a9", "#33AA99")]
    [InlineData(" fff ", "#FFFFFF")]
    public void A_colour_is_read_with_or_without_the_sign_and_in_short(string text, string colour)
    {
        Assert.Equal(colour, ColourText.Of(ColourText.Read(text)!.Value));
    }

    [Theory]
    [InlineData("")]
    [InlineData("#")]
    [InlineData("#12")]
    [InlineData("#12345")]
    [InlineData("#1234567")]
    [InlineData("##123")]
    [InlineData("red")]
    [InlineData("#GGGGGG")]
    public void Other_text_is_no_colour(string text)
    {
        Assert.Null(ColourText.Read(text));
        Assert.Equal(LogoColours.Usual, LogoColours.Read(text, text));
    }

    [Fact]
    public void Every_colour_comes_back_from_its_place_in_the_picker()
    {
        const int step = 15;
        for (int red = 0; red <= 255; red += step)
        {
            for (int green = 0; green <= 255; green += step)
            {
                for (int blue = 0; blue <= 255; blue += step)
                {
                    Color colour = Color.FromArgb(red, green, blue);
                    PickedColour picked = new(colour);
                    picked.Move(picked.Strength, picked.Brightness);
                    Assert.Equal(colour, picked.Colour);
                }
            }
        }
    }

    [Theory]
    [InlineData("#808080")]
    [InlineData("#000000")]
    [InlineData("#FFFFFF")]
    public void The_hue_is_kept_through_grey_and_black(string grey)
    {
        PickedColour picked = new(ColourText.Read("#0000FF")!.Value);

        picked.Take(ColourText.Read(grey)!.Value);
        picked.Move(1, 1);

        Assert.Equal("#0000FF", ColourText.Of(picked.Colour));
    }

    [Fact]
    public void Places_outside_the_picker_count_as_its_edge()
    {
        PickedColour picked = new(ColourText.Read("#00FF00")!.Value);

        picked.Move(7, -3);
        Assert.Equal((1, 0), (picked.Strength, picked.Brightness));
        picked.Move(1, 1);
        picked.Turn(9999);

        Assert.Equal(PickedColour.FullTurn, picked.Hue);
        Assert.Equal("#FF0000", ColourText.Of(picked.Colour));
    }

    [Fact]
    public void Both_parts_are_shown_while_picking_and_saved_together()
    {
        editor.Take(Color.FromArgb(255, 0, 0));
        editor.Part = LogoPart.Letters;
        editor.Take(Color.FromArgb(0, 0, 255));

        Assert.Equal(LogoColours.Read("#F00", "#00F"), shown[^1]);
        Assert.Empty(saved);
        editor.Save();
        editor.Cancel();

        Assert.Equal(new[] { LogoColours.Read("#F00", "#00F") }, saved);
        Assert.Equal(saved[0], shown[^1]);
    }

    [Fact]
    public void Cancel_brings_the_saved_colours_back()
    {
        editor.Reset();
        Assert.Equal(LogoColours.Usual, shown[^1]);

        editor.Cancel();

        Assert.Equal(BlueAndGold, shown[^1]);
        Assert.Empty(saved);
    }

    [Fact]
    public void The_first_letter_replaces_the_box_and_the_logo_follows()
    {
        typing.OpenBox(ColourBox.Red);
        typing.Type("2");
        typing.Type("0");

        Assert.Equal("20", typing.TextOf(ColourBox.Red));
        Assert.Equal("#142A6B", typing.TextOf(ColourBox.Hex));
        Assert.Equal("#142A6B", ColourText.Of(shown[^1].Inside));
    }

    [Fact]
    public void Erasing_keeps_the_rest_of_the_box()
    {
        typing.OpenBox(ColourBox.Hex);
        typing.Type("\b");

        Assert.Equal("#1B2A6", typing.TextOf(ColourBox.Hex));
        Assert.False(typing.IsGood);
    }

    [Theory]
    [InlineData(ColourBox.Green, "256")]
    [InlineData(ColourBox.Hex, "#12")]
    public void A_wrong_value_keeps_the_last_good_colour(ColourBox box, string text)
    {
        typing.OpenBox(box);
        typing.Type(text);

        Assert.False(typing.IsGood);
        Assert.Equal(BlueAndGold, editor.Colours);
        typing.Close();
        Assert.Equal("#1B2A6B", typing.TextOf(ColourBox.Hex));
    }

    [Fact]
    public void Pasting_replaces_what_was_typed()
    {
        typing.OpenBox(ColourBox.Hex);
        typing.Type("#");
        typing.Type("1");
        typing.Type(" #33aa99\r\n");

        Assert.True(typing.IsGood);
        Assert.Equal("#33AA99", ColourText.Of(editor.Colours.Inside));
    }

    [Theory]
    [InlineData(540)]
    [InlineData(1080)]
    public void Only_the_inside_and_the_letters_change_colour(int size)
    {
        LogoColours colours = LogoColours.Read("#F00", "#00F");
        int middle = size / 2;

        Assert.Equal((255, 0, 0), Painted(size, middle, light: 0, colours));
        Assert.Equal((0, 0, 255), Painted(size, middle, light: 250, colours));
        Assert.Equal((128, 0, 128), Painted(size, middle, light: 125, colours));
        Assert.Equal((255, 0, 0), Painted(size, size / 7, light: 0, colours));
        Assert.Equal((255, 255, 255), Painted(size, size / 10, light: 255, colours));
    }

    [Fact]
    public void The_usual_colours_change_no_pixel_and_no_edge_loses_its_alpha()
    {
        const int size = 540;
        byte[] stored = new byte[size * size * LogoPainter.PixelBytes];
        for (int at = 0; at < stored.Length; at += LogoPainter.PixelBytes)
        {
            int most = IsAmongLetters(at / LogoPainter.PixelBytes, size) ? 251 : 256;
            byte light = (byte)(at / LogoPainter.PixelBytes % most);
            stored[at] = stored[at + 1] = stored[at + 2] = light;
            stored[at + 3] = (byte)(at / size);
        }
        byte[] painted = new byte[stored.Length];

        LogoPainter.Paint(stored, painted, size, LogoColours.Usual);

        Assert.Equal(stored, painted);
    }

    private static bool IsAmongLetters(int pixel, int size)
    {
        int row = pixel / size;
        int column = pixel % size;
        return row >= 100 && row < 440 && column >= 100 && column < 440;
    }

    private static (int Red, int Green, int Blue) Painted(
        int size, int place, byte light, LogoColours colours)
    {
        byte[] stored = new byte[size * size * LogoPainter.PixelBytes];
        Array.Fill(stored, light);
        byte[] painted = new byte[stored.Length];
        LogoPainter.Paint(stored, painted, size, colours);
        int at = ((place * size) + place) * LogoPainter.PixelBytes;
        return (painted[at + 2], painted[at + 1], painted[at]);
    }
}
