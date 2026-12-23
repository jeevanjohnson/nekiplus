using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using NekiPlus.Runtime.Rendering.Gl;
using NekiPlus.Runtime.Rendering.Ui;

namespace ScreenCheck
{
    // Draws neki+ pages on the graphics card without showing a window.
    public sealed class HiddenScreen
    {
        private const int ColourBits = 32;
        // What the game shows behind neki+.
        private static readonly Color GameColour = Color.FromArgb(40, 60, 90);

        private const uint DrawToWindowWithOpenGl = 0x25;

        private readonly Form window = new Form();
        private readonly GlTarget target;
        private readonly Stage stage;
        private readonly FinishCall finish;

        public HiddenScreen(Size size)
        {
            Size = size;
            IntPtr device = GetDC(window.Handle);
            PixelFormatChoice choice = new PixelFormatChoice
            {
                Size = (ushort)Marshal.SizeOf(typeof(PixelFormatChoice)),
                Version = 1,
                Flags = DrawToWindowWithOpenGl,
                ColourBits = ColourBits,
            };
            SetPixelFormat(device, ChoosePixelFormat(device, ref choice), ref choice);
            wglMakeCurrent(device, wglCreateContext(device));
            finish = GlLibrary.Load<FinishCall>("glFinish");
            target = new GlTarget(size.Width, size.Height, GlConstants.Rgba8, false);
            stage = new Stage();
        }

        private delegate void FinishCall();

        public Size Size { get; }

        public void Draw(Action<Stage> draw)
        {
            target.Fill();
            stage.Draw(Size, current =>
            {
                current.Fill(new RectangleF(PointF.Empty, Size), GameColour);
                draw(current);
            });
        }

        public void Finish()
        {
            finish();
        }

        public byte[] Read()
        {
            byte[] pixels = new byte[Size.Width * Size.Height * 4];
            GCHandle pinned = GCHandle.Alloc(pixels, GCHandleType.Pinned);
            target.Bind();
            GlCalls.BindBuffer(GlConstants.PixelPackBuffer, 0);
            GlCalls.ReadPixels(0, 0, Size.Width, Size.Height, GlConstants.Bgra,
                GlConstants.UnsignedByte, pinned.AddrOfPinnedObject());
            pinned.Free();
            return pixels;
        }

        public void Save(string path)
        {
            GCHandle pinned = GCHandle.Alloc(Read(), GCHandleType.Pinned);
            using (Bitmap picture = new Bitmap(Size.Width, Size.Height, Size.Width * 4,
                PixelFormat.Format32bppRgb, pinned.AddrOfPinnedObject()))
            {
                picture.RotateFlip(RotateFlipType.RotateNoneFlipY);
                picture.Save(path, ImageFormat.Png);
            }
            pinned.Free();
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr window);

        [DllImport("gdi32.dll")]
        private static extern int ChoosePixelFormat(IntPtr device, ref PixelFormatChoice choice);

        [DllImport("gdi32.dll")]
        private static extern bool SetPixelFormat(
            IntPtr device, int format, ref PixelFormatChoice choice);

        [DllImport("opengl32.dll")]
        private static extern IntPtr wglCreateContext(IntPtr device);

        [DllImport("opengl32.dll")]
        private static extern bool wglMakeCurrent(IntPtr device, IntPtr context);

        [StructLayout(LayoutKind.Sequential, Size = 40)]
        private struct PixelFormatChoice
        {
            public ushort Size;
            public ushort Version;
            public uint Flags;
            public byte PixelType;
            public byte ColourBits;
        }
    }
}
