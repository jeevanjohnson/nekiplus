using System;
using System.Collections.Generic;
using System.Linq;
using NekiPlus.Runtime.Rendering.Jobs;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class RenderChoices
    {
        // neki does not run any smaller, or any taller than 5:4.
        public const int LeastWidth = 640;
        public const int LeastHeight = 480;
        public const int NoBlur = 1;

        public int Width { get; set; } = 1920;

        public int Height { get; set; } = 1080;

        public int FramesPerSecond { get; set; } = 60;

        public Encoder Encoder { get; set; } = Encoder.Auto;

        public VideoQuality Quality { get; set; } = VideoQuality.Balanced;

        public string Folder { get; set; } = string.Empty;

        public int BlurSubframes { get; set; } = 16;

        public int MusicPercent { get; set; } = 100;

        public int HitsoundPercent { get; set; } = 100;

        public int EffectsPercent { get; set; } = 100;

        public int MasterPercent { get; set; } = 100;

        public bool UsesMapSounds { get; set; }

        public Look Look { get; set; } = new Look();

        // The online scores for the scoreboard, empty for local ones.
        public List<BoardRow> BoardRows { get; set; } =
            new List<BoardRow>();

        public bool ShowResults { get; set; } = true;

        public bool Blurs => BlurSubframes > NoBlur;

        public string BlurName => Blurs ? BlurSubframes + "×" : "off";

        public string Summary => SizeName + " · " + FramesPerSecond
            + " fps · " + (Blurs ? "blur " + BlurName : "no blur");

        public string SizeName
        {
            get
            {
                bool isWide = Width * 9 == Height * 16;
                if (!isWide)
                {
                    return Width + "×" + Height;
                }
                return Height == 2160 ? "4K" : Height + "p";
            }
        }

        public IReadOnlyList<SlowPart> SlowChanges(RenderChoices other)
        {
            return new (SlowPart Part, bool HasChanged)[]
            {
                (SlowPart.Shape,
                    Width * other.Height != Height * other.Width),
                (SlowPart.MapSounds, UsesMapSounds != other.UsesMapSounds),
                (SlowPart.Skin, Look.Skin != other.Look.Skin),
                (SlowPart.MapSkin,
                    Look.UsesMapSkin != other.Look.UsesMapSkin),
                (SlowPart.Cursor, !Look.HasSameCursor(other.Look)),
                (SlowPart.Sliders, !Look.HasSameSwitches(
                    other.Look, SlowPart.Sliders)),
                (SlowPart.Effects, !Look.HasSameSwitches(
                    other.Look, SlowPart.Effects)),
                (SlowPart.Gamma,
                    Look.IgnoresGamma != other.Look.IgnoresGamma),
                (SlowPart.HudParts, !Look.HasSameHud(other.Look)),
                (SlowPart.Keys, Look.ShowKeys != other.Look.ShowKeys),
                (SlowPart.Scoreboard, !HasSameBoard(other)),
                (SlowPart.Storyboard,
                    Look.ShowStoryboard != other.Look.ShowStoryboard),
                (SlowPart.Video, Look.ShowVideo != other.Look.ShowVideo),
                (SlowPart.Mods, Look.ShowMods != other.Look.ShowMods),
            }.Where(change => change.HasChanged)
                .Select(change => change.Part).ToList();
        }

        public RenderChoices Copy()
        {
            RenderChoices copy = (RenderChoices)MemberwiseClone();
            copy.Look = Look.Copy();
            return copy;
        }

        private bool HasSameBoard(RenderChoices other)
        {
            if (!Look.ShowScoreboard || !other.Look.ShowScoreboard)
            {
                return Look.ShowScoreboard == other.Look.ShowScoreboard;
            }
            return Look.Board.ByPp == other.Look.Board.ByPp
                && BoardRows.Select(row => row.Line).SequenceEqual(
                    other.BoardRows.Select(row => row.Line));
        }

        public static (int Width, int Height)? ReadSize(string text)
        {
            const int biggest = 7680;
            string[] parts = text.ToLowerInvariant()
                .Split(new[] { 'x', '×' }, StringSplitOptions.None);
            if (parts.Length != 2
                || !int.TryParse(parts[0], out int width)
                || !int.TryParse(parts[1], out int height)
                || width < LeastWidth || height < LeastHeight
                || height * 5 > width * 4
                || Math.Max(width, height) > biggest)
            {
                return null;
            }
            return (width - (width % 2), height - (height % 2));
        }
    }
}
