using System.Diagnostics;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public static class FfmpegPage
    {
        private const string Address =
            "https://ffmpeg.org/download.html#build-windows";

        public static void Open()
        {
            Process.Start(Address);
        }
    }
}
