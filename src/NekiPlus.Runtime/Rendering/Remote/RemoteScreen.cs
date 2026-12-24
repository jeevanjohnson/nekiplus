using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using NekiPlus.Runtime.Rendering.Gl;

namespace NekiPlus.Runtime.Rendering.Remote
{
    // Windows draws nothing for a hidden window, so neki draws into this.
    public sealed class RemoteScreen
    {
        private const int ColourBytes = 4;

        private readonly GameView game;
        private readonly RemoteWindow window;
        private GlTarget? target;

        public RemoteScreen(GameView game, RemoteWindow window)
        {
            this.game = game;
            this.window = window;
        }

        public void StartFrame()
        {
            Size size = window.Size;
            if (target?.Width != size.Width || target.Height != size.Height)
            {
                target = new GlTarget(
                    size.Width, size.Height, GlConstants.Rgba8, true);
                game.BaseFramebuffer = target.Framebuffer;
            }
            target.Bind();
        }

        public Size Save(string path)
        {
            GlTarget drawn = target!;
            byte[] pixels =
                new byte[drawn.Width * drawn.Height * ColourBytes];
            GCHandle held = GCHandle.Alloc(pixels, GCHandleType.Pinned);
            try
            {
                drawn.Bind();
                GlCalls.PixelStore(GlConstants.PackAlignment, 1);
                GlCalls.ReadPixels(
                    0, 0, drawn.Width, drawn.Height, GlConstants.Bgra,
                    GlConstants.UnsignedByte, held.AddrOfPinnedObject());
            }
            finally
            {
                held.Free();
            }
            File.WriteAllBytes(path, pixels);
            return new Size(drawn.Width, drawn.Height);
        }
    }
}
