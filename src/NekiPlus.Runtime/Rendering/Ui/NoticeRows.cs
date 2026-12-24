using System;
using System.Collections.Generic;
using System.Drawing;
using NekiPlus.Runtime.Notices;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // The panel's list: every notice, new or read.
    public sealed class NoticeRows
    {
        public const float PictureWidthUnits = 42f;
        public const float PictureHeightUnits = 27f;

        private const float RowUnits = 40f;
        private const float RowGapUnits = 5f;
        private const float RoundUnits = 11f;
        private const float PadUnits = 9f;
        private const float DotUnits = 5f;
        private const float EndUnits = 28f;
        private const float LineUnits = 13f;
        private const float DetailUnits = 8.5f;
        private const float TitleUnits = 10f;
        private const float BarUnits = 2f;
        private const float PictureRoundUnits = 5f;

        private readonly NoticeList list;
        private readonly SmallPictures<string> pictures;
        private readonly RowScroll scroll =
            new RowScroll(RowUnits, RowGapUnits);

        public NoticeRows(
            NoticeList list, SmallPictures<string> pictures)
        {
            this.list = list;
            this.pictures = pictures;
        }

        public void Scroll(int rows)
        {
            scroll.Scroll(rows);
        }

        public void ShowFirst()
        {
            scroll.ShowFirst();
        }

        public void Paint(Painter painter, RectangleF room,
            IReadOnlyList<Notice> notices)
        {
            scroll.Paint(painter, room, notices,
                (row, notice) => PaintRow(painter, row, notice));
        }

        public static void PaintPicture(
            Painter painter, RectangleF place, Bitmap? picture)
        {
            if (picture == null)
            {
                painter.Box(place, Theme.Groove,
                    Color.Transparent, PictureRoundUnits);
                return;
            }
            painter.BoxPicture(place, picture, PictureRoundUnits);
        }

        private void PaintRow(
            Painter painter, RectangleF row, Notice notice)
        {
            NoticeWords words = notice.Words;
            float pad = painter.Units(PadUnits);
            float end = painter.Units(EndUnits);
            float line = painter.Units(LineUnits);
            RectangleF side = new RectangleF(row.Right - pad - end,
                row.Y + ((row.Height - (line * 2)) / 2), end, line);
            RectangleF cross = new RectangleF(
                side.Right - line, side.Y, line, line);
            Action remove = () => list.Remove(notice);
            painter.Press(row, _ => list.Press(notice), null, remove);
            painter.Press(cross, _ => remove(), null, remove);
            bool isHot = painter.IsHot(row) || painter.IsHot(cross);
            painter.Box(row, isHot ? Theme.GlassHover : Theme.Glass,
                notice.IsUnread ? NoticeColours.Edge(words.Tone)
                    : Theme.Line, RoundUnits);
            if (isHot)
            {
                painter.Text("×", cross, painter.IsHot(cross)
                    ? Theme.Text : Theme.Muted, StringAlignment.Center);
            }
            float left = PaintMark(painter, row, words);
            PaintWords(painter, RectangleF.FromLTRB(
                left, side.Y, side.X, side.Bottom + line), words);
            side.Y += line;
            painter.Text(NoticeAge.Of(DateTime.Now - notice.Arrived),
                side, Theme.Muted, StringAlignment.Far, false, DetailUnits);
            if (words.Share is double share)
            {
                float bar = painter.Units(BarUnits);
                painter.ThinBar(new RectangleF(left,
                    row.Bottom - (bar * 2), side.Right - left, bar), share);
            }
        }

        // Gives back where the words start.
        private float PaintMark(
            Painter painter, RectangleF row, NoticeWords words)
        {
            float pad = painter.Units(PadUnits);
            if (words.PicturePath.Length == 0)
            {
                float dot = painter.Units(DotUnits);
                painter.Dot(new RectangleF(row.X + pad,
                    row.Y + ((row.Height - dot) / 2), dot, dot),
                    NoticeColours.Of(words.Tone));
                return row.X + (pad * 2) + dot;
            }
            float high = painter.Units(PictureHeightUnits);
            float inset = (row.Height - high) / 2;
            RectangleF place = new RectangleF(row.X + inset,
                row.Y + inset, painter.Units(PictureWidthUnits), high);
            PaintPicture(painter, place, pictures.Of(words.PicturePath));
            return place.Right + pad;
        }

        private static void PaintWords(
            Painter painter, RectangleF room, NoticeWords words)
        {
            RectangleF line = room;
            line.Height /= 2;
            if (words.Detail.Length == 0)
            {
                line.Y += line.Height / 2;
            }
            float does = words.Does.Length == 0 ? 0
                : painter.WidthOf(words.Does, false, DetailUnits)
                    + painter.Units(1f);
            painter.Text(words.Does, new RectangleF(
                line.Right - does, line.Y, does, line.Height),
                Theme.Accent, StringAlignment.Far, false, DetailUnits);
            painter.Text(words.Title, new RectangleF(line.X, line.Y,
                line.Width - does, line.Height), Theme.Text,
                StringAlignment.Near, false, TitleUnits);
            line.Y = line.Bottom;
            painter.Text(words.Detail, line, Theme.Muted,
                StringAlignment.Near, false, DetailUnits);
        }
    }
}
