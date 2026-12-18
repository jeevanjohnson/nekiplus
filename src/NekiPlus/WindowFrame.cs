using System.Runtime.InteropServices;

namespace NekiPlus;

public static class WindowFrame
{
    private const int CornerPreferenceAttribute = 33;
    private const int BorderColorAttribute = 34;
    private const int RoundCorners = 2;

    public static bool TryRoundCorners(IntPtr window)
    {
        int round = RoundCorners;
        if (DwmSetWindowAttribute(window, CornerPreferenceAttribute, ref round, sizeof(int)) != 0)
        {
            return false;
        }
        int border = ColorTranslator.ToWin32(Palette.FrameBorder);
        DwmSetWindowAttribute(window, BorderColorAttribute, ref border, sizeof(int));
        return true;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
}
