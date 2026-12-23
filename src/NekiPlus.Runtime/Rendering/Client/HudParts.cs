using System;
using System.Collections.Generic;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Client
{
    // The parts of neki's own HUD that can be shown one by one. A part that
    // is not in the layout file is hidden.
    public static class HudParts
    {
        private const string AimKey = "aimerror";

        public static readonly IReadOnlyList<HudPart> All = new[]
        {
            new HudPart("pp", "pp", "TopRight", "-8", "80"),
            new HudPart("iffc", "pp if FC", "TopRight", "-8", "140"),
            new HudPart("stars", "stars", "TopRight", "-8", "110"),
            new HudPart("ur", "unstable rate", "BottomCentre", "0", "-50"),
            new HudPart("judgements", "hit counts", "CentreLeft", "8", "-70"),
            new HudPart("longestcombo", "best combo",
                "BottomLeft", "8", "-85"),
            new HudPart("rank", "rank", "TopRight", "-30", "180"),
            new HudPart(AimKey, "aim error", "CentreRight", "-50", "60"),
            new HudPart("straingraph", "strain graph",
                "CentreLeft", "3", "-90"),
            new HudPart("kps", "key speed", "BottomRight", "-8", "-115"),
            new HudPart("timeleft", "song time", "TopCentre", "0", "6"),
            new HudPart("bpm", "BPM", "BottomRight", "-8", "-80"),
            new HudPart("playername", "player", "TopLeft", "8", "40"),
            new HudPart("beatmapinfo", "map info", "TopLeft", "8", "60"),
            new HudPart("text", "own text",
                "Centre", "0", "-40", isOwn: true),
            new HudPart("image", "own images",
                "Centre", "0", "0", isOwn: true),
        };

        // Only osu! mode has an aim to measure.
        public static List<HudPart> For(
            IReadOnlyList<string> lines, int mode)
        {
            return All.Where(part => mode == ReplayFile.OsuMode
                    || part.Key != AimKey)
                .Where(part => !part.IsOwn
                    || Sections(lines, part).Count > 0).ToList();
        }

        public static List<string> ShownIn(IReadOnlyList<string> lines)
        {
            return All.Where(part => IsShown(lines, part))
                .Select(part => part.Key).ToList();
        }

        public static List<string> With(
            IReadOnlyList<string> lines, IReadOnlyCollection<string> shown)
        {
            List<string> result = lines.ToList();
            foreach (HudPart part in All)
            {
                bool isWanted = shown.Contains(part.Key);
                if (isWanted != IsShown(result, part))
                {
                    result = With(result, part, isWanted);
                }
            }
            return result;
        }

        private static bool IsShown(
            IReadOnlyList<string> lines, HudPart part)
        {
            return Sections(lines, part)
                .Any(section => HudFile.Shows(lines, section));
        }

        private static List<string> With(
            List<string> lines, HudPart part, bool isShown)
        {
            List<string> sections = Sections(lines, part);
            if (sections.Count == 0)
            {
                return lines.Concat(new[]
                {
                    "[" + part.Key + "]", "Anchor = " + part.Anchor,
                    "X = " + part.X, "Y = " + part.Y,
                    "Scale = 1", HudFile.Shown,
                }).ToList();
            }
            foreach (string section in sections)
            {
                lines = HudFile.With(lines, section, isShown);
            }
            return lines;
        }

        // Copies of a part are called "[image#2]", "[image#3]" and so on.
        private static List<string> Sections(
            IReadOnlyList<string> lines, HudPart part)
        {
            string copies = "[" + part.Key + "#";
            return lines.Select(line => line.Trim().ToLowerInvariant())
                .Where(line => line == "[" + part.Key + "]"
                    || line.StartsWith(copies, StringComparison.Ordinal))
                .Distinct().ToList();
        }
    }
}
