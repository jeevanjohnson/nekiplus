using System;
using System.Diagnostics;
using System.Threading;
using NekiPlus.Runtime.Rendering.Jobs;

namespace NekiPlus.Runtime.Rendering
{
    public sealed class ExportSession : IFrameListener
    {
        public const double ResultsMs = 8000.0;
        private const long LongestPpWaitMs = 60_000;
        private const long ReportEveryMs = 250;

        private readonly WorkerJob job;
        private readonly GameView game;
        private readonly StepPlan plan;
        private readonly ReplayStarter starter;
        private readonly PlayScreen playScreen;
        private readonly Stopwatch reportClock = Stopwatch.StartNew();
        private readonly Stopwatch ppWait = new Stopwatch();
        private ExportStage stage = ExportStage.Opening;
        private Recorder? recorder;
        private double resultsStartMs;
        private double songSpeed = 1.0;
        private long reportedFrames;

        public ExportSession(WorkerJob job, GameView game)
        {
            this.job = job;
            this.game = game;
            plan = new StepPlan(job.FramesPerSecond, job.Subframes);
            starter = new ReplayStarter(game);
            playScreen = new PlayScreen(game);
        }

        // Parts outside the video are stepped through without drawing. neki's
        // own jump is faster, but it judges some spinners wrong.
        public bool SkipsFrame()
        {
            ChangeStage();
            if (IsRecording)
            {
                bool wanted = recorder!.WantsNextStep;
                recorder.StepPassed();
                Report();
                return !wanted;
            }
            return playScreen.HasBeenDrawn;
        }

        public void FrameStarts()
        {
            if (IsRecording)
            {
                recorder!.StartStep();
            }
        }

        public void FrameDrawn()
        {
            playScreen.FrameDrawn();
            if (IsRecording)
            {
                recorder!.StepDrawn();
            }
        }

        private bool IsRecording => stage == ExportStage.Range
            || stage == ExportStage.Results;

        private void ChangeStage()
        {
            switch (stage)
            {
                case ExportStage.Opening:
                    Open();
                    break;
                case ExportStage.BeforeRange:
                    WaitForPp();
                    StartRangeWhenReached();
                    break;
                case ExportStage.Range:
                    EndRangeWhenPassed();
                    break;
                case ExportStage.ToResults:
                    StartResultsWhenShown();
                    break;
                case ExportStage.Results:
                    EndResults();
                    break;
            }
        }

        private void Open()
        {
            starter.Step();
            if (!starter.HasStarted)
            {
                return;
            }
            RenderClock.StepMs = plan.StepMs;
            stage = ExportStage.BeforeRange;
            StartRangeWhenReached();
        }

        // The pp counter shows 0 until its background work is done, which
        // starts a moment after the play. The work can fail without a
        // word, so the wait has an end.
        private void WaitForPp()
        {
            ppWait.Start();
            while (game.IsWorkingOutPp
                && ppWait.ElapsedMilliseconds < LongestPpWaitMs)
            {
                Thread.Sleep(1);
            }
            ppWait.Stop();
        }

        private void StartRangeWhenReached()
        {
            if (!game.IsPlaying)
            {
                throw new InvalidOperationException(
                    "the replay ended before the clip starts");
            }
            if (job.StartMs is int start && game.SongTimeMs < start)
            {
                return;
            }
            recorder = new Recorder(job, game, plan);
            stage = ExportStage.Range;
        }

        private void EndRangeWhenPassed()
        {
            WaitForPp();
            game.RememberScore();
            bool playEnded = !game.IsPlaying;
            bool clipEnded =
                job.EndMs is int end && game.SongTimeMs >= end;
            if (!playEnded && !clipEnded)
            {
                return;
            }
            if (!job.ShowResults)
            {
                Finish();
                return;
            }
            recorder!.Cut();
            stage = ExportStage.ToResults;
            StartResultsWhenShown();
        }

        private void StartResultsWhenShown()
        {
            if (!game.ShowsResults)
            {
                return;
            }
            resultsStartMs = recorder!.RecordedMs;
            stage = ExportStage.Results;
        }

        private void EndResults()
        {
            double shownMs = recorder!.RecordedMs - resultsStartMs;
            if (shownMs >= ResultsMs)
            {
                Finish();
            }
        }

        private void Finish()
        {
            recorder!.Finish();
            RenderMode.MarkFinished();
            WorkerReport.Sound(recorder.Sound);
            WorkerReport.Score(game.LastScore());
            WorkerReport.Done();
            Process.GetCurrentProcess().Kill();
        }

        private void Report()
        {
            long passed = reportClock.ElapsedMilliseconds;
            if (passed < ReportEveryMs)
            {
                return;
            }
            const double msPerSecond = 1000.0;
            long frames = recorder!.Frames;
            double framesPerSecond =
                (frames - reportedFrames) * msPerSecond / passed;
            reportedFrames = frames;
            reportClock.Restart();
            WorkerReport.Progress(Share(), framesPerSecond);
        }

        private double Share()
        {
            double start = job.StartMs ?? 0;
            double end = job.EndMs ?? game.SongLengthMs;
            double resultsMs = job.ShowResults ? ResultsMs : 0;
            if (stage == ExportStage.Results)
            {
                double leftMs = ResultsMs
                    - (recorder!.RecordedMs - resultsStartMs);
                return 1.0 - (leftMs / (resultsStartMs + ResultsMs));
            }
            songSpeed = game.Song()?.Rate ?? songSpeed;
            double playMs = (end - start) / songSpeed;
            double passed = Math.Max(0.0, Math.Min(1.0,
                (game.SongTimeMs - start) / (end - start)));
            return passed * playMs / (playMs + resultsMs);
        }
    }
}
