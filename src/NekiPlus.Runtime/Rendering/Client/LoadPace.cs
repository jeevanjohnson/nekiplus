using System;

namespace NekiPlus.Runtime.Rendering.Client
{
    // Guesses how far a preview has loaded from how long the last one took.
    public sealed class LoadPace
    {
        private const double UsualMs = 6000.0;
        private const double MostShare = 0.95;

        private double expectedMs = UsualMs;

        public double Share(long passedMs)
        {
            return Math.Min(MostShare, passedMs / expectedMs);
        }

        public void Took(long passedMs)
        {
            expectedMs = Math.Max(1, passedMs);
        }
    }
}
