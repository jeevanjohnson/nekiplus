using System.Net;
using NekiPlus.Runtime;
using NekiPlus.Runtime.Ranks;
using Xunit;

namespace NekiPlus.Tests.Ranks;

public sealed class BackupRankTests : IDisposable
{
    private const string Osu = "osu";
    private const long Collected = 1_000;

    private readonly string folder = Directory.CreateTempSubdirectory("nekiplus-ranks").FullName;
    private DateTime clock = new(2026, 12, 23, 12, 0, 0, DateTimeKind.Utc);
    private int asked;

    private string SavedPath => Path.Combine(folder, RankBook.FileName);

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }

    private static RankPoint Point(double pp, int rank, long seen = 0)
    {
        return new RankPoint { Mode = Osu, Pp = pp, Rank = rank, Seen = seen };
    }

    private RankBook Book(long collected = Collected)
    {
        RankPoint[] shipped = { Point(10_000, 100), Point(5_000, 10_000), Point(100, 1_000_000) };
        return new RankBook(new RankFile { Collected = collected, Points = shipped.ToList() }, SavedPath);
    }

    private BackupRank Backup()
    {
        return new BackupRank(Book(), () => clock);
    }

    private Func<double, string, string> Says(string answer)
    {
        return (_, _) =>
        {
            asked++;
            return answer;
        };
    }

    private Func<double, string, string> Fails(Exception problem)
    {
        return (_, _) =>
        {
            asked++;
            throw problem;
        };
    }

    private static WebException NoAnswer(WebExceptionStatus status = WebExceptionStatus.Timeout)
    {
        return new WebException("no answer", status);
    }

    [Fact]
    public void A_good_answer_is_passed_on_untouched()
    {
        const string answer = "{\"pp\":5000,\"rank\":42,\"exact\":true}";

        Assert.Equal(answer, Backup().Answer(5_000, Osu, Says(answer)));
    }

    [Fact]
    public void The_server_is_asked_first_and_the_points_answer_when_it_fails()
    {
        string answer = Backup().Answer(5_000, Osu, Fails(NoAnswer()));

        Assert.Equal(1, asked);
        Assert.Equal("{\"rank\":10000}", answer);
    }

    [Theory]
    [InlineData("")]
    [InlineData("<html>busy</html>")]
    [InlineData("{\"rank\":0}")]
    public void An_answer_without_a_rank_counts_as_a_failure(string answer)
    {
        Assert.Equal("{\"rank\":10000}", Backup().Answer(5_000, Osu, Says(answer)));
    }

    [Fact]
    public void A_broken_connection_counts_as_a_failure()
    {
        Assert.Equal("{\"rank\":10000}", Backup().Answer(5_000, Osu, Fails(new IOException())));
    }

    [Fact]
    public void After_a_failure_the_server_rests_for_a_minute()
    {
        BackupRank backup = Backup();
        backup.Answer(5_000, Osu, Fails(NoAnswer()));

        clock = clock.AddSeconds(59);
        backup.Answer(6_000, Osu, Says("{\"rank\":7}"));
        int askedWhileResting = asked;
        clock = clock.AddSeconds(1);
        string later = backup.Answer(6_000, Osu, Says("{\"rank\":7}"));

        Assert.Equal(1, askedWhileResting);
        Assert.Equal("{\"rank\":7}", later);
    }

    [Fact]
    public void Below_the_lowest_point_nekis_own_failure_stays()
    {
        Assert.Throws<WebException>(() => Backup().Answer(99, Osu, Fails(NoAnswer())));
        Assert.Throws<WebException>(() => Backup().Answer(5_000, "taiko", Fails(NoAnswer())));
    }

    [Fact]
    public void Fully_offline_shows_no_rank()
    {
        WebException offline = NoAnswer(WebExceptionStatus.RequestCanceled);

        Assert.Throws<WebException>(() => Backup().Answer(5_000, Osu, Fails(offline)));
    }

    [Fact]
    public void Other_problems_are_not_hidden()
    {
        Assert.Throws<ArgumentException>(() => Backup().Answer(5_000, Osu, Fails(new ArgumentException())));
    }

    [Fact]
    public void Only_a_rank_that_was_estimated_for_that_pp_counts_as_an_estimate()
    {
        BackupRank backup = Backup();
        backup.Answer(5_000, Osu, Fails(NoAnswer()));

        Assert.True(backup.IsEstimate(10_000, 5_000.001));
        Assert.False(backup.IsEstimate(10_001, 5_000));
        Assert.False(backup.IsEstimate(10_000, 5_001));
    }

    [Fact]
    public void After_a_good_answer_the_rank_is_no_estimate_anymore()
    {
        BackupRank backup = Backup();
        backup.Answer(5_000, Osu, Fails(NoAnswer()));
        clock = clock.AddMinutes(2);

        backup.Answer(5_000, Osu, Says("{\"rank\":10000}"));

        Assert.False(backup.IsEstimate(10_000, 5_000));
    }

    [Fact]
    public void Points_in_a_good_answer_are_learned_and_survive_a_restart()
    {
        const string answer = "{\"pp\":5000,\"rank\":9001,\"between\":"
            + "[{\"pp\":5001,\"rank\":9000},{\"pp\":4999,\"rank\":9002}]}";
        Backup().Answer(5_000, Osu, Says(answer));

        string afterRestart = Backup().Answer(5_001, Osu, Fails(NoAnswer()));

        Assert.Equal("{\"rank\":9000}", afterRestart);
    }

    [Fact]
    public void Newer_shipped_points_win_over_learned_ones()
    {
        Book().Learn(new[] { Point(5_000, 9_000, seen: Collected + 1) });

        Assert.Equal(9_000, Book().RankAt(Osu, 5_000));
        Assert.Equal(10_000, Book(collected: Collected + 2).RankAt(Osu, 5_000));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{\"points\":null}")]
    [InlineData("{\"points\":[null,{\"mode\":\"osu\",\"pp\":-5,\"rank\":0,\"seen\":9999}]}")]
    [InlineData("{\"points\":[{\"mode\":\"osu\",\"pp\":\"many\",\"rank\":3}]}")]
    [InlineData("[]")]
    public void A_damaged_file_is_ignored(string text)
    {
        File.WriteAllText(SavedPath, text);

        Assert.Equal(10_000, Book().RankAt(Osu, 5_000));
    }

    [Fact]
    public void A_locked_file_never_stops_an_answer()
    {
        File.WriteAllText(SavedPath, "{}");
        using FileStream locked = new(SavedPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        RankBook book = Book();

        book.Learn(new[] { Point(5_000, 9_000, seen: Collected + 1) });

        Assert.Equal(9_000, book.RankAt(Osu, 5_000));
    }

    [Fact]
    public void Only_the_newest_learned_points_are_saved()
    {
        RankBook book = Book();
        for (int step = 1; step <= RankBook.LearnedLimit + 5; step++)
        {
            book.Learn(new[] { Point(5_000 + step, 10_000 - step, seen: Collected + step) });
        }

        List<RankPoint> kept = new JsonFile<RankFile>(SavedPath).Read().Points!;

        Assert.Equal(RankBook.LearnedLimit, kept.Count);
        Assert.Equal(Collected + 6, kept.Min(point => point.Seen));
    }
}
