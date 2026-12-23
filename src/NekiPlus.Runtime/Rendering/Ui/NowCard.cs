using System;
using System.Drawing;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // The video being made, big, at the top of the queue.
    public sealed class NowCard
    {
        public const float HeightUnits = 118f;

        private const float PadUnits = 10f;
        private const float GapUnits = 12f;
        private const float LineUnits = 14f;
        private const float BarUnits = 20f;
        private const float RoundUnits = 12f;
        private const float WideShare = 16f / 9f;
        private const string Pause = "pause while playing a map";
        private const string Cancel = "cancel";

        private readonly LiveSettings settings;
        private readonly TaskPictures pictures;
        private readonly Action<RenderTask> remove;

        public NowCard(LiveSettings settings, TaskPictures pictures,
            Action<RenderTask> remove)
        {
            this.settings = settings;
            this.pictures = pictures;
            this.remove = remove;
        }

        public RectangleF Place { get; set; }

        public void Draw(Stage stage, RenderTask task, float unit)
        {
            stage.ShowSmall(pictures.Of(task), Picture(unit), 7f * unit);
            stage.Progress(Bar(unit), task.Share, unit);
        }

        public void Paint(Painter painter, RenderTask task)
        {
            float unit = painter.Units(1f);
            painter.Box(Place, Theme.Glass, Theme.Line, RoundUnits);
            RectangleF line = Right(unit);
            line.Height = LineUnits * unit;
            painter.Text(task.Ticket.ShortTitle, line, Theme.Text,
                StringAlignment.Near, true, 11f);
            line.Y += line.Height;
            painter.Text(task.Ticket.Play, line, Theme.Muted);
            line.Y += line.Height;
            painter.Text(task.Ticket.Summary, line, Theme.Muted);
            RectangleF bar = Bar(unit);
            painter.Box(bar, Color.Transparent, Theme.LineHover, 99f);
            painter.Text(BarText(task), bar, Theme.Text,
                StringAlignment.Center);
            PaintPills(painter, task);
        }

        public static string BarText(RenderTask task)
        {
            string start = task.IsPaused
                ? "paused · " : string.Empty;
            return start + TaskWords.Percent(task)
                + " · " + TaskWords.TimeLeft(task);
        }

        private void PaintPills(Painter painter, RenderTask task)
        {
            RectangleF right = Right(painter.Units(1f));
            float height = painter.Units(Painter.PillUnits);
            float top = right.Bottom - height;
            bool pauses = settings.PausesInPlay;
            painter.Pill(Pause, new RectangleF(right.X, top,
                painter.PillWidth(Pause), height),
                () => settings.PausesInPlay = !pauses,
                pauses ? PillKind.Picked : PillKind.Plain);
            float width = painter.PillWidth(Cancel);
            painter.Pill(Cancel, new RectangleF(
                right.Right - width, top, width, height),
                () => remove(task), PillKind.Danger);
        }

        private RectangleF Picture(float unit)
        {
            RectangleF inside = Place;
            inside.Inflate(-PadUnits * unit, -PadUnits * unit);
            inside.Width = inside.Height * WideShare;
            return inside;
        }

        private RectangleF Right(float unit)
        {
            RectangleF picture = Picture(unit);
            return RectangleF.FromLTRB(
                picture.Right + (GapUnits * unit), picture.Y,
                Place.Right - (PadUnits * unit), picture.Bottom);
        }

        private RectangleF Bar(float unit)
        {
            RectangleF right = Right(unit);
            float under = Painter.PillUnits + 7f;
            return new RectangleF(right.X,
                right.Bottom - ((under + BarUnits) * unit),
                right.Width, BarUnits * unit);
        }
    }
}
