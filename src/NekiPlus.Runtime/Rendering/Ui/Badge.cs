using System;
using System.Diagnostics;
using System.Drawing;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // The renders' progress in a corner of neki. A pill that fills, a
    // card while the mouse is on it, and a short notice after each video.
    public sealed class Badge
    {
        private const float EdgeUnits = 12f;
        private const float PillUnits = 22f;
        private const float PadUnits = 12f;
        private const float DotUnits = 6f;
        private const float GapUnits = 7f;
        private const float CardWidthUnits = 222f;
        private const float CardHeightUnits = 82f;
        private const float CardPadUnits = 10f;
        private const float CardRoundUnits = 12f;
        private const float ThumbUnits = 34f;
        private const float BarUnits = 20f;
        private const float WideShare = 16f / 9f;
        private const long NoticeMs = 8000;
        private const string WidestPercent = "88%";

        private readonly RenderQueue queue;
        private readonly Action open;
        private readonly Surface surface;
        private readonly SurfaceGroup surfaces;
        private readonly TaskPictures pictures = new TaskPictures();
        private readonly Stopwatch noticeClock = new Stopwatch();
        private RenderTask? news;
        private RenderTask? lastEnded;
        private RenderTask? pictured;
        private float pillWidth;
        private bool isHot;
        private string shown = string.Empty;

        public Badge(RenderQueue queue, Action open)
        {
            this.queue = queue;
            this.open = open;
            surface = new Surface(Paint);
            surfaces = new SurfaceGroup(surface);
        }

        public bool IsShown { get; private set; }

        // The main menu has neki's music player at the top right.
        public bool IsAtBottomLeft { get; set; }

        public bool IsWanted => news != null || queue.Current != null;

        private bool IsCard => isHot && news == null;

        private string LinkText =>
            news!.State == JobState.Done ? "play" : "see why";

        private string NewsText => news!.State == JobState.Done
            ? "video saved" : "a video failed";

        // A window already shows how the video ended.
        public void Hide(bool forgetsNews)
        {
            IsShown = false;
            isHot = false;
            if (forgetsNews)
            {
                news = null;
            }
        }

        public void Update()
        {
            if (queue.LastEnded != lastEnded)
            {
                lastEnded = queue.LastEnded;
                news = lastEnded;
                noticeClock.Reset();
            }
            if (noticeClock.ElapsedMilliseconds > NoticeMs && !isHot)
            {
                news = null;
                noticeClock.Reset();
            }
        }

        public bool IsOver(PointF point)
        {
            return IsShown && surfaces.IsOver(point);
        }

        public void MouseMove(PointF point)
        {
            isHot = surfaces.IsOver(point);
            surfaces.MouseMove(point);
        }

        public void MouseDown(PointF point)
        {
            surfaces.MouseDown(point);
            surfaces.MouseUp();
        }

        public void Draw(Stage stage)
        {
            IsShown = true;
            float unit = Painter.UnitFor(stage.Size);
            string now = Words();
            if (now != shown)
            {
                shown = now;
                pillWidth = PillWidth();
                surface.Change();
            }
            Place(stage.Size, unit);
            RectangleF place = surface.Place;
            stage.Fill(place, Theme.Card,
                IsCard ? CardRoundUnits * unit : place.Height / 2);
            if (news != null)
            {
                noticeClock.Start();
            }
            else
            {
                DrawTask(stage, queue.Current!, unit);
            }
            surface.Draw(stage, unit);
        }

        private void DrawTask(Stage stage, RenderTask task, float unit)
        {
            if (!IsCard)
            {
                stage.Progress(surface.Place, task.Share, unit);
                return;
            }
            if (task != pictured)
            {
                pictures.Dispose();
                pictured = task;
            }
            stage.ShowSmall(pictures.Of(task),
                Thumb(surface.Place, unit), 5f * unit);
            stage.Progress(Bar(surface.Place, unit), task.Share, unit);
        }

        private string Words()
        {
            if (news != null)
            {
                return NewsText;
            }
            RenderTask task = queue.Current!;
            return IsCard + Heading() + TaskWords.Percent(task)
                + TaskWords.TimeLeft(task) + task.Ticket.ShortTitle;
        }

        private string Heading()
        {
            return queue.RunTotal == 1 ? "rendering"
                : "rendering " + queue.RunPosition
                    + " of " + queue.RunTotal;
        }

        private void Place(Size size, float unit)
        {
            float width = IsCard ? CardWidthUnits : pillWidth;
            float height = IsCard ? CardHeightUnits : PillUnits;
            float edge = EdgeUnits * unit;
            float right = size.Width - edge - (width * unit);
            float bottom = size.Height - edge - (height * unit);
            surface.Place = Rectangle.Round(new RectangleF(
                IsAtBottomLeft ? edge : right,
                IsAtBottomLeft ? bottom : edge,
                width * unit, height * unit));
        }

        private float PillWidth()
        {
            float words = news == null
                ? Surface.WidthOf(Heading() + " · " + WidestPercent)
                : DotUnits + (GapUnits * 2) + Surface.WidthOf(NewsText)
                    + Surface.WidthOf(LinkText);
            return words + (PadUnits * 2);
        }

        private void Paint(Painter painter)
        {
            RectangleF place = painter.Place;
            Color edge = isHot ? Theme.AccentLineHover : Theme.LineHover;
            if (IsCard)
            {
                painter.Box(place, Color.Transparent, edge, CardRoundUnits);
                painter.Press(place, _ => open());
                PaintCard(painter, queue.Current!);
                return;
            }
            painter.Press(place, _ => open());
            if (news != null)
            {
                PaintNews(painter, news);
                return;
            }
            painter.Box(place, Color.Transparent, edge, 99f);
            painter.Text(Heading() + " · "
                + TaskWords.Percent(queue.Current!), place,
                Theme.Text, StringAlignment.Center);
        }

        private void PaintNews(Painter painter, RenderTask task)
        {
            const int clear = 130;
            bool isDone = task.State == JobState.Done;
            Color colour = isDone ? Theme.Good : Theme.Bad;
            RectangleF place = painter.Place;
            painter.Box(place, Color.Transparent,
                Color.FromArgb(clear, colour), 99f);
            float gap = painter.Units(GapUnits);
            float size = painter.Units(DotUnits);
            place.Inflate(-painter.Units(PadUnits), 0);
            painter.Dot(new RectangleF(place.X,
                place.Y + ((place.Height - size) / 2), size, size), colour);
            RectangleF words = place;
            words.X += size + gap;
            painter.Text(NewsText, words, Theme.Text);
            float width = painter.WidthOf(LinkText) + painter.Units(2f);
            painter.Pill(LinkText, new RectangleF(place.Right - width,
                place.Y, width, place.Height), () => Answer(task),
                PillKind.Link);
        }

        private void Answer(RenderTask task)
        {
            news = null;
            if (task.State == JobState.Done)
            {
                VideoActions.Play(task);
                return;
            }
            open();
        }

        private void PaintCard(Painter painter, RenderTask task)
        {
            RectangleF place = painter.Place;
            float unit = painter.Units(1f);
            float line = painter.Units(ThumbUnits / 2);
            float left = Thumb(place, unit).Right
                + painter.Units(GapUnits + 1);
            float right = place.Right - painter.Units(CardPadUnits);
            RectangleF top = new RectangleF(left,
                place.Y + painter.Units(CardPadUnits), right - left, line);
            painter.Text(task.Ticket.ShortTitle, top, Theme.Text,
                StringAlignment.Near, true);
            top.Y += line;
            string waiting = queue.Waiting == 0 ? string.Empty
                : " · " + queue.Waiting + " waiting";
            painter.Text(TaskWords.TimeLeft(task) + waiting,
                top, Theme.Muted);
            RectangleF bar = Bar(place, unit);
            painter.Box(bar, Color.Transparent, Theme.LineHover, 99f);
            painter.Text(TaskWords.Percent(task), bar, Theme.Text,
                StringAlignment.Center);
        }

        private static RectangleF Thumb(RectangleF card, float unit)
        {
            float pad = CardPadUnits * unit;
            float height = ThumbUnits * unit;
            return new RectangleF(card.X + pad, card.Y + pad,
                height * WideShare, height);
        }

        private static RectangleF Bar(RectangleF card, float unit)
        {
            float pad = CardPadUnits * unit;
            float height = BarUnits * unit;
            return new RectangleF(card.X + pad,
                card.Bottom - pad - height,
                card.Width - (pad * 2), height);
        }
    }
}
