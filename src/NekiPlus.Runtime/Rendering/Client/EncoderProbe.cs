using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Client
{
    public static class EncoderProbe
    {
        private const int PatienceMs = 15000;

        public static List<Encoder> Working(string ffmpeg)
        {
            return EncoderBook.GraphicsCards
                .Where(encoder => Works(ffmpeg, encoder))
                .ToList();
        }

        private static bool Works(string ffmpeg, Encoder encoder)
        {
            string arguments = "-hide_banner -loglevel error"
                + " -f lavfi -i color=black:s=640x360:r=30"
                + " -frames:v 5 "
                + EncoderBook.Arguments(encoder, VideoQuality.Balanced)
                + " -f null -";
            ProcessStartInfo start = new ProcessStartInfo(ffmpeg, arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using Process process = Process.Start(start)!;
            if (process.WaitForExit(PatienceMs))
            {
                return process.ExitCode == 0;
            }
            process.Kill();
            return false;
        }
    }
}
