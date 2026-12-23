using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Client
{
    // What a video looks like. This is also what a saved look keeps.
    public sealed class Look
    {
        public const int SmallestCursor = 10;
        public const int BiggestCursor = 200;
        public const int UsualCursor = 100;

        // Empty means the skin the player uses now.
        public string Skin { get; set; } = string.Empty;

        public bool UsesMapSkin { get; set; }

        public int CursorPercent { get; set; } = UsualCursor;

        // The keys of the neki switches that are on.
        public List<string> Switches { get; set; } = new List<string>
        {
            GameSwitches.CursorTrail, GameSwitches.SnakingSliders,
        };

        public bool ShowHud { get; set; } = true;

        public bool ShowKeys { get; set; } = true;

        public bool ShowScoreboard { get; set; }

        public BoardPick Board { get; set; } = new BoardPick();

        public bool ShowMods { get; set; } = true;

        public bool ShowStoryboard { get; set; }

        public bool ShowVideo { get; set; }

        public int DimPercent { get; set; }

        // Leaves out the gamma the player set in neki, for the map or by AR.
        public bool IgnoresGamma { get; set; }

        public List<string> HudParts { get; set; } = new List<string>();

        public Look Copy()
        {
            Look copy = (Look)MemberwiseClone();
            copy.HudParts = HudParts.ToList();
            copy.Switches = Switches.ToList();
            copy.Board = Board.Copy();
            return copy;
        }

        public Look Clean()
        {
            Look clean = Copy();
            clean.ShowHud = false;
            clean.ShowKeys = false;
            clean.ShowScoreboard = false;
            clean.ShowMods = false;
            clean.ShowStoryboard = false;
            clean.ShowVideo = false;
            return clean;
        }

        public bool IsSameAs(Look other)
        {
            return Values().SequenceEqual(other.Values())
                && HasSameHud(other)
                && Board.IsSameAs(other.Board)
                && new HashSet<string>(Switches)
                    .SetEquals(other.Switches);
        }

        public bool HasSameHud(Look other)
        {
            return new HashSet<string>(HudParts).SetEquals(other.HudParts);
        }

        public bool HasSameCursor(Look other)
        {
            return CursorPercent == other.CursorPercent
                && HasSameSwitches(other, SlowPart.Cursor);
        }

        public bool HasSameSwitches(Look other, SlowPart part)
        {
            return GameSwitches.Of(part).All(one =>
                Switches.Contains(one.Key)
                    == other.Switches.Contains(one.Key));
        }

        private IEnumerable<string> Values()
        {
            yield return Skin;
            yield return CursorPercent.ToString(
                CultureInfo.InvariantCulture);
            yield return DimPercent.ToString(CultureInfo.InvariantCulture);
            foreach (bool choice in new[]
            {
                UsesMapSkin, ShowHud, ShowKeys,
                ShowScoreboard, ShowMods, ShowStoryboard, ShowVideo,
                IgnoresGamma,
            })
            {
                yield return choice.ToString();
            }
        }
    }
}
