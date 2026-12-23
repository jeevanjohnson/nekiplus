using System;

namespace NekiPlus.Runtime.Rendering.Gl
{
    public sealed class GlTarget
    {
        public GlTarget(int width, int height, int format, bool depth)
        {
            Width = width;
            Height = height;
            Framebuffer = GlCalls.NewFramebuffer();
            Texture = GlCalls.NewTexture();
            Bind();
            GlCalls.BindTexture(GlConstants.Texture2D, Texture);
            Reserve(format);
            Smooth();
            GlCalls.AttachTexture(
                GlConstants.Framebuffer, GlConstants.ColorAttachment,
                GlConstants.Texture2D, Texture, 0);
            if (depth)
            {
                AddDepth();
            }
        }

        public int Width { get; }

        public int Height { get; }

        public int Framebuffer { get; }

        public int Texture { get; }

        public void Bind()
        {
            GlCalls.BindFramebuffer(GlConstants.Framebuffer, Framebuffer);
        }

        public void Fill()
        {
            Bind();
            GlCalls.Viewport(0, 0, Width, Height);
        }

        public static void Smooth()
        {
            Option(GlConstants.MinFilter, GlConstants.Linear);
            Option(GlConstants.MagFilter, GlConstants.Linear);
            Option(GlConstants.WrapS, GlConstants.ClampToEdge);
            Option(GlConstants.WrapT, GlConstants.ClampToEdge);
        }

        private void Reserve(int format)
        {
            int layout = format == GlConstants.R8
                ? GlConstants.Red : GlConstants.Rgba;
            GlCalls.TextureImage(
                GlConstants.Texture2D, 0, format, Width, Height, 0,
                layout, GlConstants.UnsignedByte, IntPtr.Zero);
        }

        private void AddDepth()
        {
            int buffer = GlCalls.NewRenderbuffer();
            GlCalls.BindRenderbuffer(GlConstants.Renderbuffer, buffer);
            GlCalls.RenderbufferSize(
                GlConstants.Renderbuffer, GlConstants.DepthComponent24,
                Width, Height);
            GlCalls.AttachRenderbuffer(
                GlConstants.Framebuffer, GlConstants.DepthAttachment,
                GlConstants.Renderbuffer, buffer);
        }

        private static void Option(int name, int value)
        {
            GlCalls.TextureOption(GlConstants.Texture2D, name, value);
        }
    }
}
