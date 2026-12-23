using System;
using System.Drawing;
using System.IO;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public static class MapPicture
    {
        private const int MostWidth = 1280;

        public static void LoadInto(Picture picture, string path)
        {
            if (!File.Exists(path))
            {
                return;
            }
            try
            {
                using Image image = Image.FromFile(path);
                float scale = Math.Min(1f, (float)MostWidth / image.Width);
                using Bitmap copy = new Bitmap(image, new Size(
                    (int)(image.Width * scale),
                    (int)(image.Height * scale)));
                picture.Take(copy);
            }
            catch (OutOfMemoryException)
            {
                // GDI+ says this about picture files it cannot read.
            }
        }
    }
}
