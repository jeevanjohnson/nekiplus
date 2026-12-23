using System;

namespace NekiPlus.Runtime.Rendering.Gl
{
    // neki remembers what it last bound and skips repeat calls, so every
    // value changed here has to go back exactly as it was.
    public sealed class GlState : IDisposable
    {
        private static readonly int[] Switches =
        {
            GlConstants.Blend,
            GlConstants.DepthTest,
            GlConstants.ScissorTest,
            GlConstants.CullFace,
        };

        private readonly bool[] on = new bool[Switches.Length];
        private readonly int[] viewport = new int[4];
        private readonly int framebuffer;
        private readonly int program;
        private readonly int activeTexture;
        private readonly int texture;
        private readonly int buffer;
        private readonly int[] blend;

        public GlState()
        {
            for (int index = 0; index < Switches.Length; index++)
            {
                on[index] = GlCalls.IsEnabled(Switches[index]) != 0;
            }
            GlCalls.GetNumbers(GlConstants.ViewportBox, viewport);
            framebuffer = GlCalls.Get(GlConstants.FramebufferBinding);
            program = GlCalls.Get(GlConstants.CurrentProgram);
            activeTexture = GlCalls.Get(GlConstants.ActiveTexture);
            GlCalls.ActiveTexture(GlConstants.Texture0);
            texture = GlCalls.Get(GlConstants.TextureBinding);
            buffer = GlCalls.Get(GlConstants.ArrayBufferBinding);
            blend = new[]
            {
                GlCalls.Get(GlConstants.BlendSourceRgb),
                GlCalls.Get(GlConstants.BlendTargetRgb),
                GlCalls.Get(GlConstants.BlendSourceAlpha),
                GlCalls.Get(GlConstants.BlendTargetAlpha),
            };
        }

        public System.Drawing.Size Size =>
            new System.Drawing.Size(viewport[2], viewport[3]);

        public static System.Drawing.Size ScreenSize()
        {
            int[] box = new int[4];
            GlCalls.GetNumbers(GlConstants.ViewportBox, box);
            return new System.Drawing.Size(box[2], box[3]);
        }

        public void Dispose()
        {
            GlCalls.BlendParts(blend[0], blend[1], blend[2], blend[3]);
            GlCalls.BindBuffer(GlConstants.ArrayBuffer, buffer);
            GlCalls.BindTexture(GlConstants.Texture2D, texture);
            GlCalls.ActiveTexture(activeTexture);
            GlCalls.UseProgram(program);
            GlCalls.BindFramebuffer(GlConstants.Framebuffer, framebuffer);
            GlCalls.Viewport(
                viewport[0], viewport[1], viewport[2], viewport[3]);
            for (int index = 0; index < Switches.Length; index++)
            {
                Set(Switches[index], on[index]);
            }
        }

        private static void Set(int name, bool enabled)
        {
            if (enabled)
            {
                GlCalls.Enable(name);
            }
            else
            {
                GlCalls.Disable(name);
            }
        }
    }
}
