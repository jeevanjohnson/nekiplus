using System.Collections.Concurrent;
using NekiPlus.Runtime.Rendering.Client;
using NekiPlus.Runtime.Rendering.Jobs;
using Xunit;

namespace NekiPlus.Tests.Rendering;

/// <summary>A hidden neki that says and does only what a test tells it.</summary>
public sealed class FakeNeki : IHiddenProcess
{
    private readonly Action<string?> hear;
    private readonly ManualResetEventSlim isRunning = new ManualResetEventSlim();

    private FakeNeki(WorkerFolder folder, bool isBackground, Action<string?> hear)
    {
        this.hear = hear;
        Folder = folder;
        Job = WorkerJob.Read(folder.Job.Path);
        IsBackground = isBackground;
    }

    /// <summary>Every hidden neki started with this list as its starter.</summary>
    public sealed class Starts
    {
        private readonly BlockingCollection<FakeNeki> started = new BlockingCollection<FakeNeki>();

        public int Waiting => started.Count;

        public Action WhileStarting { get; set; } = () => { };

        public IHiddenProcess Start(
            WorkerFolder folder, string replay, bool isBackground, Action<string?> hear)
        {
            Assert.True(File.Exists(replay));
            FakeNeki neki = new FakeNeki(folder, isBackground, hear);
            started.Add(neki);
            WhileStarting();
            return neki;
        }

        public FakeNeki Next()
        {
            Assert.True(started.TryTake(out FakeNeki? neki, TimeSpan.FromSeconds(10)),
                "no hidden neki was started");
            return neki!;
        }
    }

    public WorkerFolder Folder { get; }

    public WorkerJob Job { get; }

    public ConcurrentQueue<string> Heard { get; } = new ConcurrentQueue<string>();

    public bool IsBackground { get; private set; }

    public bool IsSuspended { get; private set; }

    public bool IsClosed { get; private set; }

    public Action WhileClosing { get; set; } = () => { };

    public void Say(string line) => hear(line);

    public void Close() => hear(null);

    /// <summary>Does what a real one does once its video is whole.</summary>
    public void FinishVideo(string content = "a whole video")
    {
        File.WriteAllText(Job.OutputPath, content);
        Folder.Job.MarkFinished();
    }

    public void Send(string line) => Heard.Enqueue(line);

    public void SetBackground(bool isBackground) => IsBackground = isBackground;

    public void Suspend(bool suspended)
    {
        IsSuspended = suspended;
        isRunning.Set();
    }

    /// <summary>A run says whether to pause as soon as it goes on.</summary>
    public void WaitUntilRunning() => Assert.True(isRunning.Wait(TimeSpan.FromSeconds(10)));

    public void Dispose()
    {
        WhileClosing();
        IsClosed = true;
    }
}
