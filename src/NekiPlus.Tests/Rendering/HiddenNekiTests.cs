using NekiPlus.Runtime.Rendering.Client;
using NekiPlus.Runtime.Rendering.Jobs;
using Xunit;

namespace NekiPlus.Tests.Rendering;

public sealed class HiddenNekiTests : IDisposable
{
    private const string EarlyClose = "The hidden neki closed too early.";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly string home = Directory.CreateDirectory(Path.Combine(
        Path.GetTempPath(), "nekiplus-hidden-" + Guid.NewGuid())).FullName;
    private readonly FakeNeki.Starts starts = new FakeNeki.Starts();
    private readonly ManualResetEventSlim mayPrepare = new ManualResetEventSlim(true);
    private readonly ManualResetEventSlim isPreparing = new ManualResetEventSlim();
    private readonly GameFiles files;
    private readonly WorkerFolder folder;

    public HiddenNekiTests()
    {
        files = new GameFiles(Path.Combine(home, "neki.exe"), home, home, name =>
        {
            isPreparing.Set();
            Assert.True(mayPrepare.Wait(Patience));
            return Path.Combine(home, name);
        });
        folder = new WorkerFolder(files, "one");
        File.WriteAllText(Replay, "my own replay");
    }

    private string Replay => Path.Combine(home, "play.osr");

    private string Video => Path.Combine(home, "videos", "song.mp4");

    [Fact]
    public void A_run_that_says_done_is_done_and_keeps_its_video()
    {
        HiddenNeki run = NewRun();
        FakeNeki neki = Running(run);
        neki.Say("progress 0.5000 120.0");
        neki.FinishVideo();
        neki.Say("done");

        Assert.Equal((RunState.Done, 0.5, 120.0),
            (run.State, run.News.Share, run.News.FramesPerSecond));
        EndAndWait(run);
        Assert.True(neki.IsClosed);
        Assert.True(File.Exists(Video));
        AssertCleanFolder();
        Assert.True(File.Exists(Replay));
    }

    [Fact]
    public void A_done_video_stays_even_when_its_job_could_not_be_marked()
    {
        HiddenNeki run = NewRun();
        FakeNeki neki = Running(run);
        File.WriteAllText(Video, "a whole video");
        neki.Say("done");

        EndAndWait(run);

        Assert.True(File.Exists(Video));
        AssertCleanFolder();
    }

    [Theory]
    [InlineData("failed the disk broke", "the disk broke")]
    [InlineData("failed ", EarlyClose)]
    [InlineData(null, EarlyClose)]
    public void A_run_that_fails_says_why_and_loses_its_half_a_video(string? last, string reason)
    {
        HiddenNeki run = NewRun();
        FakeNeki neki = Running(run);
        File.WriteAllText(Video, "half a video");
        if (last == null)
        {
            neki.Close();
        }
        else
        {
            neki.Say(last);
        }

        Assert.Equal((RunState.Failed, reason), (run.State, run.Problem));
        EndAndWait(run);
        Assert.False(File.Exists(Video));
        AssertCleanFolder();
    }

    [Fact]
    public void Garbled_messages_are_ignored_and_the_run_goes_on()
    {
        HiddenNeki run = NewRun();
        FakeNeki neki = Running(run);

        foreach (string line in new[] { "", "progress x y", "speed", "?? \u0000", "sound 1" })
        {
            neki.Say(line);
        }
        Assert.Equal(RunState.Running, run.State);
        neki.Say("progress 0.7500 30.0");
        Assert.Equal(0.75, run.News.Share);
        neki.Say("done");
        Assert.Equal(RunState.Done, run.State);
        EndAndWait(run);
    }

    [Fact]
    public void Only_the_first_end_counts_and_nothing_is_reported_after_it()
    {
        HiddenNeki run = NewRun();
        FakeNeki neki = Running(run);
        neki.Say("done");
        neki.Say("failed too late");
        neki.Say("progress 0.1000 1.0");
        neki.Close();
        EndAndWait(run);

        Assert.Equal((RunState.Done, "", 0.0), (run.State, run.Problem, run.News.Share));

        HiddenNeki cancelled = NewRun();
        FakeNeki late = Running(cancelled);
        cancelled.End();
        late.Say("done");
        late.Close();

        Assert.Equal((RunState.Cancelled, false), (cancelled.State, cancelled.News.IsDone));
        EndAndWait(cancelled);
    }

    [Fact]
    public void It_hears_everything_in_order_also_what_was_said_while_it_was_prepared()
    {
        mayPrepare.Reset();
        HiddenNeki run = NewRun();
        run.Tell("pause");
        run.Tell("seek 5");
        run.SetBackground(true);
        run.Pause(true);
        mayPrepare.Set();
        FakeNeki neki = Running(run);
        run.Tell("play");

        Assert.Equal(new[] { "pause", "seek 5", "play" }, neki.Heard);
        Assert.True(neki.IsBackground);
        Assert.True(neki.IsSuspended);
        run.SetBackground(false);
        run.Pause(false);
        Assert.False(neki.IsBackground);
        Assert.False(neki.IsSuspended);
        run.End();
        run.Tell("too late");
        run.Pause(true);
        Assert.Equal(3, neki.Heard.Count);
        Assert.False(neki.IsSuspended);
    }

    [Fact]
    public void Cancelling_while_it_is_prepared_starts_nothing_and_leaves_nothing()
    {
        string leftover = Path.Combine(home, "copy.osr");
        File.WriteAllText(leftover, "a copy");
        Directory.CreateDirectory(Path.GetDirectoryName(Video)!);
        File.WriteAllText(Video, "someone else's");
        mayPrepare.Reset();
        HiddenNeki run = NewRun();
        Assert.True(isPreparing.Wait(Patience));

        run.End(leftover);

        Assert.Equal(RunState.Cancelled, run.State);
        Assert.False(folder.WaitUntilFree(TimeSpan.Zero));
        mayPrepare.Set();
        Assert.True(folder.WaitUntilFree(Patience));
        Assert.Equal(0, starts.Waiting);
        Assert.False(File.Exists(leftover));
        Assert.Equal("someone else's", File.ReadAllText(Video));
        AssertCleanFolder();
    }

    [Fact]
    public void Cancelling_while_the_process_starts_closes_that_process()
    {
        ManualResetEventSlim mayStart = new ManualResetEventSlim();
        starts.WhileStarting = () => mayStart.Wait(Patience);
        HiddenNeki run = NewRun();
        FakeNeki neki = starts.Next();
        File.WriteAllText(Video, "half a video");

        run.End();
        mayStart.Set();

        Assert.True(folder.WaitUntilFree(Patience));
        Assert.True(neki.IsClosed);
        Assert.Equal(RunState.Cancelled, run.State);
        Assert.False(File.Exists(Video));
        AssertCleanFolder();
    }

    [Fact]
    public void Cancelling_returns_at_once_and_deletes_only_after_the_process_closed()
    {
        ManualResetEventSlim mayClose = new ManualResetEventSlim();
        HiddenNeki run = NewRun();
        FakeNeki neki = Running(run);
        neki.WhileClosing = () => mayClose.Wait(Patience);
        File.WriteAllText(Video, "half a video");
        string leftover = Path.Combine(home, "copy.osr");
        File.WriteAllText(leftover, "a copy");

        run.End(leftover);

        Assert.False(neki.IsClosed);
        Assert.True(File.Exists(Video));
        Assert.True(File.Exists(leftover));
        mayClose.Set();
        Assert.True(folder.WaitUntilFree(Patience));
        Assert.False(File.Exists(Video));
        Assert.False(File.Exists(leftover));
        AssertCleanFolder();
    }

    [Fact]
    public void A_video_that_finished_just_before_the_cancel_stays()
    {
        HiddenNeki run = NewRun();
        FakeNeki neki = Running(run);
        neki.FinishVideo();

        EndAndWait(run);

        Assert.Equal(RunState.Cancelled, run.State);
        Assert.True(File.Exists(Video));
    }

    [Fact]
    public void The_next_run_waits_until_the_folder_is_clean()
    {
        ManualResetEventSlim mayClose = new ManualResetEventSlim();
        HiddenNeki first = NewRun();
        FakeNeki neki = Running(first);
        neki.WhileClosing = () => mayClose.Wait(Patience);
        first.End();
        isPreparing.Reset();

        HiddenNeki second = NewRun(new WorkerFolder(files, "one"));
        HiddenNeki elsewhere = NewRun(new WorkerFolder(files, "two"));

        FakeNeki other = Running(elsewhere);
        Assert.Equal("two", Path.GetFileName(other.Folder.Root));
        Assert.Equal(RunState.Preparing, second.State);
        Assert.False(neki.IsClosed);
        mayClose.Set();
        Running(second);
        Assert.True(neki.IsClosed);
        elsewhere.End();
        EndAndWait(second);
    }

    [Fact]
    public void A_run_that_can_not_be_prepared_or_started_fails_with_the_reason()
    {
        File.Delete(Replay);
        HiddenNeki unprepared = NewRun();
        WaitFor(unprepared, RunState.Failed);
        Assert.Contains("play.osr", unprepared.Problem);
        unprepared.End();

        File.WriteAllText(Replay, "back");
        starts.WhileStarting = () => throw new InvalidOperationException("no window");
        HiddenNeki unstarted = NewRun();
        WaitFor(unstarted, RunState.Failed);
        Assert.Equal("no window", unstarted.Problem);
        EndAndWait(unstarted);
        AssertCleanFolder();
    }

    [Fact]
    public void A_real_program_that_closes_early_is_a_failed_run()
    {
        string program = Path.Combine(Environment.SystemDirectory, "where.exe");
        GameFiles real = new GameFiles(program, home, home, name => Path.Combine(home, name));
        WorkerFolder place = new WorkerFolder(real, "real");

        HiddenNeki run = NewRun(place, WorkerProcess.Start);

        WaitFor(run, RunState.Failed);
        Assert.Equal(EarlyClose, run.Problem);
        run.End();
        Assert.True(place.WaitUntilFree(Patience));
        Assert.False(File.Exists(place.Job.Path));
    }

    [Fact]
    public void A_half_a_video_that_was_held_too_long_goes_before_the_next_run()
    {
        string old = Path.Combine(home, "old.mp4");
        File.WriteAllText(old, "half a video");
        Directory.CreateDirectory(folder.Root);
        folder.Job.Write(new WorkerJob { OutputPath = old });

        HiddenNeki run = NewRun();
        Running(run);

        Assert.False(File.Exists(old));
        EndAndWait(run);
    }

    [Fact]
    public void A_real_program_that_never_listens_does_not_hold_up_the_game()
    {
        string program = Path.Combine(Environment.SystemDirectory, "ping.exe");
        WorkerFolder place = new WorkerFolder(new GameFiles(
            program, home, home, name => Path.Combine(home, name)), "real");
        HiddenNeki run = NewRun(place, (_, _, isBackground, hear) => WorkerProcess.Start(
            place, "127.0.0.1\" \"-n\" \"60", isBackground, hear));
        WaitFor(run, RunState.Running);
        System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();

        for (int time = 0; time < 5000; time++)
        {
            run.Tell("seek 100000");
        }
        run.End();

        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(2), clock.Elapsed.ToString());
        Assert.True(place.WaitUntilFree(Patience));
        Assert.Equal(RunState.Cancelled, run.State);
    }

    public void Dispose()
    {
        mayPrepare.Set();
        folder.WaitUntilFree(TimeSpan.FromSeconds(1));
        Directory.Delete(home, true);
    }

    private HiddenNeki NewRun(WorkerFolder? place = null, ProcessStarter? starter = null)
    {
        WorkerJob job = new WorkerJob { Kind = JobKind.Export, OutputPath = Video };
        return new HiddenNeki(place ?? folder, new RunRequest(job, new RenderChoices(),
            new Dictionary<string, string>(), Replay), false, starter ?? starts.Start);
    }

    private FakeNeki Running(HiddenNeki run)
    {
        FakeNeki neki = starts.Next();
        WaitFor(run, RunState.Running);
        return neki;
    }

    private void EndAndWait(HiddenNeki run)
    {
        run.End();
        Assert.True(folder.WaitUntilFree(Patience));
    }

    private void AssertCleanFolder()
    {
        Assert.False(File.Exists(folder.Job.Path));
        Assert.False(File.Exists(Path.Combine(folder.Root, "replay.osr")));
    }

    private static void WaitFor(HiddenNeki run, RunState state)
    {
        Assert.True(SpinWait.SpinUntil(() => run.State == state, Patience),
            $"{run.State} instead of {state}: {run.Problem}");
    }
}
