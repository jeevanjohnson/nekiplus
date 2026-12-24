using System;
using System.Drawing;
using System.IO;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Remote
{
    // Lets a check use neki without the player's mouse, keyboard or screen.
    // Only an offline neki obeys, so no online play can be steered with it.
    public static class RemoteMode
    {
        public const string PipeVariable = "NEKIPLUS_REMOTE";
        private const string StartFile = "neki.ini";
        private const string OfflineLine = "FullyOffline=true";

        public static string PipeName { get; } =
            Environment.GetEnvironmentVariable(PipeVariable) ?? string.Empty;

        public static bool IsOn { get; } =
            PipeName.Length > 0 && StartsOffline(Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory, StartFile));

        // neki ignores the mouse and keys unless its window is in front.
        public static bool IsActive(bool real)
        {
            return IsOn || real;
        }

        public static Point MousePosition(Point real)
        {
            return IsOn ? RemoteMouse.ScreenPlace : real;
        }

        public static bool StartsOffline(string file)
        {
            return File.Exists(file) && File.ReadLines(file).Any(
                line => line.Replace(" ", string.Empty) == OfflineLine);
        }
    }
}
