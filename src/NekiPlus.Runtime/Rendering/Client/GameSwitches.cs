using System.Collections.Generic;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Client
{
    public static class GameSwitches
    {
        public const string CursorTrail = "CursorTrail";
        public const string SnakingSliders = "SnakingSliders";

        private const string Shaders = "Shaders";

        public static readonly IReadOnlyList<GameSwitch> All = new[]
        {
            new GameSwitch(CursorTrail, "cursor trail", SlowPart.Cursor),
            new GameSwitch("SmoothCursorTrail", "smooth cursor trail",
                SlowPart.Cursor, CursorTrail),
            new GameSwitch("AutomaticCursorSizing",
                "automatic cursor size", SlowPart.Cursor),
            new GameSwitch(SnakingSliders,
                "snaking sliders", SlowPart.Sliders),
            new GameSwitch("SnakingOutSliders",
                "snaking out sliders", SlowPart.Sliders),
            new GameSwitch("HighQualitySliders",
                "high quality sliders", SlowPart.Sliders),
            new GameSwitch("ComboColourSliderBall",
                "combo colour on slider ball", SlowPart.Sliders),
            new GameSwitch("HitLighting", "hit lighting", SlowPart.Effects),
            new GameSwitch("ComboBurst", "combo bursts", SlowPart.Effects),
            new GameSwitch("InstantFade", "instant fade", SlowPart.Effects),
            new GameSwitch(Shaders, "shaders", SlowPart.Effects),
            new GameSwitch("BloomSoftening",
                "softening filter", SlowPart.Effects, Shaders),
        };

        public static IEnumerable<GameSwitch> Of(SlowPart part)
        {
            return All.Where(one => one.Part == part);
        }

        // Also turns on what it needs, or off what needs it.
        public static List<string> With(
            IEnumerable<string> on, GameSwitch changed, bool isOn)
        {
            IEnumerable<string> keys = isOn
                ? new[] { changed.Key, changed.Needs }
                : All.Where(one => one.Needs == changed.Key)
                    .Select(one => one.Key)
                    .Concat(new[] { changed.Key });
            return isOn
                ? on.Union(keys).Where(key => key.Length > 0).ToList()
                : on.Except(keys).ToList();
        }
    }
}
