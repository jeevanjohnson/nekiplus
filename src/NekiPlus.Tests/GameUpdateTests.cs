using NekiPlus.Runtime.Notices;
using NekiPlus.Runtime.Updates;
using Xunit;

namespace NekiPlus.Tests;

public sealed class GameUpdateTests
{
    private readonly NoticeList list = new NoticeList();
    private readonly List<(string Order, UpdateRun Run)> sent = new();
    private readonly GameUpdate update;
    private DateTime now = new DateTime(2026, 12, 24);
    private int restarts;

    public GameUpdateTests()
    {
        update = new GameUpdate(list, Send, () => now, () => restarts++);
    }

    [Fact]
    public void ItChecksAtTheStartAndThenEveryHalfHour()
    {
        update.Update(mayCheck: false);
        Assert.Empty(sent);
        Frame();
        Assert.Equal(LauncherLink.FindUpdate, sent.Single().Order);
        sent[0].Run.End(isGood: false);
        Frame();
        now += GameUpdate.CheckEvery - TimeSpan.FromSeconds(1);
        Frame();
        Assert.Single(sent);
        now += TimeSpan.FromSeconds(1);
        Frame();
        Assert.Equal(2, sent.Count);
        Assert.Empty(All());
    }

    [Fact]
    public void OneVersionIsOfferedOnce()
    {
        Offer("v2.2");
        Offer("v2.2");
        Assert.Equal("nekiplus v2.2 is out", All().Single().Words.Title);
        list.Read(All()[0]);
        Offer("v2.3");
        Assert.Equal("nekiplus v2.3 is out", All().Single().Words.Title);
        Assert.Equal(1, list.Unread);
    }

    [Fact]
    public void ClicksTakeTheOneNoticeFromTheOfferToTheRestart()
    {
        Offer("v2.2");
        Notice notice = All().Single();

        list.Press(notice);
        Assert.Equal(LauncherLink.GetUpdate, sent[^1].Order);
        sent[^1].Run.Read("share 0.44");
        Frame();
        Assert.Equal("updating nekiplus", notice.Words.Title);
        Assert.Equal(0.44, notice.Words.Share!.Value, 3);
        Assert.Equal(0.44, update.Share!.Value, 3);
        list.Press(notice);
        Assert.Equal(1, list.Unread);

        list.Read(notice);
        sent[^1].Run.End(isGood: true);
        Frame();
        Assert.Equal("update downloaded", All().Single().Words.Title);
        Assert.True(list.HasRaised);
        Assert.Null(update.Share);
        list.Press(notice);
        Assert.Equal(1, restarts);

        int orders = sent.Count;
        now += GameUpdate.CheckEvery;
        Frame();
        Assert.Equal(orders, sent.Count);
    }

    [Fact]
    public void AFailedDownloadCanBeTriedAgain()
    {
        Offer("v2.2");
        list.Press(All().Single());
        sent[^1].Run.End(isGood: false);
        Frame();
        Assert.Equal("the update failed to download", All().Single().Words.Title);
        int orders = sent.Count;
        list.Press(All().Single());
        Assert.Equal(orders + 1, sent.Count);
        Assert.Equal("updating nekiplus", All().Single().Words.Title);
    }

    private void Offer(string version)
    {
        now += GameUpdate.CheckEvery;
        Frame();
        sent[^1].Run.Read("version " + version);
        sent[^1].Run.End(isGood: true);
        Frame();
    }

    private void Frame()
    {
        update.Update(mayCheck: true);
        list.LetIn(raises: true);
    }

    private IReadOnlyList<Notice> All()
    {
        return list.Of(NoticeGroup.None);
    }

    private UpdateRun Send(string order)
    {
        UpdateRun run = new UpdateRun();
        sent.Add((order, run));
        return run;
    }
}
