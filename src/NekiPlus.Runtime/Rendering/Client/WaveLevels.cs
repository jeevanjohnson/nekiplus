using System;
using System.Collections.Generic;

namespace NekiPlus.Runtime.Rendering.Client
{
    // The song's loudness at every zoom, in one picture that never has to be
    // drawn again. Each level holds half as many moments as the one before,
    // and each moment keeps the louder of the two it replaces.
    public sealed class WaveLevels
    {
        public const int Columns = 1024;
        public const int ColourBytes = 4;

        private readonly List<WaveLevel> levels = new List<WaveLevel>();
        private readonly int stepMs;

        public WaveLevels(IReadOnlyList<float> peaks, int stepMs)
        {
            this.stepMs = stepMs;
            LengthMs = peaks.Count * stepMs;
            List<IReadOnlyList<float>> all =
                new List<IReadOnlyList<float>> { peaks };
            while (all[all.Count - 1].Count > 1)
            {
                all.Add(Halve(all[all.Count - 1]));
            }
            foreach (IReadOnlyList<float> level in all)
            {
                levels.Add(new WaveLevel(Rows, level.Count));
                Rows += (level.Count + Columns - 1) / Columns;
            }
            Rows = Math.Max(1, Rows);
            Pixels = new byte[Rows * Columns * ColourBytes];
            for (int index = 0; index < all.Count; index++)
            {
                Paint(all[index], levels[index].FirstRow);
            }
        }

        public int LengthMs { get; }

        public int Rows { get; }

        public byte[] Pixels { get; }

        // The finest level whose moments are not thinner than half a pixel.
        public WaveSlice Slice(double startMs, double lengthMs, float pixels)
        {
            double momentsPerPixel = lengthMs / stepMs / pixels;
            int level = momentsPerPixel <= 1 ? 0
                : (int)Math.Log(momentsPerPixel, 2);
            level = Math.Min(level, levels.Count - 1);
            double momentMs = stepMs * Math.Pow(2, level);
            return new WaveSlice(levels[level],
                (float)(startMs / momentMs), (float)(lengthMs / momentMs));
        }

        private static float[] Halve(IReadOnlyList<float> peaks)
        {
            float[] half = new float[(peaks.Count + 1) / 2];
            for (int index = 0; index < peaks.Count; index++)
            {
                half[index / 2] = Math.Max(half[index / 2], peaks[index]);
            }
            return half;
        }

        private void Paint(IReadOnlyList<float> peaks, int firstRow)
        {
            int at = firstRow * Columns * ColourBytes;
            foreach (float peak in peaks)
            {
                byte loud = (byte)Math.Round(peak * byte.MaxValue);
                Pixels[at] = loud;
                Pixels[at + 1] = loud;
                Pixels[at + 2] = loud;
                Pixels[at + 3] = byte.MaxValue;
                at += ColourBytes;
            }
        }
    }
}
