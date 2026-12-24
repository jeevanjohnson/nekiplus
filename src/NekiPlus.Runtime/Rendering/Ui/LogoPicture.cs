using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using NekiPlus.Runtime.Logo;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // The logo as it is stored, and copies of it in other colours.
    public sealed class LogoPicture
    {
        private readonly int size;
        private readonly byte[] stored;
        private readonly byte[] painted;

        public LogoPicture(Bitmap picture)
        {
            size = picture.Width;
            stored = new byte[size * size * LogoPainter.PixelBytes];
            painted = new byte[stored.Length];
            BitmapData data = Lock(picture, ImageLockMode.ReadOnly);
            Marshal.Copy(data.Scan0, stored, 0, stored.Length);
            picture.UnlockBits(data);
        }

        public Bitmap In(LogoColours colours)
        {
            LogoPainter.Paint(stored, painted, size, colours);
            Bitmap picture = new Bitmap(
                size, size, PixelFormat.Format32bppArgb);
            BitmapData data = Lock(picture, ImageLockMode.WriteOnly);
            Marshal.Copy(painted, 0, data.Scan0, painted.Length);
            picture.UnlockBits(data);
            return picture;
        }

        private Rectangle Whole => new Rectangle(0, 0, size, size);

        private BitmapData Lock(Bitmap picture, ImageLockMode mode)
        {
            return picture.LockBits(
                Whole, mode, PixelFormat.Format32bppArgb);
        }
    }
}
