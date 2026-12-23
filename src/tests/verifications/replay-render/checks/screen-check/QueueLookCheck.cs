using System;
using System.Drawing;
using System.IO;
using System.Linq;
using NekiPlus.Runtime.Rendering.Client;
using NekiPlus.Runtime.Rendering.Ui;

namespace ScreenCheck
{
    // Uses the queue window and the pill at the top right with real videos:
    // one that works, one that fails, one being made and two that wait.
    public sealed class QueueLookCheck
    {
        private const int StartMs = 60_000;
        private const double PatienceSeconds = 240;
        private const double NoticeSeconds = 12;
        private static readonly PointF Away = new PointF(300, 300);
        private static readonly PointF UsualPill = new PointF(850, 22);
        private static readonly PointF MenuPill = new PointF(50, 483);
        private static readonly PointF ClearList = new PointF(717, 340.6f);
        private static readonly PointF Cancel = new PointF(704, 201);

        private readonly PageMouse mouse;
        private readonly Report report;
        private readonly GameFolder game;
        private readonly RenderQueue queue;
        private readonly Badge badge;
        private readonly QueueWindow window;
        private int opened;

        public QueueLookCheck(HiddenScreen screen, Report report,
            GameFolder game, string pictures)
        {
            this.report = report;
            this.game = game;
            mouse = new PageMouse(screen, pictures);
            queue = new RenderQueue(game.Files, game.Settings);
            badge = new Badge(queue, () => opened++);
            window = new QueueWindow(queue, game.Settings, () => { });
        }

        public void Run(string ffmpeg)
        {
            mouse.Save("queue 0 empty", window.Draw);
            RenderTask works = Add(ffmpeg, 1, "it works");
            RenderTask fails = Add("no-ffmpeg.exe", 1, "it fails");
            Add(ffmpeg, 60, "it is made");
            Add(ffmpeg, 60, "it waits first");
            Add(ffmpeg, 60, "it waits second");
            CheckPill(works, fails);
            CheckWindow();
            SaveProgress("queue 7 progress done", works);
            SaveProgress("queue 8 progress failed", fails);
            queue.CancelAll();
            queue.WaitForCleanUp();
        }

        private void CheckPill(RenderTask works, RenderTask fails)
        {
            Wait(() => works.Share > 0.3);
            mouse.Save("queue 1 pill", DrawBadge);
            CheckMainMenu();
            badge.MouseMove(mouse.Spot(UsualPill));
            mouse.Save("queue 2 card", DrawBadge);
            badge.MouseDown(mouse.Spot(UsualPill));
            report.Check("a click on the pill opens the queue", opened == 1, "");
            badge.MouseMove(mouse.Spot(Away));
            Wait(() => works.State == JobState.Done);
            mouse.Save("queue 3 saved", DrawBadge);
            report.Check("a finished video tells how loud it is",
                works.Sound?.IsSilent == false, TaskWords.Result(works));
            bool failed = Wait(() => fails.State == JobState.Failed);
            mouse.Save("queue 4 failed", DrawBadge);
            report.Check("a broken video fails with a reason",
                failed && fails.Problem.Length > 0, fails.Problem);
            RenderTask? news() => PageMouse.Hidden<RenderTask?>(badge, "news");
            report.Check("the notice is there and goes away by itself",
                news() == fails && Wait(() => news() == null, NoticeSeconds), "");
        }

        private void CheckMainMenu()
        {
            badge.IsAtBottomLeft = true;
            badge.MouseMove(mouse.Spot(MenuPill));
            mouse.Save("queue 1b main menu", DrawBadge);
            badge.MouseMove(mouse.Spot(MenuPill));
            mouse.Save("queue 1c main menu card", DrawBadge);
            report.Check("on the main menu it is at the bottom left",
                badge.IsOver(mouse.Spot(MenuPill)) && !badge.IsOver(mouse.Spot(UsualPill)), "");
            badge.MouseMove(mouse.Spot(Away));
            badge.IsAtBottomLeft = false;
            mouse.Save("queue 1 pill", DrawBadge);
        }

        private void CheckWindow()
        {
            Wait(() => queue.Current?.Share > 0.1);
            mouse.Save("queue 5 window", window.Draw);
            QueueList list = PageMouse.Hidden<QueueList>(window, "list");
            QueueItem[] waiting = list.Seen.Where(
                item => item.Task?.State == JobState.Waiting).ToArray();
            mouse.Drag(window, mouse.Middle(waiting[0].Place),
                mouse.Middle(waiting[1].Place));
            report.Check("dragging a waiting video changes the order",
                queue.Tasks.Where(task => task.State == JobState.Waiting)
                    .SequenceEqual(new[] { waiting[1].Task!, waiting[0].Task! }), "");
            mouse.Click(window, ClearList);
            report.Check("clear list removes the ended videos",
                queue.Tasks.All(task => task.IsLeft), "");
            RenderTask? made = queue.Current;
            mouse.Save("queue 6 cleared", window.Draw);
            mouse.Click(window, Cancel);
            report.Check("cancel stops the video being made",
                made != null && !queue.Tasks.Contains(made), "");
        }

        private void DrawBadge(Stage stage)
        {
            queue.Update(false);
            badge.Update();
            if (badge.IsWanted)
            {
                badge.Draw(stage);
            }
        }

        private bool Wait(Func<bool> isDone, double seconds = PatienceSeconds)
        {
            return mouse.Wait(seconds, DrawBadge, isDone);
        }

        private void SaveProgress(string name, RenderTask task)
        {
            ProgressPanel panel = new ProgressPanel(task, () => { }, () => { });
            mouse.Save(name, stage =>
            {
                int width = stage.Size.Width / 3;
                panel.Surface.Place = new Rectangle(
                    stage.Size.Width - width, 0, width, stage.Size.Height);
                panel.Update();
                panel.Draw(stage, Painter.UnitFor(stage.Size));
            });
        }

        private RenderTask Add(string ffmpeg, int seconds, string folder)
        {
            RenderChoices choices = new RenderChoices
            {
                Width = 1280,
                Height = 720,
                MasterPercent = 50,
                ShowResults = false,
                Folder = Path.Combine(game.Files.WorkFolder, "looks", folder),
            };
            return queue.Add(new RenderOrder(game.Score, choices,
                game.Settings.Snapshot(), StartMs, StartMs + (seconds * 1000), false),
                ffmpeg, Encoder.X264, 10);
        }
    }
}
