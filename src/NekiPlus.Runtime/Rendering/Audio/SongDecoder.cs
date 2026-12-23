using System;
using System.Runtime.InteropServices;

namespace NekiPlus.Runtime.Rendering.Audio
{
    // Reads the song through BASS, like neki does, so the video keeps the
    // same timing and the same sound with speed mods.
    public sealed class SongDecoder : IDisposable
    {
        private const int Sides = 2;
        private const int BlockFrames = 4096;
        private const double MsPerSecond = 1000.0;

        private readonly GCHandle file;
        private readonly int channel;
        private readonly int channels;
        private readonly bool changesTempo;
        private readonly float[] block;
        private readonly float[] before = new float[Sides];
        private readonly float[] after = new float[Sides];
        private int blockFrames;
        private int blockPlace;
        private double place;

        public SongDecoder(byte[] song, float tempo)
        {
            file = GCHandle.Alloc(song, GCHandleType.Pinned);
            int flags = Bass.Decode | Bass.Prescan | Bass.FloatSamples;
            int source = Bass.BASS_StreamCreateFile(
                true, file.AddrOfPinnedObject(), 0, song.Length, flags);
            changesTempo = Math.Abs(tempo) > float.Epsilon;
            channel = changesTempo ? WithTempo(source, tempo) : source;
            Bass.BASS_ChannelGetInfo(channel, out Bass.ChannelInfo info);
            channels = Math.Max(1, info.Channels);
            Frequency = info.Frequency;
            block = new float[BlockFrames * channels];
            Seek(0);
        }

        public int Frequency { get; }

        public void Seek(double songMs)
        {
            long position = Bass.BASS_ChannelSeconds2Bytes(
                channel, Math.Max(0, songMs) / MsPerSecond);
            Bass.BASS_ChannelSetPosition(channel, position, 0);
            blockFrames = 0;
            blockPlace = 0;
            place = 0;
            ReadNext();
            ReadNext();
        }

        public void AddTo(float[] mix, double step, float volume)
        {
            for (int index = 0; index < mix.Length; index += Sides)
            {
                float share = (float)place;
                mix[index] += volume * Between(before, after, 0, share);
                mix[index + 1] += volume * Between(before, after, 1, share);
                place += step;
                while (place >= 1)
                {
                    place--;
                    ReadNext();
                }
            }
        }

        public void Dispose()
        {
            Bass.BASS_StreamFree(channel);
            file.Free();
        }

        private static int WithTempo(int source, float tempo)
        {
            int channel = Bass.BASS_FX_TempoCreate(source,
                Bass.Decode | Bass.FloatSamples | Bass.FreeSource);
            Bass.BASS_ChannelSetAttribute(channel, Bass.Tempo, tempo);
            return channel;
        }

        private static float Between(
            float[] before, float[] after, int side, float share)
        {
            return before[side] + ((after[side] - before[side]) * share);
        }

        private void ReadNext()
        {
            before[0] = after[0];
            before[1] = after[1];
            if (blockPlace >= blockFrames)
            {
                ReadBlock();
            }
            bool ended = blockFrames == 0;
            int start = blockPlace * channels;
            after[0] = ended ? 0f : block[start];
            after[1] = ended ? 0f : block[start + Math.Min(1, channels - 1)];
            blockPlace++;
        }

        private void ReadBlock()
        {
            int bytes = Bass.BASS_ChannelGetData(
                channel, block, block.Length * sizeof(float));
            blockFrames = Math.Max(0, bytes) / sizeof(float) / channels;
            blockPlace = 0;
        }
    }
}
