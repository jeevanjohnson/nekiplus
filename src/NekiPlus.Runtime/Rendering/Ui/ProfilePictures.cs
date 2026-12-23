using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Players' osu! pictures. Each is fetched once, the first time it is
    // asked for, and kept until neki closes.
    public sealed class ProfilePictures
    {
        private const int Size = 72;

        private readonly Func<long, byte[]> download;
        private readonly object gate = new object();
        private readonly HashSet<long> asked = new HashSet<long>();
        private readonly HashSet<long> failed = new HashSet<long>();
        private readonly Dictionary<long, Bitmap> pictures =
            new Dictionary<long, Bitmap>();

        public ProfilePictures(Func<long, byte[]> download)
        {
            this.download = download;
        }

        public int Loaded
        {
            get
            {
                lock (gate)
                {
                    return pictures.Count;
                }
            }
        }

        // Nothing until the picture has arrived.
        public Bitmap? Of(long player)
        {
            lock (gate)
            {
                if (pictures.TryGetValue(player, out Bitmap picture))
                {
                    return picture;
                }
                if (asked.Add(player))
                {
                    ThreadPool.QueueUserWorkItem(_ => Fetch(player));
                }
                return null;
            }
        }

        public void RetryFailed()
        {
            lock (gate)
            {
                asked.ExceptWith(failed);
                failed.Clear();
            }
        }

        // Whatever goes wrong here, the friend just keeps their letter.
        private void Fetch(long player)
        {
            try
            {
                Bitmap picture = Read(download(player));
                lock (gate)
                {
                    pictures[player] = picture;
                }
            }
            catch (Exception)
            {
                lock (gate)
                {
                    failed.Add(player);
                }
            }
        }

        private static Bitmap Read(byte[] file)
        {
            using MemoryStream stream = new MemoryStream(file);
            using Image original = Image.FromStream(stream);
            Bitmap small = new Bitmap(
                Size, Size, PixelFormat.Format32bppPArgb);
            using Graphics graphics = Graphics.FromImage(small);
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.DrawImage(original, Cover(original.Size));
            return small;
        }

        // Fills the square and lets the longer side stick out.
        private static RectangleF Cover(Size original)
        {
            float scale = (float)Size
                / Math.Min(original.Width, original.Height);
            float width = original.Width * scale;
            float height = original.Height * scale;
            return new RectangleF(
                (Size - width) / 2, (Size - height) / 2, width, height);
        }
    }
}
