using System.Globalization;

namespace NekiPlus.Runtime.Rendering.Messages
{
    // What the neki the player is using says to a hidden preview.
    public static class CommandLines
    {
        private const string PauseWord = "pause";
        private const string PlayWord = "play";
        private const string SeekWord = "seek";
        private const string SetWord = "set";

        public static string Pause(bool paused)
        {
            return paused ? PauseWord : PlayWord;
        }

        public static string Seek(int songMs)
        {
            return SeekWord + " "
                + songMs.ToString(CultureInfo.InvariantCulture);
        }

        public static string Set(string setting, int value)
        {
            return SetWord + " " + setting + " "
                + value.ToString(CultureInfo.InvariantCulture);
        }

        // A line that makes no sense changes nothing.
        public static void Read(string line, PreviewWish wish)
        {
            string[] parts = line.Split(' ');
            switch (parts[0])
            {
                case PauseWord when parts.Length == 1:
                    wish.Paused = true;
                    break;
                case PlayWord when parts.Length == 1:
                    wish.Paused = false;
                    break;
                case SeekWord when parts.Length == 2:
                    wish.SeekMs = Number(parts[1]) ?? wish.SeekMs;
                    break;
                case SetWord when parts.Length == 3
                    && Number(parts[2]) is int value:
                    wish.Settings[parts[1]] = value;
                    break;
            }
        }

        private static int? Number(string text)
        {
            return int.TryParse(text, NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out int number)
                ? number : (int?)null;
        }
    }
}
