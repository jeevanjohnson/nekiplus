using System.Collections.Generic;

namespace NekiPlus.Runtime.Rendering
{
    public sealed class ReplayMistakes
    {
        public static readonly ReplayMistakes None =
            new ReplayMistakes(new int[0], new int[0]);

        public ReplayMistakes(IReadOnlyList<int> misses,
            IReadOnlyList<int> sliderBreaks)
        {
            Misses = misses;
            SliderBreaks = sliderBreaks;
        }

        public IReadOnlyList<int> Misses { get; }

        public IReadOnlyList<int> SliderBreaks { get; }
    }
}
