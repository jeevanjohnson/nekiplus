using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Pictures made small enough for a list. Each is read once, the first
    // time it is asked for, and kept until neki closes.
    public class SmallPictures<T>
        where T : notnull
    {
        private readonly Func<T, byte[]> read;
        private readonly Size size;
        private readonly object gate = new object();
        private readonly HashSet<T> asked = new HashSet<T>();
        private readonly HashSet<T> failed = new HashSet<T>();
        private readonly Dictionary<T, Bitmap> pictures =
            new Dictionary<T, Bitmap>();

        public SmallPictures(Func<T, byte[]> read, Size size)
        {
            this.read = read;
            this.size = size;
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
        public Bitmap? Of(T key)
        {
            lock (gate)
            {
                if (pictures.TryGetValue(key, out Bitmap picture))
                {
                    return picture;
                }
                if (asked.Add(key))
                {
                    ThreadPool.QueueUserWorkItem(_ => Fetch(key));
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

        // Whatever goes wrong here, the list just shows no picture.
        private void Fetch(T key)
        {
            try
            {
                Bitmap picture = Shrink(read(key));
                lock (gate)
                {
                    pictures[key] = picture;
                }
            }
            catch (Exception)
            {
                lock (gate)
                {
                    failed.Add(key);
                }
            }
        }

        private Bitmap Shrink(byte[] file)
        {
            using MemoryStream stream = new MemoryStream(file);
            using Image original = Image.FromStream(stream);
            Bitmap small = new Bitmap(size.Width, size.Height,
                PixelFormat.Format32bppPArgb);
            using Graphics graphics = Graphics.FromImage(small);
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.DrawImage(original, Cover(original.Size));
            return small;
        }

        // Fills the place and lets the longer side stick out.
        private RectangleF Cover(Size original)
        {
            float scale = Math.Max(
                (float)size.Width / original.Width,
                (float)size.Height / original.Height);
            float width = original.Width * scale;
            float height = original.Height * scale;
            return new RectangleF((size.Width - width) / 2,
                (size.Height - height) / 2, width, height);
        }
    }
}
