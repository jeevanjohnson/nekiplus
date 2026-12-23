using System;

namespace NekiPlus.Runtime.Rendering.Audio
{
    // One of the two filters of ITU-R BS.1770, for one side of the sound.
    public sealed class LoudnessFilter
    {
        private readonly double b0;
        private readonly double b1;
        private readonly double b2;
        private readonly double a1;
        private readonly double a2;
        private double first;
        private double second;

        private LoudnessFilter(double b0, double b1, double b2,
            double a1, double a2)
        {
            this.b0 = b0;
            this.b1 = b1;
            this.b2 = b2;
            this.a1 = a1;
            this.a2 = a2;
        }

        // Heads make high sounds a little louder.
        public static LoudnessFilter Head(int rate)
        {
            const double frequency = 1681.974450955533;
            const double quality = 0.7071752369554196;
            const double gain = 3.999843853973347;
            const double bend = 0.4996667741545416;
            double k = Math.Tan(Math.PI * frequency / rate);
            double high = Math.Pow(10, gain / 20);
            double middle = Math.Pow(high, bend);
            double a0 = 1 + (k / quality) + (k * k);
            return new LoudnessFilter(
                (high + (middle * k / quality) + (k * k)) / a0,
                2 * ((k * k) - high) / a0,
                (high - (middle * k / quality) + (k * k)) / a0,
                2 * ((k * k) - 1) / a0,
                (1 - (k / quality) + (k * k)) / a0);
        }

        // Ears hardly hear very low sounds.
        public static LoudnessFilter LowCut(int rate)
        {
            const double frequency = 38.13547087602444;
            const double quality = 0.5003270373238773;
            double k = Math.Tan(Math.PI * frequency / rate);
            double a0 = 1 + (k / quality) + (k * k);
            return new LoudnessFilter(1, -2, 1,
                2 * ((k * k) - 1) / a0,
                (1 - (k / quality) + (k * k)) / a0);
        }

        public double Pass(double sample)
        {
            double inside = sample - (a1 * first) - (a2 * second);
            double result = (b0 * inside) + (b1 * first) + (b2 * second);
            second = first;
            first = inside;
            return result;
        }
    }
}
