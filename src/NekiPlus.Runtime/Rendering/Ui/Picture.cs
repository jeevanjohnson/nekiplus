using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using NekiPlus.Runtime.Rendering.Gl;
using NekiPlus.Runtime.Rendering.Video;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class Picture : IDisposable
    {
        private const int ColourBytes = 4;

        private int texture;
        private int shownNumber;
        private byte[] pixels = new byte[0];

        public int Width { get; private set; }

        public int Height { get; private set; }

        // Shared pictures start with their lowest row.
        public bool IsUpsideDown { get; private set; }

        public bool IsEmpty => texture == 0;

        public void Take(Bitmap bitmap)
        {
            IsUpsideDown = false;
            BitmapData data = bitmap.LockBits(
                new Rectangle(Point.Empty, bitmap.Size),
                ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            Upload(data.Scan0, bitmap.Width, bitmap.Height);
            bitmap.UnlockBits(data);
        }

        public void Take(PictureShare share)
        {
            if (share.Number == shownNumber)
            {
                return;
            }
            shownNumber = share.Number;
            IsUpsideDown = true;
            int size = share.Width * share.Height * ColourBytes;
            if (pixels.Length != size)
            {
                pixels = new byte[size];
            }
            share.ReadInto(pixels);
            Upload(pixels, share.Width, share.Height);
        }

        public void Take(byte[] rows, int width, int height)
        {
            IsUpsideDown = false;
            Upload(rows, width, height);
        }

        public void Bind()
        {
            GlCalls.BindTexture(GlConstants.Texture2D, texture);
        }

        public void Dispose()
        {
            if (texture != 0)
            {
                GlCalls.DeleteTextures(1, new[] { texture });
                texture = 0;
            }
        }

        private void Upload(byte[] rows, int width, int height)
        {
            GCHandle pinned = GCHandle.Alloc(rows, GCHandleType.Pinned);
            Upload(pinned.AddrOfPinnedObject(), width, height);
            pinned.Free();
        }

        private void Upload(IntPtr data, int width, int height)
        {
            bool isNew = texture == 0;
            if (isNew)
            {
                texture = GlCalls.NewTexture();
            }
            Bind();
            GlCalls.PixelStore(GlConstants.UnpackAlignment, ColourBytes);
            if (isNew || width != Width || height != Height)
            {
                Width = width;
                Height = height;
                GlCalls.TextureImage(GlConstants.Texture2D, 0,
                    GlConstants.Rgba, width, height, 0, GlConstants.Rgba,
                    GlConstants.UnsignedByte, data);
                GlTarget.Smooth();
                return;
            }
            GlCalls.TexturePart(GlConstants.Texture2D, 0, 0, 0,
                width, height, GlConstants.Rgba,
                GlConstants.UnsignedByte, data);
        }
    }
}
