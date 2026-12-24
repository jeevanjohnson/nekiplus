using System;
using System.Drawing;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // The video that renders now, above the notices in their panel.
    public sealed class RenderingRow
    {
        private const float PadUnits = 6.5f;
        private const float LineUnits = 13f;
        private const float BarUnits = 15f;
        private const float RoundUnits = 11f;
        private const float DetailUnits = 8.5f;
        private const float TitleUnits = 10f;

        private readonly SmallPictures<string> pictures;
        private readonly Action openQueue;

        public RenderingRow(
            SmallPictures<string> pictures, Action openQueue)
        {
            this.pictures = pictures;
            this.openQueue = openQueue;
        }

        // Gives back where it ends.
        public float Paint(
            Painter painter, RectangleF row, RenderTask task)
        {
            float pad = painter.Units(PadUnits);
            RectangleF picture = new RectangleF(
                row.X + pad, row.Y + pad,
                painter.Units(NoticeRows.PictureWidthUnits),
                painter.Units(NoticeRows.PictureHeightUnits));
            RectangleF bar = new RectangleF(picture.X,
                picture.Bottom + pad, row.Width - (pad * 2),
                painter.Units(BarUnits));
            row.Height = bar.Bottom + pad - row.Y;
            painter.Press(row, _ => openQueue());
            painter.Box(row, painter.IsHot(row)
                ? Theme.GlassHover : Theme.Glass, Theme.Line, RoundUnits);
            NoticeRows.PaintPicture(painter, picture,
                pictures.Of(task.Ticket.PicturePath));
            RectangleF words = RectangleF.FromLTRB(
                picture.Right + pad, picture.Y,
                row.Right - pad, picture.Y + painter.Units(LineUnits));
            painter.Text(TaskWords.Heading(task), words, Theme.Text,
                StringAlignment.Near, false, TitleUnits);
            words.Y = words.Bottom;
            painter.Text(task.Ticket.ShortTitle, words, Theme.Muted,
                StringAlignment.Near, false, DetailUnits);
            PaintBar(painter, bar, task);
            return row.Bottom;
        }

        private static void PaintBar(
            Painter painter, RectangleF bar, RenderTask task)
        {
            RectangleF done = bar;
            done.Width *= (float)task.Share;
            painter.Within(done, () => painter.Box(
                bar, Theme.ProgressFill, Color.Transparent, 99f));
            painter.Box(bar, Color.Transparent, Theme.LineHover, 99f);
            painter.Text(TaskWords.Percent(task), bar, Theme.Text,
                StringAlignment.Center);
        }
    }
}
