using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NekiPlus.Runtime.Rendering.Audio;
using NekiPlus.Runtime.Rendering.Video;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class RenderTask : IDisposable
    {
        private const long LeastFreeBytes = 200L * 1024 * 1024;
        private const double SecondsPerDiskCheck = 2.0;
        private const double LeastShareToGuess = 0.01;

        private readonly WorkerFolder folder;
        private readonly Stopwatch renderClock = new Stopwatch();
        private readonly Stopwatch diskClock = Stopwatch.StartNew();
        private Task<string>? preparing;
        private WorkerProcess? worker;

        public RenderTask(RenderTicket ticket, WorkerFolder folder)
        {
            Ticket = ticket;
            this.folder = folder;
            Pictures = new PictureShare(ticket.Job.PictureShare);
        }

        public RenderTicket Ticket { get; }

        public string OutputPath => Ticket.Job.OutputPath;

        public PictureShare Pictures { get; }

        public JobState State { get; private set; } = JobState.Waiting;

        public string Problem { get; private set; } = string.Empty;

        public double Share => worker?.Share ?? 0;

        public double FramesPerSecond => worker?.FramesPerSecond ?? 0;

        // Known once the video is done.
        public SoundReading? Sound => worker?.Sound;

        public long Bytes { get; private set; }

        public bool IsPaused { get; private set; }

        public bool IsLeft => State == JobState.Waiting
            || State == JobState.Rendering;

        public double SecondsLeft
        {
            get
            {
                double share = Share;
                return share < LeastShareToGuess
                    ? Ticket.GuessedSeconds
                    : renderClock.Elapsed.TotalSeconds
                        * (1 - share) / share;
            }
        }

        public void Start()
        {
            State = JobState.Rendering;
            preparing = Task.Run(() =>
            {
                Directory.CreateDirectory(
                    Path.GetDirectoryName(OutputPath)!);
                return folder.Prepare(Ticket.Job, Ticket.Choices,
                    Ticket.Settings, Ticket.ReplayCopy);
            });
        }

        public void Update(bool isBackground, bool pauses)
        {
            if (State != JobState.Rendering)
            {
                return;
            }
            if (worker == null)
            {
                Launch(isBackground);
                return;
            }
            IsPaused = pauses;
            worker.Suspend(pauses);
            TimeRender();
            if (worker.IsDone)
            {
                Bytes = new FileInfo(OutputPath).Length;
                End(JobState.Done, string.Empty);
            }
            else if (worker.Problem != null)
            {
                End(JobState.Failed, worker.Problem);
            }
            else if (IsDriveFull())
            {
                End(JobState.Failed, "the drive ran out of space.");
            }
        }

        public void Refuse(string problem)
        {
            End(JobState.Failed, problem);
        }

        // Goes back to waiting, so the next neki starts it over.
        public void PutBack()
        {
            StopWorker();
            State = JobState.Waiting;
        }

        public void SetBackground(bool isBackground)
        {
            worker?.SetBackground(isBackground);
        }

        public void Dispose()
        {
            if (State == JobState.Rendering)
            {
                End(JobState.Failed, "cancelled.");
            }
            if (State == JobState.Waiting)
            {
                DeleteIfThere(Ticket.ReplayCopy);
            }
            Pictures.Dispose();
        }

        private void Launch(bool isBackground)
        {
            if (preparing == null || !preparing.IsCompleted)
            {
                return;
            }
            try
            {
                worker = new WorkerProcess(
                    folder, preparing.GetAwaiter().GetResult(),
                    isBackground);
            }
            catch (Exception problem)
            {
                End(JobState.Failed, problem.Message);
            }
        }

        private void TimeRender()
        {
            if (IsPaused)
            {
                renderClock.Stop();
            }
            else if (worker!.Share > 0)
            {
                renderClock.Start();
            }
        }

        private bool IsDriveFull()
        {
            if (diskClock.Elapsed.TotalSeconds < SecondsPerDiskCheck)
            {
                return false;
            }
            diskClock.Restart();
            DiskCheck? disk = DiskCheck.Of(OutputPath, 0);
            return disk != null && disk.FreeBytes < LeastFreeBytes;
        }

        private void End(JobState state, string problem)
        {
            bool wasRendering = State == JobState.Rendering;
            State = state;
            Problem = problem;
            if (wasRendering)
            {
                StopWorker();
            }
            DeleteIfThere(Ticket.ReplayCopy);
        }

        private void StopWorker()
        {
            renderClock.Stop();
            worker?.Dispose();
            if (worker != null && State != JobState.Done)
            {
                DeleteIfThere(OutputPath);
            }
            folder.ForgetJob();
        }

        public static void DeleteIfThere(string path)
        {
            const int tries = 20;
            const int waitMs = 100;
            for (int attempt = 1; File.Exists(path); attempt++)
            {
                try
                {
                    File.Delete(path);
                }
                catch (IOException) when (attempt < tries)
                {
                    Thread.Sleep(waitMs);
                }
            }
        }
    }
}
