using System;
using System.IO;
using System.Text.RegularExpressions;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class VideoName
    {
        public const string UsualPattern =
            "{player} - {artist} - {title} [{diff}] ({mods})";
        public const string Ending = ".mp4";

        public static readonly VideoName Example = new VideoName(
            "cookiezi", "xi", "FREEDOM DiVE", "FOUR DIMENSIONS", "HDHR");

        private const int MostLetters = 150;

        private readonly string player;
        private readonly string artist;
        private readonly string title;
        private readonly string difficulty;
        private readonly string mods;

        public VideoName(string player, string artist, string title,
            string difficulty, string mods)
        {
            this.player = player;
            this.artist = artist;
            this.title = title;
            this.difficulty = difficulty;
            this.mods = mods;
        }

        public string From(string pattern)
        {
            string wanted = pattern.Trim().Length == 0
                ? UsualPattern : pattern;
            if (mods.Length == 0)
            {
                wanted = wanted.Replace("({mods})", string.Empty);
            }
            string name = Regex.Replace(wanted, @"\{(\w+)\}",
                match => Value(match.Groups[1].Value) ?? match.Value);
            return Safe(name);
        }

        public static string FreePath(
            string folder, string name, Func<string, bool> isTaken)
        {
            string path = Path.Combine(folder, name + Ending);
            for (int copy = 2; isTaken(path); copy++)
            {
                path = Path.Combine(
                    folder, name + " (" + copy + ")" + Ending);
            }
            return path;
        }

        private string? Value(string name)
        {
            switch (name)
            {
                case "player": return player;
                case "artist": return artist;
                case "title": return title;
                case "diff": return difficulty;
                case "mods": return mods;
                default: return null;
            }
        }

        private static string Safe(string name)
        {
            foreach (char letter in "\\/:*?\"<>|")
            {
                name = name.Replace(letter, '_');
            }
            name = Regex.Replace(name, @"\s+", " ").Trim();
            if (name.Length > MostLetters)
            {
                name = name.Substring(0, MostLetters);
            }
            name = name.TrimEnd(' ', '.');
            return name.Length == 0 ? "replay" : name;
        }
    }
}
