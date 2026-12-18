using System.Runtime.InteropServices;

namespace NekiTailored;

public static class WindowDrag
{
    private const int MessageNonClientLeftDown = 0xA1;
    private const int HitCaption = 0x2;

    public static void Start(IntPtr window)
    {
        ReleaseCapture();
        SendMessage(window, MessageNonClientLeftDown, HitCaption, 0);
    }

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr window, int message, int wParam, int lParam);
}
