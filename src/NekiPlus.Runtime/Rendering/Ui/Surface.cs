using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class Surface : IDisposable
    {
        private readonly Action<Painter> paint;
        private readonly Picture picture = new Picture();
        private readonly List<HitArea> areas = new List<HitArea>();
        private HitArea? hot;
        private bool isDirty = true;
        private Rectangle place;

        public Surface(Action<Painter> paint)
        {
            this.paint = paint;
        }

        public Rectangle Place
        {
            get => place;
            set
            {
                isDirty |= place != value;
                place = value;
            }
        }

        public void Change()
        {
            isDirty = true;
        }

        public HitArea? At(PointF point)
        {
            return areas.LastOrDefault(area => area.Place.Contains(point));
        }

        public void Hover(PointF point)
        {
            HitArea? next = At(point);
            if (next?.Place != hot?.Place)
            {
                hot = next;
                isDirty = true;
            }
        }

        public void Draw(Stage stage, float unit)
        {
            DrawAt(stage, unit, place.Location);
        }

        // Moves the finished picture without painting it again.
        public void DrawAt(Stage stage, float unit, PointF corner,
            float opacity = 1f)
        {
            if (place.Width <= 0 || place.Height <= 0)
            {
                return;
            }
            if (isDirty)
            {
                isDirty = false;
                Paint(unit);
            }
            stage.ShowFaded(picture,
                new RectangleF(corner, place.Size), opacity);
        }

        public void Dispose()
        {
            picture.Dispose();
        }

        // In units, to choose a place before anything is painted.
        public static float WidthOf(string text)
        {
            using Bitmap room = new Bitmap(1, 1);
            using Graphics graphics = Graphics.FromImage(room);
            return new Painter(graphics, RectangleF.Empty, 1f,
                new List<HitArea>(), null).WidthOf(text);
        }

        private void Paint(float unit)
        {
            using Bitmap bitmap = new Bitmap(place.Width, place.Height,
                PixelFormat.Format32bppPArgb);
            using Graphics graphics = Graphics.FromImage(bitmap);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
            graphics.TranslateTransform(-place.X, -place.Y);
            areas.Clear();
            paint(new Painter(graphics, place, unit, areas, hot?.Place));
            picture.Take(bitmap);
        }
    }
}
