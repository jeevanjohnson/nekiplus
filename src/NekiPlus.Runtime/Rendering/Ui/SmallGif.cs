using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using NekiPlus.Runtime.Pictures;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // A gif in the size neki shows. The frames are kept as jpgs: all of them
    // as plain pixels can be more than a 32-bit program has room for.
    public sealed class SmallGif
    {
        public const int Side = 256;

        private const int DelaysProperty = 0x5100;
        private const long Quality = 95;

        private readonly List<byte[]> frames;

        private SmallGif(List<byte[]> frames, GifTimes times)
        {
            this.frames = frames;
            Times = times;
        }

        public GifTimes Times { get; }

        public bool Moves => frames.Count > 1;

        // Big gifs take a while, so each frame asks if it is still wanted.
        public static SmallGif? Read(byte[] file, Func<bool> goesOn)
        {
            using MemoryStream stream = new MemoryStream(file);
            using Image gif = Image.FromStream(stream);
            int count = gif.GetFrameCount(FrameDimension.Time);
            List<byte[]> frames = new List<byte[]>();
            using Bitmap small = new Bitmap(
                Side, Side, PixelFormat.Format24bppRgb);
            for (int frame = 0; frame < count; frame++)
            {
                if (!goesOn())
                {
                    return null;
                }
                gif.SelectActiveFrame(FrameDimension.Time, frame);
                DrawLikeNeki(gif, small);
                frames.Add(Jpg(small));
            }
            return new SmallGif(frames, new GifTimes(Delays(gif, count)));
        }

        public Bitmap Frame(int number)
        {
            using MemoryStream stream = new MemoryStream(frames[number]);
            using Image jpg = Image.FromStream(stream);
            return new Bitmap(jpg);
        }

        // The middle square on black, as in the still picture neki makes.
        private static void DrawLikeNeki(Image gif, Bitmap small)
        {
            int side = Math.Min(gif.Width, gif.Height);
            RectangleF middle = new RectangleF((gif.Width - side) / 2f,
                (gif.Height - side) / 2f, side, side);
            using Graphics graphics = Graphics.FromImage(small);
            graphics.Clear(Color.Black);
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.CompositingQuality = CompositingQuality.HighQuality;
            graphics.DrawImage(gif, new RectangleF(0, 0, Side, Side),
                middle, GraphicsUnit.Pixel);
        }

        private static byte[] Jpg(Bitmap picture)
        {
            ImageCodecInfo jpg = ImageCodecInfo.GetImageEncoders()
                .First(codec => codec.FormatID == ImageFormat.Jpeg.Guid);
            using EncoderParameters settings = new EncoderParameters(1);
            settings.Param[0] = new EncoderParameter(
                System.Drawing.Imaging.Encoder.Quality, Quality);
            using MemoryStream stream = new MemoryStream();
            picture.Save(stream, jpg, settings);
            return stream.ToArray();
        }

        // Frames without a time get 0, which counts as the usual speed.
        private static int[] Delays(Image gif, int count)
        {
            int[] delays = new int[count];
            if (gif.PropertyIdList.Contains(DelaysProperty))
            {
                byte[] stored = gif.GetPropertyItem(DelaysProperty).Value;
                Buffer.BlockCopy(stored, 0, delays, 0,
                    Math.Min(stored.Length, Buffer.ByteLength(delays)));
            }
            return delays;
        }
    }
}
