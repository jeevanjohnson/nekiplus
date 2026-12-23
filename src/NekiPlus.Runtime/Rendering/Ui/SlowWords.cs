using System.Collections.Generic;
using System.Linq;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public static class SlowWords
    {
        private const int MostNamed = 2;

        public static string Of(PreviewPlayer player)
        {
            if (player.Applying.Any())
            {
                return "loading " + Names(player.Applying) + "…";
            }
            return player.Applied.Any() ? "applied" : string.Empty;
        }

        private static string Names(IReadOnlyList<SlowPart> parts)
        {
            return parts.Count > MostNamed ? "your changes"
                : string.Join(" and ", parts.Select(Name));
        }

        private static string Name(SlowPart part)
        {
            switch (part)
            {
                case SlowPart.Shape: return "the resolution";
                case SlowPart.Keys: return "the keys";
                case SlowPart.Scoreboard: return "the scoreboard";
                case SlowPart.Storyboard: return "the storyboard";
                case SlowPart.Video: return "the map video";
                case SlowPart.Mods: return "the mod icons";
                case SlowPart.MapSkin: return "the map skin";
                case SlowPart.Cursor: return "the cursor";
                case SlowPart.Sliders: return "the sliders";
                case SlowPart.Effects: return "the effects";
                case SlowPart.Gamma: return "the gamma";
                case SlowPart.HudParts: return "the HUD";
                case SlowPart.MapSounds: return "the hitsounds";
                default: return "the skin";
            }
        }
    }
}
