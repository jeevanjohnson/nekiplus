using System;
using System.Collections.Generic;
using NekiPlus.Runtime.Rendering.Audio;
using NekiPlus.Runtime.Rendering.Jobs;
using NekiPlus.Runtime.Rendering.Messages;
using NekiPlus.Runtime.Rendering.Video;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class Preview : IDisposable
    {
        private readonly HiddenNeki run;
        private RenderChoices choices;
        private int volume;

        public Preview(WorkerFolder folder, RenderOrder order,
            int width, int height, int startMs, int volume, bool isPaused)
        {
            this.volume = volume;
            choices = order.Choices;
            StartedWith = order.Choices;
            string name = RenderOrder.NewShareName();
            Pictures = new PictureShare(name);
            WorkerJob job = new WorkerJob
            {
                Kind = JobKind.Preview,
                PictureShare = name,
                Width = width,
                Height = height,
                StartMs = startMs,
                OutputLevel =
                    WorkerSettings.OutputLevel(choices, volume),
                ShowScoreboard = order.Choices.Look.ShowScoreboard,
                BoardRows = order.Choices.BoardRows,
                ReplayMode = order.Score.Replay.Mode,
                ShowKeys = order.Choices.Look.ShowKeys,
                ShowMods = order.Choices.Look.ShowMods,
            };
            run = new HiddenNeki(folder, new RunRequest(job, order.Choices,
                order.Settings, order.Score.Replay.Path),
                isBackground: false, WorkerProcess.Start);
            Pause(isPaused);
            Show(choices);
        }

        public PictureShare Pictures { get; }

        public bool HasPicture => Pictures.Number > 0;

        public RenderChoices StartedWith { get; }

        public ReplayMistakes? Mistakes => run.News.Mistakes;

        public double? Speed => run.News.Speed;

        public SoundReading? Sound => run.News.Sound;

        public string? Problem =>
            run.State == RunState.Failed ? run.Problem : null;

        public void Pause(bool paused)
        {
            run.Tell(CommandLines.Pause(paused));
        }

        public void Show(RenderChoices wanted)
        {
            choices = wanted;
            SetVolume(volume);
            foreach (KeyValuePair<string, int> pair
                in WorkerSettings.Live(wanted))
            {
                run.Tell(CommandLines.Set(pair.Key, pair.Value));
            }
        }

        public void SetVolume(int percent)
        {
            volume = percent;
            run.Tell(CommandLines.Set(WorkerSettings.OutputKey,
                WorkerSettings.OutputLevel(choices, percent)));
        }

        public void Seek(int songMs)
        {
            run.Tell(CommandLines.Seek(songMs));
        }

        public void Dispose()
        {
            run.End();
            Pictures.Dispose();
        }
    }
}
