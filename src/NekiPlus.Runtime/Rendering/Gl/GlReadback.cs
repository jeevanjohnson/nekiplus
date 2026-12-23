using System;
using System.Runtime.InteropServices;

namespace NekiPlus.Runtime.Rendering.Gl
{
    // The graphics card copies a picture in the background, so each picture
    // is collected a few frames after it was asked for.
    public sealed class GlReadback
    {
        private const int Waiting = 3;

        private readonly int[] buffers = new int[Waiting];
        private readonly int width;
        private readonly int height;
        private readonly int format;
        private readonly int size;
        private int asked;
        private int collected;

        public GlReadback(int width, int height, int format, int pixelBytes)
        {
            this.width = width;
            this.height = height;
            this.format = format;
            size = width * height * pixelBytes;
            for (int index = 0; index < Waiting; index++)
            {
                buffers[index] = GlCalls.NewBuffer();
                BindSlot(index);
                GlCalls.BufferData(
                    GlConstants.PixelPackBuffer, new IntPtr(size),
                    IntPtr.Zero, GlConstants.StreamRead);
            }
            Unbind();
        }

        public int Size => size;

        public bool IsFull => asked - collected == Waiting;

        public bool IsEmpty => asked == collected;

        public void Ask()
        {
            BindSlot(asked % Waiting);
            GlCalls.PixelStore(GlConstants.PackAlignment, 1);
            GlCalls.ReadPixels(
                0, 0, width, height, format,
                GlConstants.UnsignedByte, IntPtr.Zero);
            Unbind();
            asked++;
        }

        public void Collect(byte[] picture)
        {
            BindSlot(collected % Waiting);
            IntPtr pixels = GlDesktop.MapBuffer(
                GlConstants.PixelPackBuffer, GlConstants.ReadOnly);
            if (pixels == IntPtr.Zero)
            {
                throw new InvalidOperationException("no picture came back");
            }
            Marshal.Copy(pixels, picture, 0, size);
            GlDesktop.UnmapBuffer(GlConstants.PixelPackBuffer);
            Unbind();
            collected++;
        }

        private void BindSlot(int index)
        {
            GlCalls.BindBuffer(GlConstants.PixelPackBuffer, buffers[index]);
        }

        private static void Unbind()
        {
            GlCalls.BindBuffer(GlConstants.PixelPackBuffer, 0);
        }
    }
}
