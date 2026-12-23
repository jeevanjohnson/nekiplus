using System;
using System.Collections.Generic;
using NekiPlus.Runtime.Rendering.Jobs;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class RenderOrder
    {
        public RenderOrder(ScoreMap score, RenderChoices choices,
            IReadOnlyDictionary<string, string> settings,
            int startMs, int endMs, bool isWhole)
        {
            Score = score;
            Choices = choices;
            Settings = settings;
            StartMs = startMs;
            EndMs = endMs;
            IsWhole = isWhole;
        }

        public ScoreMap Score { get; }

        public RenderChoices Choices { get; }

        public IReadOnlyDictionary<string, string> Settings { get; }

        public int StartMs { get; }

        public int EndMs { get; }

        public bool IsWhole { get; }

        // Speed mods make the video shorter than the part of the song.
        public double Seconds
        {
            get
            {
                const double msPerSecond = 1000.0;
                double playMs = (EndMs - StartMs)
                    / Score.Speed;
                double resultsMs = Choices.ShowResults
                    ? ExportSession.ResultsMs : 0;
                return (playMs + resultsMs) / msPerSecond;
            }
        }

        public string Summary
        {
            get
            {
                return IsWhole ? Choices.Summary
                    : Choices.Summary + " · clip "
                    + TimeText.Clock(StartMs) + " to "
                    + TimeText.Clock(EndMs);
            }
        }

        public WorkerJob ToJob(string ffmpeg, Encoder encoder,
            string output, string pictures)
        {
            return new WorkerJob
            {
                Kind = JobKind.Export,
                FfmpegPath = ffmpeg,
                EncoderArguments =
                    EncoderBook.Arguments(encoder, Choices.Quality),
                OutputPath = output,
                PictureShare = pictures,
                Width = Choices.Width,
                Height = Choices.Height,
                FramesPerSecond = Choices.FramesPerSecond,
                Subframes = Choices.BlurSubframes,
                StartMs = IsWhole ? (int?)null : StartMs,
                EndMs = IsWhole ? (int?)null : EndMs,
                ShowResults = Choices.ShowResults,
                ShowScoreboard = Choices.Look.ShowScoreboard,
                BoardRows = Choices.BoardRows,
                ReplayMode = Score.Replay.Mode,
                ShowKeys = Choices.Look.ShowKeys,
                ShowMods = Choices.Look.ShowMods,
            };
        }

        public static string NewShareName()
        {
            return "nekiplus-" + Guid.NewGuid().ToString("N");
        }
    }
}
