namespace NekiPlus.Tests;

public sealed class FakeProfileScreen
{
    public static readonly string[] Names =
    {
        typeof(FakeText).FullName!, typeof(FakeVector).FullName!, typeof(FakeColor).FullName!,
        nameof(AddRow), nameof(Redraw), nameof(Input), nameof(Header),
        "NoBinLink", "NoMostPlayedLink", "NoSortLink", "NoPlaysLink", "NoImportLink",
        "NoList", "NoMostPlayed", "NoBin", nameof(AddSprite),
        nameof(FakeText.OnClick), nameof(FakeText.Clickable), "NoOrigin", "0",
        nameof(FakeText.Position), "NoResize", nameof(Closed),
        "NoUser", "NoDrawAvatar", "NoSprite",
    };

    public FakeText NekiPlusTitleText = FakeText.Holding("title");
    public FakeText Header = FakeText.Holding("header");
    public FakeText Input = FakeText.Holding("");
    public bool Closed;

    public int Redraws { get; private set; }

    public void Redraw()
    {
        Redraws++;
    }

    public void AddRow(FakeText row)
    {
    }

    public void AddSprite(FakeText sprite)
    {
    }
}

public sealed class FakeText
{
    public FakeVector Position;
    public bool Clickable;
    private string text;

    public FakeText(string text, float size, FakeVector position, float depth, bool alwaysDraw, FakeColor color)
    {
        this.text = text;
        Position = position;
    }

    public static FakeText Holding(string text)
    {
        return new FakeText(text, 16f, new FakeVector(0f, 0f), 0f, true, new FakeColor(0, 0, 0));
    }

    public void SetText(string newText)
    {
        text = newText;
    }

    public string GetText()
    {
        return text;
    }

    public void OnClick(EventHandler clicked)
    {
    }
}

public struct FakeVector
{
    public float X;
    public float Y;

    public FakeVector(float x, float y)
    {
        X = x;
        Y = y;
    }
}

public readonly record struct FakeColor(byte Red, byte Green, byte Blue);
