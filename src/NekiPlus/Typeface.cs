using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace NekiPlus;

public static class Typeface
{
    private const string ResourceName = "Quicksand.ttf";
    private static readonly PrivateFontCollection Collection = LoadCollection();
    private static readonly Dictionary<(float Pixels, int Dpi), Font> Cache = new();

    public static Font At(float pixels, int dpi)
    {
        if (Cache.TryGetValue((pixels, dpi), out Font? cached))
        {
            return cached;
        }
        float scaled = pixels * dpi / 96f;
        Font font = new Font(Collection.Families[0], scaled, FontStyle.Regular, GraphicsUnit.Pixel);
        Cache[(pixels, dpi)] = font;
        return font;
    }

    private static PrivateFontCollection LoadCollection()
    {
        using Stream stream = typeof(Typeface).Assembly.GetManifestResourceStream(ResourceName)!;
        byte[] bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        // Never freed: GDI+ keeps reading this memory for as long as the font is in use.
        IntPtr memory = Marshal.AllocCoTaskMem(bytes.Length);
        Marshal.Copy(bytes, 0, memory, bytes.Length);
        PrivateFontCollection collection = new PrivateFontCollection();
        collection.AddMemoryFont(memory, bytes.Length);
        return collection;
    }
}
