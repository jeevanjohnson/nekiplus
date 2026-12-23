using System.Collections.Generic;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class WaveMarks
    {
        public WaveMarks(IReadOnlyList<SongSpan> breaks,
            IReadOnlyList<int> misses, IReadOnlyList<int> sliderBreaks)
        {
            Breaks = breaks;
            Misses = misses;
            SliderBreaks = sliderBreaks;
        }

        public IReadOnlyList<SongSpan> Breaks { get; }

        public IReadOnlyList<int> Misses { get; }

        public IReadOnlyList<int> SliderBreaks { get; }
    }
}
