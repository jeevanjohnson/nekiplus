using System;
using System.Collections.Generic;
using System.Drawing;
using NekiPlus.Runtime.Notices;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // A bell at the top right for the results, which have no player's card.
    // The mouse on it shows the new notices to its left.
    public sealed class NoticeBell : INoticeCorner
    {
        private const float RightUnits = 10f;
        private const float TopUnits = 12f;
        private const float BellUnits = 22f;
        private const float IconUnits = 11f;
        private const float CountPadUnits = 7f;
        private const float GapUnits = 8f;
        private const float PillUnits = 18f;
        private const float PillWidthUnits = 40f;
        private const float StackUnits = 218f;
        private const float MoveUnits = 10f;
        private const float LeastOpacity = 0.01f;
        private const int StackAlpha = 240;
        private const int EdgeAlpha = 115;

        private readonly NoticeList list;
        private readonly NoticeLines lines;
        private readonly Action open;
        private readonly Action openQueue;
        private readonly Surface bell;
        private readonly Surface pill;
        private readonly Surface stack;
        private readonly SurfaceGroup surfaces;
        private readonly Glide opacity = new Glide(0f);
        private IReadOnlyList<Notice> seen = new Notice[0];
        private NoticeWork? work;
        private bool isOpen;
        private string shown = string.Empty;

        public NoticeBell(NoticeList list, NoticeLines lines,
            Action open, Action openQueue)
        {
            this.list = list;
            this.lines = lines;
            this.open = open;
            this.openQueue = openQueue;
            bell = new Surface(PaintBell);
            pill = new Surface(PaintPill);
            stack = new Surface(PaintStack);
            surfaces = new SurfaceGroup(stack, pill, bell);
        }

        public RectangleF Area => isOpen
            ? RectangleF.Union(bell.Place, stack.Place) : bell.Place;

        public bool IsOver(PointF point)
        {
            return IsIn(bell, point) || IsIn(pill, point)
                || (isOpen && IsIn(stack, point));
        }

        public bool OpensStack(PointF point)
        {
            return IsIn(bell, point);
        }

        public void Draw(Stage stage, NoticeWork? now, bool isHeld)
        {
            work = now;
            isOpen = isHeld;
            if (isHeld)
            {
                seen = list.InView(isHeld: true);
            }
            float unit = Painter.UnitFor(stage.Size);
            Place(stage.Size, unit);
            ShowNews();
            DrawStack(stage, unit);
            DrawPill(stage, unit);
            bell.Draw(stage, unit);
        }

        public void MouseMove(PointF point)
        {
            surfaces.MouseMove(point);
        }

        public void MouseDown(PointF point)
        {
            surfaces.MouseDown(point);
            surfaces.MouseUp();
        }

        public void RightDown(PointF point)
        {
            surfaces.RightDown(point);
        }

        private void ShowNews()
        {
            string state = list.Changes + work?.Text + seen.Count;
            if (state != shown)
            {
                shown = state;
                bell.Change();
                pill.Change();
                stack.Change();
            }
        }

        private void DrawStack(Stage stage, float unit)
        {
            float light = opacity.To(isOpen ? 1f : 0f);
            if (light > LeastOpacity)
            {
                PointF corner = stack.Place.Location;
                corner.X += MoveUnits * unit * (1 - light);
                stack.DrawAt(stage, unit, corner, light);
            }
        }

        private void DrawPill(Stage stage, float unit)
        {
            if (work != null)
            {
                stage.Fill(pill.Place, Theme.Card, pill.Place.Height / 2f);
                stage.Progress(pill.Place, work.Share, unit);
                pill.Draw(stage, unit);
            }
        }

        private void Place(Size size, float unit)
        {
            float width = BellUnits + (list.Unread == 0 ? 0
                : CountPadUnits + Surface.WidthOf(Count()));
            float right = size.Width - (RightUnits * unit);
            bell.Place = Rectangle.Round(new RectangleF(
                right - (width * unit), TopUnits * unit,
                width * unit, BellUnits * unit));
            pill.Place = work == null ? Rectangle.Empty
                : Rectangle.Round(new RectangleF(
                    right - (PillWidthUnits * unit),
                    bell.Place.Bottom + (GapUnits * unit),
                    PillWidthUnits * unit, PillUnits * unit));
            float high = NoticeLines.HeightUnits(seen)
                + NoticeLines.StripUnits;
            stack.Place = Rectangle.Round(new RectangleF(
                bell.Place.X - ((GapUnits + StackUnits) * unit),
                bell.Place.Y, StackUnits * unit, high * unit));
        }

        private void PaintBell(Painter painter)
        {
            RectangleF place = painter.Place;
            bool isNew = list.Unread > 0;
            bool isHot = painter.IsHot(place);
            Color ink = isNew || isHot ? Theme.AccentHover : Theme.SoftText;
            painter.Box(place, Theme.Card, isNew
                ? Theme.AccentLineHover : Theme.LineHover, 99f);
            painter.Box(place, isHot ? Theme.GlassHover : Theme.Glass,
                Color.Transparent, 99f);
            float size = painter.Units(IconUnits);
            float side = (painter.Units(BellUnits) - size) / 2;
            BellIcon.Paint(painter, new RectangleF(place.X + side,
                place.Y + side, size, size), ink);
            painter.Press(place, _ => open());
            place.Width -= painter.Units(CountPadUnits);
            painter.Text(Count(), place, ink, StringAlignment.Far, true);
        }

        private void PaintPill(Painter painter)
        {
            painter.Box(painter.Place, Color.Transparent,
                Theme.LineHover, 99f);
            painter.Text(work!.Percent, painter.Place, Theme.Text,
                StringAlignment.Center);
            painter.Press(painter.Place, _ => openQueue());
        }

        private void PaintStack(Painter painter)
        {
            RectangleF body = painter.Place;
            painter.Box(body, Color.FromArgb(StackAlpha, Theme.Card),
                Color.FromArgb(EdgeAlpha, Theme.Accent),
                NoticeLines.RoundUnits);
            lines.Paint(painter, body, body, seen, ruleOnTop: false);
            float strip = painter.Units(NoticeLines.StripUnits);
            lines.PaintStrip(painter, body, new RectangleF(body.X,
                body.Bottom - strip, body.Width, strip),
                "see all", offersReadAll: true);
        }

        private string Count()
        {
            return list.Unread == 0
                ? string.Empty : list.Unread.ToString();
        }

        private static bool IsIn(Surface surface, PointF point)
        {
            return surface.Place.Contains(Point.Round(point));
        }
    }
}
