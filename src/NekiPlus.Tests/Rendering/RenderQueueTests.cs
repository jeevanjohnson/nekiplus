using System.Text;
using NekiPlus.Runtime.Rendering.Client;
using Xunit;
using Encoder = NekiPlus.Runtime.Rendering.Client.Encoder;

namespace NekiPlus.Tests.Rendering;

public sealed class RenderQueueTests : IDisposable
{
    private readonly string folder = Directory.CreateDirectory(Path.Combine(
        Path.GetTempPath(), "nekiplus-queue-" + Guid.NewGuid())).FullName;
    private readonly GameFiles files;
    private readonly FakeNeki.Starts starts = new FakeNeki.Starts();
    private bool pausesInPlay;

    public RenderQueueTests()
    {
        files = new GameFiles(Path.Combine(folder, "neki.exe"), folder, folder,
            name => Path.Combine(folder, name));
        File.WriteAllLines(MapPath, new[] { "osu file format v14", "[Metadata]", "Title:Song" });
        WriteReplay();
    }

    private string MapPath => Path.Combine(folder, "song.osu");

    private string ReplayPath => Path.Combine(folder, "play.osr");

    private string QueuePath => Path.Combine(files.WorkFolder, "queue.json");

    [Fact]
    public void A_reopened_queue_has_the_same_videos_in_the_same_order()
    {
        RenderQueue before = NewQueue();
        before.Add(Order(1280, music: 11), "ffmpeg", Encoder.X264, 60);
        before.Add(Order(1920, music: 22), "ffmpeg", Encoder.Qsv, 90);
        before.Add(Order(2560, music: 33), "ffmpeg", Encoder.X264, 120);

        RenderQueue after = NewQueue();

        Assert.Equal(Describe(before), Describe(after));
        Assert.Equal(3, after.Waiting);
        Assert.Equal(new[] { 11, 22, 33 },
            after.Tasks.Select(task => task.Ticket.Choices.MusicPercent));
        Assert.All(after.Tasks, task => Assert.Equal("95", task.Ticket.Settings["DimLevel"]));
    }

    [Fact]
    public void The_saved_queue_holds_no_secrets()
    {
        NewQueue().Add(Order(1280, music: 11), "ffmpeg", Encoder.X264, 60);

        string text = File.ReadAllText(QueuePath);

        Assert.Contains("DimLevel", text);
        Assert.DoesNotContain("account-name", text);
        Assert.DoesNotContain("hunter2", text);
        Assert.DoesNotContain("discord-token", text);
        Assert.DoesNotContain("api-secret", text);
    }

    [Fact]
    public void A_removed_video_stays_removed_and_its_replay_copy_is_deleted()
    {
        RenderQueue queue = NewQueue();
        RenderTask first = queue.Add(Order(1280, music: 11), "ffmpeg", Encoder.X264, 60);
        queue.Add(Order(1920, music: 22), "ffmpeg", Encoder.X264, 60);

        queue.Remove(first);

        Assert.False(File.Exists(first.Ticket.ReplayCopy));
        Assert.Equal(1920, Assert.Single(NewQueue().Tasks).Ticket.Job.Width);
    }

    [Fact]
    public void A_video_whose_map_is_gone_fails_with_a_reason_and_the_rest_wait()
    {
        RenderQueue queue = NewQueue();
        RenderTask lost = queue.Add(Order(1280, music: 11), "ffmpeg", Encoder.X264, 60);
        queue.Add(Order(1920, music: 22), "ffmpeg", Encoder.X264, 60);
        File.Delete(lost.Ticket.ReplayCopy);

        RenderQueue after = NewQueue();

        Assert.Equal(new[] { JobState.Failed, JobState.Waiting },
            after.Tasks.Select(task => task.State));
        Assert.NotEmpty(after.Tasks[0].Problem);
    }

    [Fact]
    public void A_dragged_video_keeps_its_new_place_after_a_restart()
    {
        RenderQueue queue = NewQueue();
        RenderTask first = queue.Add(Order(1280, music: 11), "ffmpeg", Encoder.X264, 60);
        queue.Add(Order(1920, music: 22), "ffmpeg", Encoder.X264, 60);
        queue.Add(Order(2560, music: 33), "ffmpeg", Encoder.X264, 60);

        queue.Move(first, 1);

        Assert.Equal(new[] { 22, 11, 33 }, NewQueue().Tasks
            .Select(task => task.Ticket.Choices.MusicPercent));

        queue.Move(first, 99);

        Assert.Equal(first, queue.Tasks[^1]);
    }

    [Fact]
    public void Clearing_the_list_keeps_the_videos_that_wait()
    {
        RenderQueue queue = NewQueue();
        RenderTask lost = queue.Add(Order(1280, music: 11), "ffmpeg", Encoder.X264, 60);
        queue.Add(Order(1920, music: 22), "ffmpeg", Encoder.X264, 60);
        File.Delete(lost.Ticket.ReplayCopy);
        RenderQueue after = NewQueue();

        after.ClearEnded();

        Assert.Equal(1920, Assert.Single(after.Tasks).Ticket.Job.Width);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ half")]
    [InlineData("null")]
    [InlineData("[{}]")]
    public void A_broken_saved_queue_opens_empty(string text)
    {
        Directory.CreateDirectory(files.WorkFolder);
        File.WriteAllText(QueuePath, text);

        Assert.Empty(NewQueue().Tasks);
    }

    [Fact]
    public void A_video_cut_off_by_a_crash_is_deleted_and_starts_over()
    {
        RenderQueue queue = NewQueue();
        RenderTask task = queue.Add(Order(1280, music: 11), "ffmpeg", Encoder.X264, 60);
        Directory.CreateDirectory(Path.GetDirectoryName(task.OutputPath)!);
        File.WriteAllText(task.OutputPath, "half a video");
        string export = Path.Combine(files.WorkFolder, "export");
        Directory.CreateDirectory(export);
        task.Ticket.Job.Write(Path.Combine(export, "job.json"));

        RenderTask again = Assert.Single(NewQueue().Tasks);

        Assert.False(File.Exists(task.OutputPath));
        Assert.Equal((JobState.Waiting, task.OutputPath), (again.State, again.OutputPath));
    }

    [Fact]
    public void A_file_that_took_the_name_meanwhile_is_kept()
    {
        RenderTask task = NewQueue().Add(
            Order(1280, music: 11), "ffmpeg", Encoder.X264, 60);
        Directory.CreateDirectory(Path.GetDirectoryName(task.OutputPath)!);
        File.WriteAllText(task.OutputPath, "someone else's");

        RenderTask again = Assert.Single(NewQueue().Tasks);

        Assert.NotEqual(task.OutputPath, again.OutputPath);
        Assert.Equal("someone else's", File.ReadAllText(task.OutputPath));
    }

    [Fact]
    public void A_whole_video_is_kept_when_neki_was_closed_right_after_it()
    {
        RenderQueue queue = NewQueue();
        RenderTask first = queue.Add(Order(1280, music: 11), "ffmpeg", Encoder.X264, 60);
        queue.Add(Order(1920, music: 22), "ffmpeg", Encoder.X264, 60);
        NextRunning(queue).FinishVideo();

        RenderTask left = Assert.Single(NewQueue().Tasks);

        Assert.Equal("a whole video", File.ReadAllText(first.OutputPath));
        Assert.Equal(1920, left.Ticket.Job.Width);
        Assert.Empty(Directory.GetFiles(ExportFolder, "*.json"));
    }

    [Fact]
    public void Videos_render_one_after_the_other_and_a_failed_one_does_not_stop_the_rest()
    {
        RenderQueue queue = NewQueue();
        RenderTask first = queue.Add(Order(1280, music: 11), "ffmpeg", Encoder.X264, 60);
        RenderTask second = queue.Add(Order(1920, music: 22), "ffmpeg", Encoder.X264, 60);
        FakeNeki neki = NextRunning(queue);
        neki.Say("progress 0.5000 60.0");
        Assert.Equal((0.5, first), (first.Share, queue.Current));
        neki.Say("failed no luck");
        queue.Update(isPlaying: false);

        Assert.Equal((JobState.Failed, "no luck"), (first.State, first.Problem));
        Assert.Same(first, queue.LastEnded);
        FakeNeki next = NextRunning(queue);
        Assert.Equal(1920, next.Job.Width);
        Assert.False(File.Exists(first.Ticket.ReplayCopy));
        next.FinishVideo("12345");
        next.Say("done");
        queue.Update(isPlaying: false);
        Assert.Equal((JobState.Done, 5L), (second.State, second.Bytes));
        queue.WaitForCleanUp();
        Assert.True(File.Exists(second.OutputPath));
        Assert.False(File.Exists(second.Ticket.ReplayCopy));
        Assert.Empty(NewQueue().Tasks);
    }

    [Fact]
    public void A_render_pauses_while_the_player_plays()
    {
        pausesInPlay = true;
        RenderQueue queue = NewQueue();
        RenderTask task = queue.Add(Order(1280, music: 11), "ffmpeg", Encoder.X264, 60);
        FakeNeki neki = NextRunning(queue);

        queue.Update(isPlaying: true);
        Assert.True(neki.IsSuspended && task.IsPaused);
        queue.Update(isPlaying: false);
        Assert.False(neki.IsSuspended || task.IsPaused);
        queue.CancelAll();
        queue.WaitForCleanUp();
    }

    [Fact]
    public void A_cancelled_render_leaves_nothing_and_the_next_one_starts()
    {
        RenderQueue queue = NewQueue();
        RenderTask first = queue.Add(Order(1280, music: 11), "ffmpeg", Encoder.X264, 60);
        queue.Add(Order(1920, music: 22), "ffmpeg", Encoder.X264, 60);
        FakeNeki neki = NextRunning(queue);
        File.WriteAllText(first.OutputPath, "half a video");

        queue.Remove(first);
        FakeNeki next = NextRunning(queue);

        Assert.True(neki.IsClosed);
        Assert.False(File.Exists(first.OutputPath));
        Assert.False(File.Exists(first.Ticket.ReplayCopy));
        Assert.Equal(1920, next.Job.Width);
        queue.CancelAll();
        queue.WaitForCleanUp();
        Assert.Empty(Directory.GetFiles(ExportFolder, "job.json"));
        Assert.Empty(NewQueue().Tasks);
    }

    [Fact]
    public void Finish_later_keeps_the_replay_and_drops_the_half_a_video()
    {
        RenderQueue queue = NewQueue();
        RenderTask task = queue.Add(Order(1280, music: 11), "ffmpeg", Encoder.X264, 60);
        FakeNeki neki = NextRunning(queue);
        File.WriteAllText(task.OutputPath, "half a video");

        queue.Stop();
        queue.WaitForCleanUp();

        Assert.True(neki.IsClosed);
        Assert.False(File.Exists(task.OutputPath));
        Assert.True(File.Exists(task.Ticket.ReplayCopy));
        queue.Update(isPlaying: false);
        Assert.Equal(JobState.Waiting, task.State);
        RenderTask again = Assert.Single(NewQueue().Tasks);
        Assert.Equal((JobState.Waiting, task.OutputPath), (again.State, again.OutputPath));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Finish_later_does_not_repeat_a_video_that_just_finished(bool saysDone)
    {
        RenderQueue queue = NewQueue();
        RenderTask task = queue.Add(Order(1280, music: 11), "ffmpeg", Encoder.X264, 60);
        FakeNeki neki = NextRunning(queue);
        neki.FinishVideo();
        if (saysDone)
        {
            neki.Say("done");
        }

        queue.Stop();
        queue.WaitForCleanUp();

        Assert.Equal("a whole video", File.ReadAllText(task.OutputPath));
        Assert.Empty(NewQueue().Tasks);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_speed_test_gives_an_estimate_only_when_its_video_is_done(bool isDone)
    {
        Benchmark benchmark = new Benchmark(
            files, Order(1280, music: 11), "ffmpeg", Encoder.X264, starts.Start);
        FakeNeki neki = starts.Next();
        neki.WaitUntilRunning();
        neki.Say("progress 0.5000 240.0");
        benchmark.Update();
        neki.FinishVideo();
        neki.Say(isDone ? "done" : "failed no luck");

        benchmark.Update();

        Assert.True(benchmark.HasEnded);
        Assert.Equal(isDone, benchmark.Result != null);
        Assert.True(neki.Folder.WaitUntilFree(TimeSpan.FromSeconds(10)));
        Assert.False(File.Exists(neki.Job.OutputPath));
    }

    public void Dispose()
    {
        Directory.Delete(folder, true);
    }

    private static IEnumerable<object> Describe(RenderQueue queue)
    {
        return queue.Tasks.Select(task => (object)(task.Ticket.Title, task.Ticket.Summary,
            task.OutputPath, task.Ticket.Job.Width, task.Ticket.Job.EncoderArguments,
            task.Ticket.ReplayCopy, task.Ticket.GuessedSeconds)).ToList();
    }

    private string ExportFolder => Path.Combine(files.WorkFolder, "export");

    private RenderQueue NewQueue()
    {
        return new RenderQueue(files, new LiveSettings(new Dictionary<string, object>
        {
            [LiveSettings.NameKey] = "{title}",
            [LiveSettings.PauseKey] = pausesInPlay ? "1" : "0",
        }), starts.Start);
    }

    private FakeNeki NextRunning(RenderQueue queue)
    {
        queue.Update(isPlaying: false);
        FakeNeki neki = starts.Next();
        neki.WaitUntilRunning();
        return neki;
    }

    private RenderOrder Order(int width, int music)
    {
        RenderChoices choices = new RenderChoices
        {
            Width = width,
            Height = width * 9 / 16,
            MusicPercent = music,
            Folder = Path.Combine(folder, "videos"),
        };
        Dictionary<string, string> settings = new Dictionary<string, string>
        {
            ["DimLevel"] = "95", ["Username"] = "account-name", ["Password"] = "hunter2",
            ["DiscordBotToken"] = "discord-token", ["OsuApiClientSecret"] = "api-secret",
        };
        return new RenderOrder(
            ScoreMap.Read(ReplayPath, MapPath), choices, settings, 0, 60_000, true);
    }

    private void WriteReplay()
    {
        using BinaryWriter writer = new BinaryWriter(File.Create(ReplayPath), Encoding.UTF8);
        writer.Write((byte)0);
        writer.Write(20260101);
        foreach (string text in new[] { "map", "player" })
        {
            writer.Write((byte)0x0B);
            writer.Write(text);
        }
        writer.Write((byte)0);
        writer.Write(new byte[(6 * sizeof(ushort)) + sizeof(int) + sizeof(ushort) + 1 + sizeof(int)]);
    }
}
