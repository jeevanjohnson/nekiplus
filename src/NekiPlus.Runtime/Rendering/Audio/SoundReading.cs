using System;

namespace NekiPlus.Runtime.Rendering.Audio
{
    // How loud a video is. Left and Right are the peaks of the last moment,
    // from 0 to 1 and higher when the sound is too loud.
    public sealed class SoundReading
    {
        public const double Silence = -120.0;
        public const double UsualLufs = -14.0;

        private const double DecibelsPerTen = 20.0;
        private const double FullPercent = 100.0;

        public SoundReading(
            double lufs, double peak, double left, double right)
        {
            Lufs = lufs;
            Peak = peak;
            Left = left;
            Right = right;
        }

        public double Lufs { get; }

        public double Peak { get; }

        public double Left { get; }

        public double Right { get; }

        public bool IsSilent => Lufs <= Silence / 2;

        public static double Decibels(double level)
        {
            return level <= 0 ? Silence : Math.Max(
                Silence, DecibelsPerTen * Math.Log10(level));
        }

        // The same sound after the master knob.
        public SoundReading At(int masterPercent)
        {
            double share = masterPercent / FullPercent;
            double change = Decibels(share);
            return new SoundReading(
                Math.Max(Silence, Lufs + change),
                Math.Max(Silence, Peak + change),
                Left * share, Right * share);
        }

        public SoundReading Still()
        {
            return new SoundReading(Lufs, Peak, 0, 0);
        }

        // For a reading at full master volume.
        public int MasterFor(double wantedLufs)
        {
            double percent = FullPercent
                * Math.Pow(10, (wantedLufs - Lufs) / DecibelsPerTen);
            return (int)Math.Max(0, Math.Min(FullPercent, percent));
        }
    }
}
