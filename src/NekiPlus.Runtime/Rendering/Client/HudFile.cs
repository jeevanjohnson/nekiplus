using System;
using System.Collections.Generic;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Client
{
    // neki's HUD layout: "[name]" starts a part, "Visible = 1" shows it.
    // Parts the player never changed are not in the file.
    public static class HudFile
    {
        public const string Keys = "[keypresses]";
        public const string Mods = "[mods]";
        public const string UsualName = "neki.hud.ini";

        // neki uses the first one for every mode without a layout.
        public static readonly string[] Names =
        {
            UsualName, "neki.hud.taiko.ini",
            "neki.hud.catch.ini", "neki.hud.mania.ini",
        };

        public const string Shown = VisibleKey + " = 1";

        private const string VisibleKey = "Visible";
        private const string Hidden = VisibleKey + " = 0";

        public static bool Shows(IEnumerable<string> lines, string part)
        {
            string current = string.Empty;
            foreach (string line in lines)
            {
                current = PartOf(line, current);
                if (current == part && IsVisibleLine(line))
                {
                    return line.Trim().EndsWith(
                        "1", StringComparison.Ordinal);
                }
            }
            return true;
        }

        public static List<string> With(
            IReadOnlyList<string> lines, string part, bool isShown)
        {
            if (Shows(lines, part) == isShown)
            {
                return lines.ToList();
            }
            List<string> result = new List<string>();
            string current = string.Empty;
            bool wasFound = false;
            foreach (string line in lines)
            {
                current = PartOf(line, current);
                if (current == part && IsVisibleLine(line))
                {
                    continue;
                }
                result.Add(line);
                if (IsHeading(line) && current == part)
                {
                    wasFound = true;
                    result.Add(isShown ? Shown : Hidden);
                }
            }
            if (!wasFound)
            {
                result.AddRange(new[] { part, Hidden });
            }
            return result;
        }

        private static bool IsVisibleLine(string line)
        {
            return ConfigText.Key(line) == VisibleKey;
        }

        private static bool IsHeading(string line)
        {
            return line.Trim().StartsWith("[", StringComparison.Ordinal);
        }

        private static string PartOf(string line, string before)
        {
            return IsHeading(line)
                ? line.Trim().ToLowerInvariant() : before;
        }
    }
}
