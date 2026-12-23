using System.Collections.Generic;

namespace NekiPlus.Runtime.Rendering.Audio
{
    public sealed class SoundLibrary
    {
        private readonly Dictionary<int, SoundWave?> waves =
            new Dictionary<int, SoundWave?>();

        public SoundWave? OfChannel(int channel)
        {
            if (!Bass.BASS_ChannelGetInfo(channel, out Bass.ChannelInfo info)
                || info.Sample == 0)
            {
                return null;
            }
            bool loops = (info.Flags & Bass.Loop) != 0;
            int key = loops ? -info.Sample : info.Sample;
            if (!waves.TryGetValue(key, out SoundWave? wave))
            {
                wave = Read(info.Sample, loops);
                waves[key] = wave;
            }
            return wave;
        }

        private static SoundWave? Read(int sample, bool loops)
        {
            if (!Bass.BASS_SampleGetInfo(sample, out Bass.SampleInfo info))
            {
                return null;
            }
            byte[] data = new byte[info.Length];
            if (!Bass.BASS_SampleGetData(sample, data))
            {
                return null;
            }
            return SoundWave.FromBytes(
                data, info.Channels, Bits(info.Flags), loops);
        }

        private static int Bits(int flags)
        {
            if ((flags & Bass.FloatSamples) != 0)
            {
                return 32;
            }
            return (flags & Bass.EightBit) != 0 ? 8 : 16;
        }
    }
}
