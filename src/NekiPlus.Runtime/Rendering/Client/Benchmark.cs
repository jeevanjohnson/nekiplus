using System;
using System.Diagnostics;
using System.IO;
using NekiPlus.Runtime.Rendering.Jobs;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class Benchmark : IDisposable
    {
        private const string FolderName = "benchmark";
        private const int LengthMs = 2000;
        private const double MsPerSecond = 1000.0;

        private readonly RenderOrder order;
        private readonly string output;
        private readonly Stopwatch clock = new Stopwatch();
        private readonly HiddenNeki run;
        private double startSeconds;
        private double lastSpeed;

        public Benchmark(GameFiles files, RenderOrder wanted,
            string ffmpeg, Encoder encoder, ProcessStarter start)
        {
            order = Middle(wanted);
            output = Path.Combine(files.WorkFolder, FolderName + ".mp4");
            WorkerJob job =
                order.ToJob(ffmpeg, encoder, output, string.Empty);
            run = new HiddenNeki(new WorkerFolder(files, FolderName),
                new RunRequest(job, order.Choices, order.Settings,
                    order.Score.Replay.Path),
                isBackground: true, start);
        }

        public Estimate? Result { get; private set; }

        public bool HasEnded { get; private set; }

        public void Update()
        {
            RunState state = run.State;
            if (HasEnded || state == RunState.Preparing)
            {
                return;
            }
            clock.Start();
            double speed = run.News.FramesPerSecond;
            if (speed > 0)
            {
                startSeconds = startSeconds > 0
                    ? startSeconds : clock.Elapsed.TotalSeconds;
                lastSpeed = Math.Max(lastSpeed, speed);
            }
            if (state == RunState.Done)
            {
                Measure();
            }
            if (state != RunState.Running)
            {
                Dispose();
            }
        }

        public void Dispose()
        {
            HasEnded = true;
            run.End(output);
        }

        private static RenderOrder Middle(RenderOrder wanted)
        {
            int middle = (wanted.StartMs + wanted.EndMs) / 2;
            int start = AfterBreak(wanted, Math.Max(
                wanted.StartMs, middle - (LengthMs / 2)));
            int end = Math.Min(wanted.EndMs, start + LengthMs);
            RenderChoices choices = wanted.Choices.Copy();
            choices.ShowResults = false;
            return new RenderOrder(wanted.Score, choices,
                wanted.Settings, start, end, false);
        }

        // A break has almost nothing to draw, so it says too little.
        private static int AfterBreak(RenderOrder wanted, int startMs)
        {
            foreach (SongSpan rest in wanted.Score.Map.Breaks)
            {
                bool isInside = startMs + LengthMs > rest.StartMs
                    && startMs < rest.EndMs;
                if (isInside && rest.EndMs + LengthMs <= wanted.EndMs)
                {
                    return rest.EndMs;
                }
            }
            return startMs;
        }

        private void Measure()
        {
            double total = clock.Elapsed.TotalSeconds;
            FileInfo video = new FileInfo(output);
            if (video.Exists)
            {
                double frames =
                    order.Seconds * order.Choices.FramesPerSecond;
                double speed = lastSpeed > 0
                    ? lastSpeed : frames / total;
                Result = Estimate.Measured(
                    startSeconds > 0 ? startSeconds : total,
                    speed, video.Length, order.Seconds);
            }
        }
    }
}
