using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class QueueWindow : IPage
    {
        private const float WidthUnits = 600f;
        private const float MostHeightUnits = 440f;
        private const float EmptyUnits = 90f;
        private const float PadUnits = 14f;
        private const float GapUnits = 8f;
        private const float HeadUnits = 19f;
        private const float SpeedUnits = 126f;
        private const float RoundUnits = 14f;
        private const float TitleSize = 14f;
        private const string Title = "render queue";

        private readonly RenderQueue queue;
        private readonly LiveSettings settings;
        private readonly Action close;
        private readonly Surface surface;
        private readonly SurfaceGroup surfaces;
        private readonly TaskPictures pictures = new TaskPictures();
        private readonly QueueList list;
        private readonly QueueRows rows;
        private readonly NowCard now;
        private float unit;
        private float topUnits = MostHeightUnits;
        private string shown = string.Empty;

        public QueueWindow(
            RenderQueue queue, LiveSettings settings, Action close)
        {
            this.queue = queue;
            this.settings = settings;
            this.close = close;
            surface = new Surface(Paint);
            surfaces = new SurfaceGroup(surface);
            list = new QueueList(queue);
            rows = new QueueRows(list, pictures, Remove, queue.ClearEnded);
            now = new NowCard(settings, pictures, Remove);
        }

        public void Draw(Stage stage)
        {
            unit = Painter.UnitFor(stage.Size);
            Place(stage.Size);
            Update();
            stage.Fill(new RectangleF(
                PointF.Empty, stage.Size), Theme.Shade);
            stage.Fill(surface.Place, Theme.Card, RoundUnits * unit);
            if (queue.Current is RenderTask task)
            {
                now.Draw(stage, task, unit);
            }
            rows.Draw(stage, unit);
            surface.Draw(stage, unit);
        }

        public void MouseDown(PointF point)
        {
            if (!surfaces.IsOver(point))
            {
                close();
                return;
            }
            surfaces.MouseDown(point);
        }

        public void MouseMove(PointF point)
        {
            surfaces.MouseMove(point);
        }

        public void MouseUp()
        {
            surfaces.MouseUp();
        }

        public void Wheel(PointF point, int clicks, bool withControl)
        {
            list.Scroll(-clicks);
        }

        public void KeyDown(Keys key)
        {
            if (key == Keys.Escape)
            {
                close();
            }
        }

        public void Closed()
        {
            surfaces.Dispose();
            pictures.Dispose();
        }

        // As high as its videos need, up to most of the screen. It never
        // moves down, or the next click would land on something else.
        private void Place(Size size)
        {
            list.Refresh();
            float card = queue.Current == null
                ? 0 : NowCard.HeightUnits + GapUnits;
            float start = PadUnits + HeadUnits + GapUnits + card;
            float rest = queue.Tasks.Count == 0
                ? EmptyUnits : list.HeightUnits;
            float width = WidthUnits * unit;
            float height = unit * Math.Min(
                MostHeightUnits, start + rest + PadUnits);
            topUnits = Math.Min(
                topUnits, (size.Height - height) / 2 / unit);
            surface.Place = Rectangle.Round(new RectangleF(
                (size.Width - width) / 2, topUnits * unit,
                width, height));
            RectangleF inside = surface.Place;
            inside.Inflate(-PadUnits * unit, -PadUnits * unit);
            now.Place = new RectangleF(inside.X,
                inside.Y + ((HeadUnits + GapUnits) * unit),
                inside.Width, NowCard.HeightUnits * unit);
            list.Fit(RectangleF.FromLTRB(inside.X,
                surface.Place.Y + (start * unit),
                inside.Right, inside.Bottom), unit);
        }

        private void Update()
        {
            string words = settings.IsBackground.ToString()
                + settings.PausesInPlay + TotalText()
                + (queue.Current is RenderTask task
                    ? NowCard.BarText(task) : string.Empty)
                + string.Concat(list.Seen.Select(item => item.Heading
                    + item.Task?.OutputPath + item.Task?.State));
            if (words != shown)
            {
                shown = words;
                surface.Change();
            }
        }

        private void Paint(Painter painter)
        {
            painter.Box(painter.Place,
                Color.Transparent, Theme.LineHover, RoundUnits);
            PaintHead(painter);
            if (queue.Tasks.Count == 0)
            {
                RectangleF rest = painter.Place;
                rest.Y += painter.Units(HeadUnits / 2);
                painter.Text("nothing to render", rest,
                    Theme.Muted, StringAlignment.Center);
                return;
            }
            if (queue.Current is RenderTask task)
            {
                now.Paint(painter, task);
            }
            rows.Paint(painter);
        }

        private void PaintHead(Painter painter)
        {
            RectangleF head = painter.Place;
            head.Inflate(
                -painter.Units(PadUnits), -painter.Units(PadUnits));
            head.Height = painter.Units(HeadUnits);
            float gap = painter.Units(GapUnits);
            painter.Text(Title, head, Theme.Text,
                StringAlignment.Near, true, TitleSize);
            RectangleF exit = new RectangleF(head.Right - head.Height,
                head.Y, head.Height, head.Height);
            painter.Pill("×", exit, close);
            float width = painter.Units(SpeedUnits);
            RectangleF speed = new RectangleF(
                exit.X - gap - width, head.Y, width, head.Height);
            painter.Segments(speed, new[] { "background", "fast" },
                settings.IsBackground ? 0 : 1,
                index => settings.IsBackground = index == 0);
            painter.Text(TotalText(), RectangleF.FromLTRB(
                head.X + gap + painter.WidthOf(Title, true, TitleSize),
                head.Y, speed.X - gap, head.Bottom), Theme.Muted);
        }

        private string TotalText()
        {
            return queue.Left == 0 ? string.Empty : queue.Left
                + " left · " + TimeText.About(queue.SecondsLeft);
        }

        private void Remove(RenderTask task)
        {
            pictures.Forget(task);
            queue.Remove(task);
        }
    }
}
