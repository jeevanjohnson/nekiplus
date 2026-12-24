using System.Drawing;
using NekiPlus.Runtime.Notices;
using Xunit;

namespace NekiPlus.Tests;

public sealed class NoticeListTests
{
    private readonly NoticeList list = new NoticeList(() => new DateTime(2026, 12, 24));

    [Fact]
    public void ANoticeWaitsUntilThereIsRoom()
    {
        list.Add(Words("a"));
        Assert.Equal(0, list.Unread);
        Assert.False(list.TakeArrival());

        list.LetIn(raises: true);

        Assert.Equal(1, list.Unread);
        Assert.True(list.HasRaised);
    }

    [Fact]
    public void SeveralAtOnceMakeOneSound()
    {
        AddShown("a", "b", "c");
        Assert.True(list.TakeArrival());
        Assert.False(list.TakeArrival());
    }

    [Fact]
    public void TheNewestIsFirstAndThreeAreInView()
    {
        AddShown("a", "b", "c", "d");
        Assert.Equal(["d", "c", "b"], InView(isHeld: false));
    }

    [Fact]
    public void ItSinksAfterAWhileAndStaysUnread()
    {
        AddShown("a");
        list.Pass(NoticeList.RaisedMs - 1);
        Assert.True(list.HasRaised);
        list.Pass(1);
        Assert.False(list.HasRaised);
        Assert.Equal(1, list.Unread);
    }

    [Fact]
    public void ANewOneKeepsTheRaisedOnesUp()
    {
        AddShown("a");
        list.Pass(NoticeList.RaisedMs - 1);
        AddShown("b");
        list.Pass(NoticeList.RaisedMs - 1);
        Assert.Equal(["b", "a"], InView(isHeld: false));
    }

    [Fact]
    public void ANewOneDoesNotRaiseSunkenOnesUnlessTheMouseIsThere()
    {
        AddShown("a");
        list.Pass(NoticeList.RaisedMs);
        AddShown("b");
        Assert.Equal(["b"], InView(isHeld: false));
        Assert.Equal(["b", "a"], InView(isHeld: true));
    }

    [Fact]
    public void WithoutPreviewsOnlyTheNumberGoesUp()
    {
        list.HasPreviews = false;
        list.Add(new NoticeWords("a", NoticeTone.Good) { Stays = true });
        list.LetIn(raises: true);
        Assert.False(list.HasRaised);
        Assert.Equal(1, list.Unread);
        Assert.True(list.TakeArrival());
    }

    [Fact]
    public void TheBellRaisesNothingButWhatStaysIsRaisedAfterwards()
    {
        list.Add(Words("a"));
        list.Add(new NoticeWords("link", NoticeTone.Bad) { Stays = true });
        list.LetIn(raises: false);
        Assert.Equal(["link"], InView(isHeld: false));
        list.Pass(NoticeList.RaisedMs * 10);
        Assert.True(list.HasRaised);
    }

    [Fact]
    public void ClosingOneLeavesTheOthersAndTheNextMovesUp()
    {
        AddShown("a", "b", "c", "d");
        list.Read(list.InView(isHeld: true)[0]);
        Assert.Equal(["c", "b", "a"], InView(isHeld: true));
        Assert.Equal(4, list.Of(NoticeGroup.None).Count);
    }

    [Fact]
    public void AClickDoesWhatItIsForAndReadsIt()
    {
        int presses = 0;
        list.Add(new NoticeWords("a", NoticeTone.Good) { Press = () => presses++ });
        list.LetIn(raises: true);
        list.Press(list.InView(isHeld: true)[0]);
        Assert.Equal(1, presses);
        Assert.Equal(0, list.Unread);
        Assert.False(list.HasRaised);
    }

    [Fact]
    public void AClickOnWorkThatGoesOnDoesNotReadIt()
    {
        list.Add(new NoticeWords("a", NoticeTone.News) { GoesOn = true });
        list.LetIn(raises: true);
        list.Press(list.InView(isHeld: true)[0]);
        Assert.Equal(1, list.Unread);
    }

    [Fact]
    public void TheNextStepOfAClosedNoticeIsNewsAgainAndNotTwice()
    {
        Notice notice = list.Add(Words("offer"));
        list.Add(Words("other"));
        list.LetIn(raises: true);
        list.Read(notice);
        list.AddAgain(notice, Words("ready"));
        list.LetIn(raises: true);
        Assert.Equal(["ready", "other"], Titles(list.Of(NoticeGroup.None)));
        Assert.Equal(2, list.Unread);
    }

    [Fact]
    public void OneThatWasJustSeenComesInRead()
    {
        list.AddRead(Words("a"));
        Assert.Equal(0, list.Unread);
        Assert.False(list.TakeArrival());
        Assert.Single(list.Of(NoticeGroup.None));
    }

    [Fact]
    public void ClearRemovesOnlyWhatTheFilterShows()
    {
        list.Add(new NoticeWords("a", NoticeTone.Bad)
        {
            Groups = NoticeGroup.Videos | NoticeGroup.Problems,
        });
        list.Add(new NoticeWords("b", NoticeTone.Good) { Groups = NoticeGroup.Videos });
        list.LetIn(raises: true);
        list.Clear(NoticeGroup.Problems);
        Assert.Equal(["b"], Titles(list.Of(NoticeGroup.Videos)));
        list.Clear(NoticeGroup.None);
        Assert.Empty(list.Of(NoticeGroup.None));
    }

    [Theory]
    [InlineData(0, "now")]
    [InlineData(59, "now")]
    [InlineData(60, "1 min")]
    [InlineData(3599, "59 min")]
    [InlineData(7300, "2 h")]
    public void AgesAreShort(int seconds, string text)
    {
        Assert.Equal(text, NoticeAge.Of(TimeSpan.FromSeconds(seconds)));
    }

    [Fact]
    public void TheStacksPlaceIsHeldUntilTheMouseLeavesIt()
    {
        HeldArea area = new HeldArea();
        PointF onTop = new PointF(50, 10);
        area.Follow(onTop, isOnStack: true);
        area.Cover(new RectangleF(0, 0, 100, 100));
        area.Cover(new RectangleF(0, 60, 100, 40));

        area.Follow(onTop, isOnStack: false);
        Assert.True(area.IsHeld);

        area.Follow(new PointF(50, -20), isOnStack: false);
        Assert.False(area.IsHeld);
    }

    [Fact]
    public void TheBubbleIsAShortWaveThatStartsAndEndsQuiet()
    {
        short[] samples = BubbleSound.Samples();
        int loudest = samples.Max(sample => Math.Abs((int)sample));
        Assert.Equal(BubbleSound.Rate / 5, samples.Length);
        Assert.InRange(loudest, short.MaxValue / 5, short.MaxValue / 2);
        Assert.InRange(Math.Abs((int)samples[0]), 0, 30);
        Assert.InRange(Math.Abs((int)samples[^1]), 0, 30);
        byte[] wave = BubbleSound.Wave();
        Assert.Equal(44 + (samples.Length * 2), wave.Length);
        Assert.Equal("RIFF"u8.ToArray(), wave[..4]);
    }

    private void AddShown(params string[] titles)
    {
        titles.ToList().ForEach(title => list.Add(Words(title)));
        list.LetIn(raises: true);
    }

    private string[] InView(bool isHeld)
    {
        return Titles(list.InView(isHeld));
    }

    private static string[] Titles(IEnumerable<Notice> notices)
    {
        return notices.Select(notice => notice.Words.Title).ToArray();
    }

    private static NoticeWords Words(string title)
    {
        return new NoticeWords(title, NoticeTone.Good);
    }
}
