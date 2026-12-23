using System;
using System.Diagnostics;
using System.IO;
using NekiPlus.Runtime.Rendering.Audio;
using NekiPlus.Runtime.Rendering.Jobs;
using NekiPlus.Runtime.Rendering.Video;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class RenderTask : IDisposable
    {
        private const long LeastFreeBytes = 200L * 1024 * 1024;
        private const double SecondsPerDiskCheck = 2.0;
        private const double LeastShareToGuess = 0.01;

        private readonly WorkerFolder folder;
        private readonly ProcessStarter start;
        private readonly Stopwatch renderClock = new Stopwatch();
        private readonly Stopwatch diskClock = Stopwatch.StartNew();
        private HiddenNeki? run;

        public RenderTask(RenderTicket ticket, WorkerFolder folder,
            ProcessStarter start)
        {
            Ticket = ticket;
            this.folder = folder;
            this.start = start;
            Pictures = new PictureShare(ticket.Job.PictureShare);
        }

        public RenderTicket Ticket { get; }

        public string OutputPath => Ticket.Job.OutputPath;

        public PictureShare Pictures { get; }

        public JobState State { get; private set; } = JobState.Waiting;

        public string Problem { get; private set; } = string.Empty;

        public double Share => run?.News.Share ?? 0;

        public double FramesPerSecond => run?.News.FramesPerSecond ?? 0;

        // Known once the video is done.
        public SoundReading? Sound => run?.News.Sound;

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

        public void Start(bool isBackground)
        {
            State = JobState.Rendering;
            run = new HiddenNeki(folder, new RunRequest(Ticket.Job,
                Ticket.Choices, Ticket.Settings, Ticket.ReplayCopy),
                isBackground, start);
        }

        public void Update(bool pauses)
        {
            if (State != JobState.Rendering)
            {
                return;
            }
            run!.Pause(pauses);
            switch (run.State)
            {
                case RunState.Running:
                    IsPaused = pauses;
                    TimeRender();
                    if (IsDriveFull())
                    {
                        End(JobState.Failed,
                            "the drive ran out of space.");
                    }
                    break;
                case RunState.Done:
                    Finish();
                    break;
                case RunState.Failed:
                    End(JobState.Failed, run.Problem);
                    break;
            }
        }

        public void Refuse(string problem)
        {
            End(JobState.Failed, problem);
        }

        // Goes back to waiting, so the next neki starts it over.
        public void PutBack()
        {
            renderClock.Stop();
            run!.End();
            run = null;
            State = JobState.Waiting;
        }

        public void SetBackground(bool isBackground)
        {
            run?.SetBackground(isBackground);
        }

        public void Dispose()
        {
            if (IsLeft)
            {
                End(JobState.Failed, "cancelled.");
            }
            Pictures.Dispose();
        }

        private void Finish()
        {
            FileInfo video = new FileInfo(OutputPath);
            Bytes = video.Exists ? video.Length : 0;
            End(JobState.Done, string.Empty);
        }

        private void TimeRender()
        {
            if (IsPaused)
            {
                renderClock.Stop();
            }
            else if (Share > 0)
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
            State = state;
            Problem = problem;
            renderClock.Stop();
            if (run != null)
            {
                run.End(Ticket.ReplayCopy);
                return;
            }
            PatientDelete.Try(Ticket.ReplayCopy);
        }
    }
}
