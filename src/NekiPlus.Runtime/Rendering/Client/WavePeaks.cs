using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using NekiPlus.Runtime.Rendering.Audio;

namespace NekiPlus.Runtime.Rendering.Client
{
    public static class WavePeaks
    {
        private const int StepMs = 4;
        private const double MsPerSecond = 1000.0;

        public static WaveLevels Read(string songPath)
        {
            byte[] song = File.ReadAllBytes(songPath);
            GCHandle pinned = GCHandle.Alloc(song, GCHandleType.Pinned);
            int stream = Bass.BASS_StreamCreateFile(true,
                pinned.AddrOfPinnedObject(), 0, song.Length,
                Bass.Decode | Bass.Prescan | Bass.FloatSamples);
            try
            {
                Bass.BASS_ChannelGetInfo(stream, out Bass.ChannelInfo info);
                return new WaveLevels(ReadPeaks(stream, (int)(info.Frequency
                    * info.Channels * StepMs / MsPerSecond)), StepMs);
            }
            finally
            {
                Bass.BASS_StreamFree(stream);
                pinned.Free();
            }
        }

        private static List<float> ReadPeaks(int stream, int numbersPerPeak)
        {
            List<float> peaks = new List<float>();
            float[] block = new float[Math.Max(1, numbersPerPeak)];
            while (true)
            {
                int bytes = Bass.BASS_ChannelGetData(
                    stream, block, block.Length * sizeof(float));
                if (bytes <= 0)
                {
                    return peaks;
                }
                float loudest = 0;
                for (int index = 0;
                    index < bytes / sizeof(float); index++)
                {
                    loudest = Math.Max(loudest, Math.Abs(block[index]));
                }
                peaks.Add(Math.Min(1f, loudest));
            }
        }
    }
}
