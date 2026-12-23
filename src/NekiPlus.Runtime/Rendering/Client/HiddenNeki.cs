using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using NekiPlus.Runtime.Rendering.Jobs;
using NekiPlus.Runtime.Rendering.Messages;

namespace NekiPlus.Runtime.Rendering.Client
{
    // One run of a hidden neki, from preparing its folder to cleaning it.
    // Whoever starts a run has to end it: the next run in the same folder
    // waits for that. Slow work happens in the background, so no call here
    // makes the game wait.
    public sealed class HiddenNeki
    {
        private const string NoReason = "The hidden neki closed too early.";

        private readonly object gate = new object();
        private readonly WorkerFolder folder;
        private readonly RunRequest request;
        private readonly ProcessStarter start;
        private readonly List<string> unsent = new List<string>();
        private readonly TaskCompletionSource<bool> cleaned =
            new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly Task begun;
        private volatile RunState state = RunState.Preparing;
        private IHiddenProcess? process;
        private bool isBackground;
        private bool isPaused;
        private bool isReleased;

        public HiddenNeki(WorkerFolder folder, RunRequest request,
            bool isBackground, ProcessStarter start)
        {
            this.folder = folder;
            this.request = request;
            this.isBackground = isBackground;
            this.start = start;
            begun = FolderTurns.Take(folder.Root, cleaned.Task)
                .ContinueWith(_ => Begin(), TaskScheduler.Default);
        }

        public RunState State => state;

        // Why the run failed.
        public string Problem { get; private set; } = string.Empty;

        public RunNews News { get; } = new RunNews();

        private bool HasEnded => state > RunState.Running;

        // Also works before the hidden neki runs: it hears everything, in
        // the same order, as soon as it does.
        public void Tell(string line)
        {
            lock (gate)
            {
                if (state == RunState.Preparing)
                {
                    unsent.Add(line);
                }
                else if (state == RunState.Running)
                {
                    process!.Send(line);
                }
            }
        }

        public void SetBackground(bool wanted)
        {
            lock (gate)
            {
                isBackground = wanted;
                if (state == RunState.Running)
                {
                    process!.SetBackground(wanted);
                }
            }
        }

        public void Pause(bool wanted)
        {
            lock (gate)
            {
                isPaused = wanted;
                if (state == RunState.Running)
                {
                    process!.Suspend(wanted);
                }
            }
        }

        // Cancels the run if it still goes on. Leftovers are files to
        // delete once nothing uses them any more.
        public void End(params string[] leftovers)
        {
            lock (gate)
            {
                if (isReleased)
                {
                    return;
                }
                isReleased = true;
                Stop(RunState.Cancelled);
            }
            begun.ContinueWith(
                _ => CleanUp(leftovers), TaskScheduler.Default);
        }

        private void Begin()
        {
            try
            {
                string replay = Prepare();
                if (!HasEnded)
                {
                    Adopt(start(folder, replay, isBackground, Hear));
                }
            }
            catch (Exception problem)
            {
                Fail(problem.Message);
            }
        }

        private string Prepare()
        {
            if (HasEnded)
            {
                return string.Empty;
            }
            string video = request.Job.OutputPath;
            if (video.Length > 0)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(video)!);
            }
            return folder.Prepare(request.Job, request.Choices,
                request.Settings, request.Replay);
        }

        // The run may have ended while the process was starting. Keeping
        // the process here lets the clean-up end it.
        private void Adopt(IHiddenProcess started)
        {
            lock (gate)
            {
                process = started;
                if (HasEnded)
                {
                    return;
                }
                state = RunState.Running;
                started.SetBackground(isBackground);
                started.Suspend(isPaused);
                foreach (string line in unsent)
                {
                    started.Send(line);
                }
            }
        }

        private void Hear(string? line)
        {
            lock (gate)
            {
                if (HasEnded)
                {
                    return;
                }
                if (line == null)
                {
                    Fail(NoReason);
                    return;
                }
                ReportLines.Read(line, News);
                if (News.IsDone)
                {
                    Stop(RunState.Done);
                }
                else if (News.Problem != null)
                {
                    Fail(News.Problem);
                }
            }
        }

        private void Fail(string problem)
        {
            lock (gate)
            {
                if (!HasEnded)
                {
                    Problem = problem.Length > 0 ? problem : NoReason;
                    Stop(RunState.Failed);
                }
            }
        }

        // The first end counts.
        private void Stop(RunState end)
        {
            if (!HasEnded)
            {
                state = end;
            }
        }

        private void CleanUp(IEnumerable<string> leftovers)
        {
            try
            {
                process?.Dispose();
                bool mayHaveHalfAVideo =
                    process != null && state != RunState.Done;
                folder.CleanUp(mayHaveHalfAVideo);
                foreach (string leftover in leftovers)
                {
                    PatientDelete.Try(leftover);
                }
            }
            finally
            {
                cleaned.SetResult(true);
            }
        }
    }
}
