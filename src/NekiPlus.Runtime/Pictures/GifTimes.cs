using System;
using System.Collections.Generic;
using System.Linq;

namespace NekiPlus.Runtime.Pictures
{
    // How long each frame of a gif shows. The gif repeats forever.
    public sealed class GifTimes
    {
        private const int MillisecondsPerUnit = 10;
        private const int TooFastUnits = 1;
        private const int UsualUnits = 10;

        private readonly long[] ends;

        // A gif counts in hundredths of a second. Web browsers show frames
        // that ask for one or less for ten, and gifs are made for that.
        public GifTimes(IReadOnlyList<int> units)
        {
            if (units.Count == 0)
            {
                throw new ArgumentException("a gif has a frame");
            }
            long end = 0;
            ends = units.Select(count => end += MillisecondsPerUnit
                * (long)(count <= TooFastUnits ? UsualUnits : count))
                .ToArray();
        }

        private long Length => ends[ends.Length - 1];

        public GifMoment At(long milliseconds)
        {
            long time = milliseconds % Length;
            long roundStart = milliseconds - time;
            int frame = Array.FindIndex(ends, end => time < end);
            long starts = frame == 0 ? 0 : ends[frame - 1];
            return new GifMoment(
                frame, roundStart + starts, roundStart + ends[frame]);
        }
    }
}
