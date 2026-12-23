using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Threading;

namespace NekiPlus.Runtime.Rendering
{
    public sealed class CommandReader
    {
        public const string SeekWord = "seek";
        public const string PauseWord = "pause";
        public const string PlayWord = "play";
        public const string SetWord = "set";

        private readonly ConcurrentQueue<string> lines =
            new ConcurrentQueue<string>();

        public CommandReader(Action ended)
        {
            Thread thread = new Thread(() => Read(ended))
            {
                Name = "nekiplus commands",
                IsBackground = true,
            };
            thread.Start();
        }

        public static string Seek(int songMs)
        {
            return SeekWord + " "
                + songMs.ToString(CultureInfo.InvariantCulture);
        }

        public static string Set(string key, int value)
        {
            return SetWord + " " + key + " "
                + value.ToString(CultureInfo.InvariantCulture);
        }

        public void Update(PreviewWish wish)
        {
            while (lines.TryDequeue(out string? line))
            {
                string[] parts = line.Split(' ');
                if (parts[0] == PauseWord || parts[0] == PlayWord)
                {
                    wish.Paused = parts[0] == PauseWord;
                }
                else if (parts[0] == SeekWord && parts.Length > 1)
                {
                    wish.SeekMs = int.Parse(
                        parts[1], CultureInfo.InvariantCulture);
                }
                else if (parts[0] == SetWord && parts.Length > 2)
                {
                    wish.Settings[parts[1]] = int.Parse(
                        parts[2], CultureInfo.InvariantCulture);
                }
            }
        }

        private void Read(Action ended)
        {
            while (Console.In.ReadLine() is string line)
            {
                lines.Enqueue(line);
            }
            ended();
        }
    }
}
