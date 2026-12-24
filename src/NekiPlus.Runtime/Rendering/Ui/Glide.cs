using System;
using System.Diagnostics;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // A number that moves to its goal quickly at first and then slower.
    public sealed class Glide
    {
        private const double PaceMs = 45;
        private const float CloseEnough = 0.004f;

        private readonly Stopwatch clock = Stopwatch.StartNew();

        public Glide(float start)
        {
            Now = start;
        }

        public float Now { get; private set; }

        public float To(float goal)
        {
            double passed = clock.Elapsed.TotalMilliseconds;
            clock.Restart();
            float left = (Now - goal) * (float)Math.Exp(-passed / PaceMs);
            Now = Math.Abs(left) < CloseEnough ? goal : goal + left;
            return Now;
        }
    }
}
