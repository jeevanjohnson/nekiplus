using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NekiPlus.Runtime.Rendering.Audio;
using NekiPlus.Runtime.Rendering.Jobs;
using NekiPlus.Runtime.Rendering.Video;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class Preview : IDisposable
    {
        private readonly WorkerFolder folder;
        private readonly Task<string> preparing;
        private WorkerProcess? worker;
        private bool isPaused;
        private RenderChoices choices;
        private int volume;

        public Preview(WorkerFolder folder, RenderOrder order,
            int width, int height, int startMs, int volume, bool isPaused)
        {
            this.folder = folder;
            this.isPaused = isPaused;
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
            preparing = Task.Run(() => folder.Prepare(job, order.Choices,
                order.Settings, order.Score.Replay.Path));
        }

        public PictureShare Pictures { get; }

        public bool HasPicture => Pictures.Number > 0;

        public RenderChoices StartedWith { get; }

        public ReplayMistakes? Mistakes => worker?.Mistakes;

        public double? Speed => worker?.Speed;

        public SoundReading? Sound => worker?.Sound;

        public string? Problem { get; private set; }

        public void Update()
        {
            if (worker != null)
            {
                Problem ??= worker.Problem;
                return;
            }
            if (Problem != null || !preparing.IsCompleted)
            {
                return;
            }
            try
            {
                worker = new WorkerProcess(
                    folder, preparing.GetAwaiter().GetResult(), false);
                Pause(isPaused);
                Show(choices);
            }
            catch (Exception problem)
            {
                Problem = problem.Message;
            }
        }

        public void Pause(bool paused)
        {
            isPaused = paused;
            worker?.Send(paused
                ? CommandReader.PauseWord : CommandReader.PlayWord);
        }

        public void Show(RenderChoices wanted)
        {
            choices = wanted;
            SetVolume(volume);
            foreach (KeyValuePair<string, int> pair
                in WorkerSettings.Live(wanted))
            {
                worker?.Send(CommandReader.Set(pair.Key, pair.Value));
            }
        }

        public void SetVolume(int percent)
        {
            volume = percent;
            worker?.Send(CommandReader.Set(WorkerSettings.OutputKey,
                WorkerSettings.OutputLevel(choices, percent)));
        }

        public void Seek(int songMs)
        {
            worker?.Send(CommandReader.Seek(songMs));
        }

        public void Dispose()
        {
            worker?.Dispose();
            Pictures.Dispose();
        }
    }
}
