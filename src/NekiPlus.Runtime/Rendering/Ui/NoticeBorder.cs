using System;
using System.Collections.Generic;
using System.Drawing;
using NekiPlus.Runtime.Notices;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // A border that comes out from behind the player's card, or stands on
    // song select's bottom bar above it: a thin edge when nothing is new, a
    // strip with the number, or a few lines.
    public sealed class NoticeBorder : INoticeCorner
    {
        private const float EdgeUnits = 4.5f;

        // neki's card picture is clear at its sides.
        private const float CardEdgeShare = 0.009f;
        private const int ClosedAlpha = 158;
        private const int OpenAlpha = 240;
        private const int FaintAlpha = 66;
        private const int EdgeAlpha = 115;
        private static readonly PointF Nowhere = new PointF(-1, -1);

        private readonly NoticeList list;
        private readonly NoticeScreen screen;
        private readonly NoticeLines lines;
        private readonly Surface surface;
        private readonly SurfaceGroup surfaces;
        private readonly Glide height = new Glide(0f);
        private readonly Glide light = new Glide(1f);
        private IReadOnlyList<Notice> seen = new Notice[0];
        private NoticeWork? work;
        private PointF mouse;
        private bool isAbove;
        private bool isOpen;
        private string shown = string.Empty;

        public NoticeBorder(NoticeList list, NoticeScreen screen,
            NoticeLines lines)
        {
            this.list = list;
            this.screen = screen;
            this.lines = lines;
            surface = new Surface(Paint);
            surfaces = new SurfaceGroup(surface);
        }

        public RectangleF Area => surface.Place;

        private bool IsIdle => list.Unread == 0 && work == null;

        private bool IsUnderMouse => surfaces.IsOver(mouse);

        public bool IsOver(PointF point)
        {
            return surfaces.IsOver(point);
        }

        public bool OpensStack(PointF point)
        {
            return IsOver(point);
        }

        public void Draw(Stage stage, NoticeWork? now, bool isHeld)
        {
            Draw(stage, now, isHeld, isHeld ? 1f : screen.Light());
        }

        // The window has the mouse, so the border must not light up. It also
        // stays when the menu fades away.
        public void DrawBehindWindow(Stage stage, NoticeWork? now)
        {
            MouseMove(Nowhere);
            Draw(stage, now, isHeld: false, goalLight: 1f);
        }

        private void Draw(Stage stage, NoticeWork? now,
            bool isHeld, float goalLight)
        {
            work = now;
            isAbove = !screen.IsMenu;
            seen = list.InView(isHeld);
            isOpen = seen.Count > 0
                && (isHeld || list.HasRaised);
            float unit = Painter.UnitFor(stage.Size);
            Place(screen.Card(), unit, stage.Size.Height);
            string state = list.Changes + work?.Text + isOpen
                + IsUnderMouse + isAbove + seen.Count;
            if (state != shown)
            {
                shown = state;
                surface.Change();
            }
            surface.DrawAt(stage, unit, surface.Place.Location,
                light.To(goalLight));
        }

        public void MouseMove(PointF point)
        {
            mouse = point;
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

        private void Place(
            RectangleF card, float unit, float screenHeight)
        {
            float strip = IsIdle && !IsUnderMouse
                ? EdgeUnits : NoticeLines.StripUnits;
            float goal = strip
                + (isOpen ? NoticeLines.HeightUnits(seen) : 0);
            float now = (float)Math.Round(height.To(goal) * unit);
            card.Inflate(-card.Width * CardEdgeShare, 0);
            float top = isAbove
                ? NoticeScreen.BarTop(screenHeight) - now : card.Bottom;
            surface.Place = Rectangle.Round(new RectangleF(
                card.X, top, card.Width, now));
        }

        // The round corners on the card's side are outside the picture, so
        // the border seems to go on behind the card.
        private void Paint(Painter painter)
        {
            float round = painter.Units(NoticeLines.RoundUnits);
            RectangleF place = painter.Place;
            RectangleF body = new RectangleF(place.X,
                isAbove ? place.Y : place.Y - round,
                place.Width, place.Height + round);
            bool isBright = isOpen || IsUnderMouse;
            painter.Box(body, Color.FromArgb(
                    isBright ? OpenAlpha : ClosedAlpha, Theme.Card),
                IsIdle ? Color.FromArgb(FaintAlpha, Color.White)
                    : Color.FromArgb(EdgeAlpha, Theme.Accent),
                NoticeLines.RoundUnits);
            float high = Math.Min(
                place.Height, painter.Units(NoticeLines.StripUnits));
            RectangleF strip = new RectangleF(place.X,
                isAbove ? place.Y : place.Bottom - high,
                place.Width, high);
            PaintLines(painter, body, strip);
            lines.PaintStrip(painter, body, strip, StripWords(),
                isOpen, work);
        }

        private void PaintLines(
            Painter painter, RectangleF body, RectangleF strip)
        {
            RectangleF place = painter.Place;
            RectangleF room = place;
            room.Height = painter.Units(NoticeLines.HeightUnits(seen));
            room.Y = isAbove ? strip.Bottom : strip.Y - room.Height;
            RectangleF free = isAbove
                ? RectangleF.FromLTRB(
                    place.X, strip.Bottom, place.Right, place.Bottom)
                : RectangleF.FromLTRB(
                    place.X, place.Y, place.Right, strip.Y);
            painter.Within(free, () =>
                lines.Paint(painter, body, room, seen, isAbove));
        }

        private string StripWords()
        {
            if (work != null)
            {
                return work.Text;
            }
            if (IsIdle && IsUnderMouse)
            {
                return "nothing new";
            }
            return isOpen ? "see all" : string.Empty;
        }
    }
}
