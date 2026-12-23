using System.Reflection;
using NekiPlus.Runtime.Rendering.Gl;

namespace ScreenCheck
{
    // Swaps the two calls that send pictures to the graphics card for ones
    // that also count.
    public static class UploadCounter
    {
        public static int Count { get; private set; }

        public static void Start()
        {
            GlCalls.Pixels whole = GlCalls.TextureImage;
            GlCalls.SomePixels part = GlCalls.TexturePart;
            Swap(nameof(GlCalls.TextureImage), new GlCalls.Pixels(
                (a, b, c, width, height, d, e, f, data) =>
                {
                    Count++;
                    whole(a, b, c, width, height, d, e, f, data);
                }));
            Swap(nameof(GlCalls.TexturePart), new GlCalls.SomePixels(
                (a, b, c, d, width, height, e, f, data) =>
                {
                    Count++;
                    part(a, b, c, d, width, height, e, f, data);
                }));
        }

        private static void Swap(string name, object call)
        {
            typeof(GlCalls).GetField(name, BindingFlags.Public | BindingFlags.Static)!
                .SetValue(null, call);
        }
    }
}
