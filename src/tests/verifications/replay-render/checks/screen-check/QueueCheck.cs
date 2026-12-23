using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using NekiPlus.Runtime.Rendering.Client;

namespace ScreenCheck
{
    // Fills the queue and dies in the middle of the first video, then opens
    // it again and lets it finish.
    public sealed class QueueCheck
    {
        public const string FakeName = "check-account-name";
        public const string FakePassword = "check-password";

        private const int ClipStartMs = 60_000;
        private const int ClipEndMs = 66_000;
        private const double KillShare = 0.2;
        private const double PatienceSeconds = 300;

        private readonly GameFolder game;
        private readonly Report report;
        private readonly RenderQueue queue;

        public QueueCheck(GameFolder game, Report report)
        {
            this.game = game;
            this.report = report;
            queue = new RenderQueue(game.Files, game.Settings);
        }

        private string NotePath => Path.Combine(game.Files.WorkFolder, "expected.txt");

        public void FillAndDie(string ffmpeg)
        {
            Add(ffmpeg, showsMods: true, rate: 60);
            Add(ffmpeg, showsMods: false, rate: 60);
            Add(ffmpeg, showsMods: true, rate: 30);
            File.WriteAllText(NotePath, Describe());
            Wait(() => queue.Tasks[0].Share > KillShare);
            Console.WriteLine("killed at " + queue.Tasks[0].Share.ToString("0%")
                + ", unfinished file: " + File.Exists(queue.Tasks[0].OutputPath));
            Process.GetCurrentProcess().Kill();
        }

        public void Finish()
        {
            string saved = File.ReadAllText(Path.Combine(game.Files.WorkFolder, "queue.json"));
            report.Check("the saved queue has no account name or password",
                saved.Contains("DimLevel") && !saved.Contains(FakeName)
                    && !saved.Contains(FakePassword), "");
            report.Check("the same videos wait in the same order",
                Describe() == File.ReadAllText(NotePath), queue.Waiting + " waiting");
            report.Check("the unfinished file is gone",
                queue.Tasks.All(task => !File.Exists(task.OutputPath)), "");
            bool ended = Wait(() => queue.Left == 0);
            report.Check("every video is finished",
                ended && queue.Tasks.Count > 0 && queue.Tasks.All(
                task => task.State == JobState.Done && File.Exists(task.OutputPath)),
                string.Join(", ", queue.Tasks.Select(task => task.State + task.Problem)));
        }

        private void Add(string ffmpeg, bool showsMods, int rate)
        {
            RenderChoices choices = new RenderChoices
            {
                Width = 1280,
                Height = 720,
                FramesPerSecond = rate,
                BlurSubframes = RenderChoices.NoBlur,
                Look = new Look { ShowMods = showsMods },
                ShowResults = true,
                Folder = Path.Combine(game.Files.WorkFolder, "videos"),
            };
            queue.Add(new RenderOrder(game.Score, choices, game.Settings.Snapshot(),
                ClipStartMs, ClipEndMs, false), ffmpeg, Encoder.X264, 10);
        }

        private string Describe()
        {
            return string.Join("\n", queue.Tasks.Select(task => task.OutputPath + " "
                + task.Ticket.Summary + " mods " + task.Ticket.Job.ShowMods));
        }

        private bool Wait(Func<bool> isDone)
        {
            Stopwatch clock = Stopwatch.StartNew();
            while (!isDone())
            {
                if (clock.Elapsed.TotalSeconds > PatienceSeconds)
                {
                    return false;
                }
                queue.Update(false);
                Thread.Sleep(5);
            }
            return true;
        }
    }
}
