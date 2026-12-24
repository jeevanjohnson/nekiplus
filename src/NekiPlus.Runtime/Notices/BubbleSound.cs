using System;
using System.IO;
using System.Text;

namespace NekiPlus.Runtime.Notices
{
    // The sound of a new notice: two bubbles that rise, one after the other.
    public static class BubbleSound
    {
        public const int Rate = 44100;

        private const double Seconds = 0.2;
        private const double BubbleSeconds = 0.09;
        private const double RiseShare = 0.8;
        private const double StartSeconds = 0.008;
        private const double Quietest = 0.0001;
        private const double OvertoneShare = 0.25;
        private const int SampleBytes = 2;

        private static readonly Bubble[] Bubbles =
        {
            new Bubble(340, 900, 0, 0.32),
            new Bubble(520, 1300, 0.1, 0.26),
        };

        public static byte[] Wave()
        {
            short[] samples = Samples();
            int bytes = samples.Length * SampleBytes;
            using MemoryStream file = new MemoryStream();
            using BinaryWriter writer = new BinaryWriter(file);
            WriteHead(writer, bytes);
            foreach (short sample in samples)
            {
                writer.Write(sample);
            }
            return file.ToArray();
        }

        public static short[] Samples()
        {
            double[] sum = new double[(int)(Seconds * Rate)];
            foreach (Bubble bubble in Bubbles)
            {
                Mix(sum, bubble, overtone: 1, share: 1);
                Mix(sum, bubble, overtone: 2, share: OvertoneShare);
            }
            return Array.ConvertAll(
                sum, level => (short)(level * short.MaxValue));
        }

        private static void Mix(
            double[] sum, Bubble bubble, int overtone, double share)
        {
            int start = (int)(bubble.Wait * Rate);
            int count = (int)(BubbleSeconds * Rate);
            double angle = 0;
            for (int index = 0; index < count; index++)
            {
                double at = (double)index / Rate;
                angle += Pitch(bubble, at) * overtone
                    * 2 * Math.PI / Rate;
                sum[start + index] += Math.Sin(angle)
                    * Loudness(bubble.Loudness * share, at);
            }
        }

        private static double Pitch(Bubble bubble, double at)
        {
            double risen = Math.Min(1, at / (BubbleSeconds * RiseShare));
            return bubble.From * Math.Pow(bubble.To / bubble.From, risen);
        }

        // Up at once and then fading, so it never clicks.
        private static double Loudness(double most, double at)
        {
            double far = Quietest / most;
            return at < StartSeconds
                ? most * Math.Pow(far, 1 - (at / StartSeconds))
                : most * Math.Pow(far, (at - StartSeconds)
                    / (BubbleSeconds - StartSeconds));
        }

        private static void WriteHead(BinaryWriter writer, int bytes)
        {
            const int formatBytes = 16;
            const int headBytes = 36;
            const short plain = 1;
            const short channels = 1;
            const short bits = 16;
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(headBytes + bytes);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(formatBytes);
            writer.Write(plain);
            writer.Write(channels);
            writer.Write(Rate);
            writer.Write(Rate * SampleBytes);
            writer.Write((short)SampleBytes);
            writer.Write(bits);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(bytes);
        }

        private sealed class Bubble
        {
            public Bubble(
                double from, double to, double wait, double loudness)
            {
                From = from;
                To = to;
                Wait = wait;
                Loudness = loudness;
            }

            public double From { get; }

            public double To { get; }

            public double Wait { get; }

            public double Loudness { get; }
        }
    }
}
