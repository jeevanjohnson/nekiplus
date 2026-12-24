using System;
using System.Diagnostics;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Brings a panel in from the side, from the first time it is drawn.
    public sealed class SlideIn
    {
        private const double SlideMs = 220;

        private readonly Stopwatch opened = new Stopwatch();

        // Quick at first, then slower: 1 is off the screen, 0 in place.
        public float Left()
        {
            opened.Start();
            double left = 1 - Math.Min(
                1, opened.Elapsed.TotalMilliseconds / SlideMs);
            return (float)(left * left * left);
        }
    }
}
