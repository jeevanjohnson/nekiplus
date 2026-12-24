using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using NekiPlus.Runtime.Notices;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Every notice since neki opened, in a panel at the right side.
    public sealed class NoticesPage : IPage, ITakesRightClick
    {
        private const float WidthUnits = 300f;
        private const float PadUnits = 14f;
        private const float GapUnits = 7f;
        private const float TitleUnits = 26f;
        private const float TitleSize = 21f;
        private const float LineUnits = 13f;
        private const float EdgeUnits = 0.7f;
        private const float DimShare = 0.6f;

        private static readonly (string Name, NoticeGroup Group)[] Filters =
        {
            ("all", NoticeGroup.None),
            ("scores", NoticeGroup.Scores),
            ("videos", NoticeGroup.Videos),
            ("problems", NoticeGroup.Problems),
        };

        private readonly NoticeList list;
        private readonly RenderQueue queue;
        private readonly SmallPictures<string> pictures;
        private readonly Action close;
        private readonly RenderingRow rendering;
        private readonly NoticeRows rows;
        private readonly Surface surface;
        private readonly SurfaceGroup surfaces;
        private readonly Backdrop backdrop = new Backdrop();
        private readonly PanelSlide slide = new PanelSlide();
        private NoticeGroup filter;
        private string shown = string.Empty;

        public NoticesPage(NoticeList list, RenderQueue queue,
            SmallPictures<string> pictures, Action openQueue, Action close)
        {
            this.list = list;
            this.queue = queue;
            this.pictures = pictures;
            this.close = close;
            rendering = new RenderingRow(pictures, openQueue);
            rows = new NoticeRows(list, pictures);
            surface = new Surface(Paint);
            surfaces = new SurfaceGroup(surface);
        }

        public bool IsLeaving => slide.IsLeaving;

        private RenderTask? Rendering => filter == NoticeGroup.None
            || filter == NoticeGroup.Videos ? queue.Current : null;

        public void Draw(Stage stage)
        {
            if (slide.IsGone)
            {
                close();
                return;
            }
            float unit = Painter.UnitFor(stage.Size);
            float width = WidthUnits * unit;
            float away = slide.Out();
            surface.Place = Rectangle.Round(new RectangleF(
                stage.Size.Width - width, 0, width, stage.Size.Height));
            ShowNews();
            stage.Fill(new RectangleF(PointF.Empty, stage.Size),
                Color.FromArgb((int)(byte.MaxValue
                    * DimShare * (1 - away)), Color.Black));
            RectangleF now = surface.Place;
            now.X += away * width;
            backdrop.Draw(stage, now, 0f);
            surface.DrawAt(stage, unit, now.Location);
        }

        public void MouseDown(PointF point)
        {
            if (!surfaces.IsOver(point))
            {
                slide.Leave();
                return;
            }
            surfaces.MouseDown(point);
        }

        public void RightDown(PointF point)
        {
            surfaces.RightDown(point);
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
            rows.Scroll(-clicks);
            surface.Change();
        }

        public void KeyDown(Keys key)
        {
            if (key == Keys.Escape)
            {
                slide.Leave();
            }
        }

        public void Closed()
        {
            list.ReadAll();
            surfaces.Dispose();
            backdrop.Dispose();
        }

        private void ShowNews()
        {
            string ages = string.Concat(list.Of(filter).Select(
                notice => NoticeAge.Of(DateTime.Now - notice.Arrived)));
            string percent = Rendering is RenderTask task
                ? TaskWords.Heading(task) + TaskWords.Percent(task)
                : string.Empty;
            string state = list.Changes + "," + pictures.Loaded
                + filter + ages + percent;
            if (state != shown)
            {
                shown = state;
                surface.Change();
            }
        }

        private void Paint(Painter painter)
        {
            RectangleF edge = painter.Place;
            edge.Width = Math.Max(1f, painter.Units(EdgeUnits));
            painter.Fill(edge, Theme.LineHover);
            RectangleF inside = painter.Place;
            inside.Inflate(
                -painter.Units(PadUnits), -painter.Units(PadUnits));
            float gap = painter.Units(GapUnits);
            IReadOnlyList<Notice> notices = list.Of(filter);
            float top = PaintHead(painter, inside, notices.Count > 0);
            top = PaintFilters(painter, inside, top + gap) + gap;
            if (Rendering is RenderTask task)
            {
                top = gap + rendering.Paint(painter, new RectangleF(
                    inside.X, top, inside.Width, 0), task);
            }
            else if (notices.Count == 0)
            {
                painter.Text("nothing here", inside, Theme.Muted,
                    StringAlignment.Center);
            }
            rows.Paint(painter, RectangleF.FromLTRB(inside.X,
                top, inside.Right, inside.Bottom), notices);
        }

        private float PaintHead(
            Painter painter, RectangleF inside, bool canClear)
        {
            RectangleF line = inside;
            line.Height = painter.Units(TitleUnits);
            painter.Text("notifications", line, Theme.Text,
                StringAlignment.Center, false, TitleSize);
            float size = painter.Units(Painter.PillUnits);
            painter.Pill("×", new RectangleF(
                inside.Right - size, inside.Y, size, size), slide.Leave);
            if (canClear)
            {
                painter.Pill("clear", new RectangleF(inside.X, inside.Y,
                    painter.PillWidth("clear"), size),
                    () => list.Clear(filter));
            }
            line.Y = line.Bottom;
            line.Height = painter.Units(LineUnits);
            painter.Text(list.Unread == 0
                ? "nothing new" : list.Unread + " new", line,
                Theme.Muted, StringAlignment.Center);
            return line.Bottom;
        }

        private float PaintFilters(
            Painter painter, RectangleF inside, float top)
        {
            float gap = painter.Units(GapUnits / 2);
            float high = painter.Units(Painter.PillUnits);
            float width = Filters.Sum(
                item => painter.PillWidth(item.Name) + gap) - gap;
            float left = inside.X + ((inside.Width - width) / 2);
            foreach ((string name, NoticeGroup group) in Filters)
            {
                RectangleF pill = new RectangleF(
                    left, top, painter.PillWidth(name), high);
                painter.Pill(name, pill, () => Show(group),
                    group == filter ? PillKind.Picked : PillKind.Plain);
                left = pill.Right + gap;
            }
            return top + high;
        }

        private void Show(NoticeGroup group)
        {
            filter = group;
            rows.ShowFirst();
        }
    }
}
