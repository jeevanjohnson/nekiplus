using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class OsuMapFile
    {
        private const string BreakKind = "2";
        private const string BreakWord = "Break";
        private const string PictureKind = "0";

        private readonly Dictionary<string, string> facts =
            new Dictionary<string, string>();
        private readonly List<SongSpan> breaks = new List<SongSpan>();

        public string Path { get; private set; } = string.Empty;

        public string Folder { get; private set; } = string.Empty;

        public string Artist => Fact("Artist");

        public string Title => Fact("Title");

        public string Difficulty => Fact("Version");

        public string SongPath =>
            System.IO.Path.Combine(Folder, Fact("AudioFilename"));

        public string PicturePath { get; private set; } = string.Empty;

        public IReadOnlyList<SongSpan> Breaks => breaks;

        public int LastObjectMs { get; private set; }

        public static OsuMapFile Read(string path)
        {
            OsuMapFile map = Parse(File.ReadLines(path));
            map.Path = path;
            map.Folder = Directory.GetParent(path)!.FullName;
            if (map.PicturePath.Length > 0)
            {
                map.PicturePath =
                    System.IO.Path.Combine(map.Folder, map.PicturePath);
            }
            return map;
        }

        public static OsuMapFile Parse(IEnumerable<string> lines)
        {
            OsuMapFile map = new OsuMapFile();
            string section = string.Empty;
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.StartsWith("[", StringComparison.Ordinal))
                {
                    section = line;
                }
                else if (line.Length > 0)
                {
                    map.ReadLine(section, line);
                }
            }
            return map;
        }

        private void ReadLine(string section, string line)
        {
            switch (section)
            {
                case "[General]":
                case "[Metadata]":
                    ReadFact(line);
                    break;
                case "[Events]":
                    ReadEvent(line, line.Split(','));
                    break;
                case "[HitObjects]":
                    ReadObject(line.Split(','));
                    break;
            }
        }

        private void ReadFact(string line)
        {
            int middle = line.IndexOf(':');
            if (middle > 0)
            {
                facts[line.Substring(0, middle).Trim()] =
                    line.Substring(middle + 1).Trim();
            }
        }

        private void ReadEvent(string line, string[] parts)
        {
            if (parts.Length < 3)
            {
                return;
            }
            string kind = parts[0].Trim();
            if (kind == PictureKind && PicturePath.Length == 0)
            {
                PicturePath = FileName(line, parts[2]);
            }
            else if (kind == BreakKind || kind == BreakWord)
            {
                breaks.Add(new SongSpan(
                    Whole(parts[1]), Whole(parts[2])));
            }
        }

        // A name in quotes can hold commas.
        private static string FileName(string line, string part)
        {
            string[] quoted = line.Split('"');
            return quoted.Length > 2 ? quoted[1] : part.Trim();
        }

        private void ReadObject(string[] parts)
        {
            const int timePlace = 2;
            if (parts.Length > timePlace)
            {
                LastObjectMs =
                    Math.Max(LastObjectMs, Whole(parts[timePlace]));
            }
        }

        private string Fact(string name)
        {
            return facts.TryGetValue(name, out string? value)
                ? value : string.Empty;
        }

        private static int Whole(string text)
        {
            return double.TryParse(text, NumberStyles.Float,
                CultureInfo.InvariantCulture, out double number)
                ? (int)number : 0;
        }
    }
}
