using System;
using System.Collections.Generic;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Audio
{
    // Measures LUFS the way ITU-R BS.1770 describes it: blocks of 400 ms,
    // a new one every 100 ms, without the ones that are nearly silent.
    public sealed class LoudnessMeter
    {
        private const int Sides = 2;
        private const int StepsPerSecond = 10;
        private const int StepsPerBlock = 4;
        private const double Offset = -0.691;
        private const double QuietestLufs = -70.0;
        private const double BelowAverage = 10.0;

        private readonly int rate;
        private readonly LoudnessFilter[] heads;
        private readonly LoudnessFilter[] lowCuts;
        private readonly List<double> steps = new List<double>();
        private readonly double[] stepPeaks = new double[Sides];
        private readonly double[] lastPeaks = new double[Sides];
        private double energy;
        private int stepFrames;
        private double peak;

        public LoudnessMeter(int rate)
        {
            this.rate = rate;
            heads = Filters(LoudnessFilter.Head);
            lowCuts = Filters(LoudnessFilter.LowCut);
        }

        public SoundReading Reading => new SoundReading(
            Lufs(), SoundReading.Decibels(peak),
            lastPeaks[0], lastPeaks[1]);

        public void Add(float[] mix)
        {
            for (int index = 0; index < mix.Length; index += Sides)
            {
                for (int side = 0; side < Sides; side++)
                {
                    Hear(side, mix[index + side]);
                }
                stepFrames++;
                if (stepFrames == rate / StepsPerSecond)
                {
                    EndStep();
                }
            }
        }

        public void Reset()
        {
            steps.Clear();
            energy = 0;
            stepFrames = 0;
            peak = 0;
            Array.Clear(stepPeaks, 0, Sides);
            Array.Clear(lastPeaks, 0, Sides);
        }

        private LoudnessFilter[] Filters(Func<int, LoudnessFilter> make)
        {
            return Enumerable.Range(0, Sides)
                .Select(_ => make(rate)).ToArray();
        }

        private void Hear(int side, float sample)
        {
            double heard = lowCuts[side].Pass(heads[side].Pass(sample));
            energy += heard * heard;
            double level = Math.Abs(sample);
            stepPeaks[side] = Math.Max(stepPeaks[side], level);
            peak = Math.Max(peak, level);
        }

        private void EndStep()
        {
            steps.Add(energy / stepFrames);
            energy = 0;
            stepFrames = 0;
            Array.Copy(stepPeaks, lastPeaks, Sides);
            Array.Clear(stepPeaks, 0, Sides);
        }

        private double Lufs()
        {
            List<double> loud = Blocks()
                .Where(block => LufsOf(block) > QuietestLufs).ToList();
            if (loud.Count == 0)
            {
                return SoundReading.Silence;
            }
            double least = LufsOf(loud.Average()) - BelowAverage;
            return LufsOf(loud
                .Where(block => LufsOf(block) > least).Average());
        }

        private IEnumerable<double> Blocks()
        {
            for (int start = 0;
                start + StepsPerBlock <= steps.Count; start++)
            {
                double sum = 0;
                for (int step = 0; step < StepsPerBlock; step++)
                {
                    sum += steps[start + step];
                }
                yield return sum / StepsPerBlock;
            }
        }

        private static double LufsOf(double power)
        {
            return power <= 0 ? SoundReading.Silence
                : Offset + (10 * Math.Log10(power));
        }
    }
}
