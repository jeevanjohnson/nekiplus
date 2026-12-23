using System;
using System.Drawing;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public static class WaveIcons
    {
        public static void PlayOrPause(
            Painter painter, RectangleF place, bool isPaused)
        {
            RectangleF icon = Inside(place);
            if (!isPaused)
            {
                float bar = icon.Width * 0.32f;
                painter.Fill(new RectangleF(icon.X, icon.Y,
                    bar, icon.Height), Theme.AccentHover);
                painter.Fill(new RectangleF(icon.Right - bar, icon.Y,
                    bar, icon.Height), Theme.AccentHover);
                return;
            }
            float right = icon.Width * 0.12f;
            painter.Shape(Theme.AccentHover,
                new PointF(icon.Left + right, icon.Top),
                new PointF(icon.Right + right,
                    icon.Top + (icon.Height / 2)),
                new PointF(icon.Left + right, icon.Bottom));
        }

        public static void Skip(
            Painter painter, RectangleF place, bool isBack)
        {
            RectangleF icon = Inside(place);
            float bar = Math.Max(1f, icon.Width * 0.18f);
            float flat = isBack ? icon.Right : icon.Left;
            float tip = isBack ? icon.Left : icon.Right;
            painter.Shape(Theme.SoftText,
                new PointF(flat, icon.Top),
                new PointF(tip, icon.Top + (icon.Height / 2)),
                new PointF(flat, icon.Bottom));
            painter.Fill(new RectangleF(
                isBack ? icon.Left : icon.Right - bar,
                icon.Top, bar, icon.Height), Theme.SoftText);
        }

        private static RectangleF Inside(RectangleF place)
        {
            const float share = 0.33f;
            RectangleF icon = place;
            icon.Inflate(-place.Width * share, -place.Height * share);
            return icon;
        }
    }
}
