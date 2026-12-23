using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Black with a faint light in the middle, like the launcher's window.
    public sealed class Backdrop : IDisposable
    {
        private const int Width = 320;
        private const int Height = 180;
        private const float Strength = 0.55f;

        private readonly Picture picture = new Picture();

        public void Draw(Stage stage)
        {
            Draw(stage, new RectangleF(PointF.Empty, stage.Size), 0f);
        }

        public void Draw(Stage stage, RectangleF place, float round)
        {
            if (picture.IsEmpty)
            {
                Paint();
            }
            stage.Show(picture, place, round);
        }

        public void Dispose()
        {
            picture.Dispose();
        }

        private void Paint()
        {
            using Bitmap bitmap = new Bitmap(
                Width, Height, PixelFormat.Format32bppPArgb);
            using Graphics graphics = Graphics.FromImage(bitmap);
            graphics.Clear(Theme.Back);
            using GraphicsPath path = new GraphicsPath();
            path.AddEllipse(-Width / 8f, -Height / 8f,
                Width * 1.25f, Height * 1.25f);
            using PathGradientBrush light = new PathGradientBrush(path)
            {
                CenterColor = Color.FromArgb(
                    (int)(byte.MaxValue * Strength), Theme.Glow),
                SurroundColors = new[] { Color.FromArgb(0, Theme.Glow) },
            };
            graphics.FillPath(light, path);
            picture.Take(bitmap);
        }
    }
}
