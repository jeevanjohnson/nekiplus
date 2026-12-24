using System;
using System.Diagnostics;
using System.Drawing;
using NekiPlus.Runtime.Notices;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Takes the notices in when the screen has room for them and shows them
    // where they cover the least.
    public sealed class NoticeDesk
    {
        private const float LeastLight = 0.5f;
        private const double LongestFrameMs = 100;

        private readonly GameControls game;
        private readonly NoticeScreen screen;
        private readonly NoticeBorder border;
        private readonly NoticeBell bell;
        private readonly NoticeSound sound;
        private readonly HeldArea held = new HeldArea();
        private readonly Stopwatch frame = Stopwatch.StartNew();
        private INoticeCorner? corner;

        public NoticeDesk(
            GameControls game, ProfileWindows windows,
            Action open, Action openQueue)
        {
            this.game = game;
            NoticeLines lines = new NoticeLines(List, open);
            screen = new NoticeScreen(game, windows);
            border = new NoticeBorder(List, screen, lines);
            bell = new NoticeBell(List, lines, open, openQueue);
            sound = new NoticeSound(game.Members);
        }

        public NoticeList List { get; } = new NoticeList();

        public bool IsShown => corner != null;

        public bool HasBorderBehindWindow => screen.HasBorderBehindWindow;

        // A stack in use stays when the menu fades away.
        private bool IsLit =>
            held.IsHeld || screen.Light() >= LeastLight;

        public void Update(
            PointF mouse, bool isCovered, bool isPanelOpen)
        {
            double passed = Math.Min(
                LongestFrameMs, frame.Elapsed.TotalMilliseconds);
            frame.Restart();
            corner = isCovered ? null : Corner(screen.Spot());
            List.HasPreviews = game.Settings.ShowsNotices;
            if (corner != null || isPanelOpen)
            {
                TakeIn();
            }
            Hold(mouse);
            if (corner != null && !held.IsHeld && IsLit)
            {
                List.Pass(passed);
            }
        }

        public bool IsOver(PointF point)
        {
            return corner?.IsOver(point) == true && IsLit;
        }

        public void Draw(Stage stage, NoticeWork? work)
        {
            corner!.Draw(stage, work, held.IsHeld);
            held.Cover(corner.Area);
        }

        public void DrawBehindWindow(Stage stage, NoticeWork? work)
        {
            border.DrawBehindWindow(stage, work);
        }

        public void MouseMove(PointF point)
        {
            corner?.MouseMove(point);
        }

        public void MouseDown(PointF point)
        {
            corner?.MouseDown(point);
        }

        public void RightDown(PointF point)
        {
            corner?.RightDown(point);
        }

        private INoticeCorner? Corner(NoticeSpot spot)
        {
            switch (spot)
            {
                case NoticeSpot.None:
                    return null;
                case NoticeSpot.Bell:
                    return bell;
                default:
                    return border;
            }
        }

        private void Hold(PointF mouse)
        {
            if (corner == null || List.Unread == 0)
            {
                held.LetGo();
                return;
            }
            held.Follow(mouse, IsLit && corner.OpensStack(mouse));
        }

        private void TakeIn()
        {
            List.LetIn(raises: corner == border);
            if (List.TakeArrival() && game.Settings.HasNoticeSound)
            {
                sound.Play();
            }
        }
    }
}
