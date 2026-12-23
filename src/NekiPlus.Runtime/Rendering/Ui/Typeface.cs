using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // The launcher's font, carried inside this library.
    public static class Typeface
    {
        private const string Resource = "Quicksand.ttf";
        private const string UsualName = "Quicksand Medium";
        private const string BoldName = "Quicksand SemiBold";

        private static readonly PrivateFontCollection Collection = Load();
        private static readonly FontFamily Usual = Family(UsualName);
        private static readonly FontFamily Bold = Family(BoldName);
        private static readonly Dictionary<(float, bool), Font> Fonts =
            new Dictionary<(float, bool), Font>();

        public static Font Of(float pixels, bool isBold)
        {
            if (!Fonts.TryGetValue((pixels, isBold), out Font font))
            {
                font = new Font(isBold ? Bold : Usual, pixels,
                    FontStyle.Regular, GraphicsUnit.Pixel);
                Fonts[(pixels, isBold)] = font;
            }
            return font;
        }

        private static FontFamily Family(string name)
        {
            return Collection.Families.Single(
                family => family.Name == name);
        }

        // Windows reads the font from this memory for as long as it is used,
        // so it is never freed.
        private static PrivateFontCollection Load()
        {
            using Stream stream = typeof(Typeface).Assembly
                .GetManifestResourceStream(Resource)!;
            using MemoryStream copy = new MemoryStream();
            stream.CopyTo(copy);
            int size = (int)copy.Length;
            IntPtr memory = Marshal.AllocCoTaskMem(size);
            Marshal.Copy(copy.GetBuffer(), 0, memory, size);
            PrivateFontCollection fonts = new PrivateFontCollection();
            fonts.AddMemoryFont(memory, size);
            return fonts;
        }
    }
}
