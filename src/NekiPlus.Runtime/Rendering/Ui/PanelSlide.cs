using System;
using System.Diagnostics;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Brings a panel in from the side and takes it out again.
    public sealed class PanelSlide
    {
        private const double SlideMs = 220;

        private readonly Stopwatch clock = new Stopwatch();

        public bool IsLeaving { get; private set; }

        public bool IsGone => IsLeaving && Passed >= 1;

        private double Passed =>
            Math.Min(1, clock.Elapsed.TotalMilliseconds / SlideMs);

        public void Leave()
        {
            if (!IsLeaving)
            {
                IsLeaving = true;
                clock.Restart();
            }
        }

        // 1 is off the screen, 0 in place.
        public float Out()
        {
            clock.Start();
            double left = IsLeaving ? Passed : 1 - Passed;
            return (float)(left * left * left);
        }
    }
}
