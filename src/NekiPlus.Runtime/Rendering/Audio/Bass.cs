using System;
using System.Runtime.InteropServices;

namespace NekiPlus.Runtime.Rendering.Audio
{
    // neki has already loaded these libraries from its own folder.
    public static class Bass
    {
        public const int Frequency = 1;
        public const int Volume = 2;
        public const int Pan = 3;
        public const int Tempo = 0x10000;
        public const int EightBit = 0x1;
        public const int Loop = 0x4;
        public const int FloatSamples = 0x100;
        public const int FreeSource = 0x10000;
        public const int Prescan = 0x20000;
        public const int Decode = 0x200000;

        // How loud everything of one kind comes out of the speakers, from 0
        // to 10000.
        public const int SampleOutput = 4;
        public const int StreamOutput = 5;

        [DllImport("bass.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool BASS_SetConfig(int option, int value);

        [DllImport("bass.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool BASS_ChannelGetInfo(
            int channel, out ChannelInfo info);

        [DllImport("bass.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool BASS_ChannelGetAttribute(
            int channel, int attribute, out float value);

        [DllImport("bass.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool BASS_ChannelSetAttribute(
            int channel, int attribute, float value);

        [DllImport("bass.dll")]
        public static extern int BASS_SampleLoad(
            [MarshalAs(UnmanagedType.Bool)] bool memory,
            byte[] file, long offset, int length, int atOnce, int flags);

        [DllImport("bass.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool BASS_SampleGetInfo(
            int sample, out SampleInfo info);

        [DllImport("bass.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool BASS_SampleGetData(
            int sample, byte[] data);

        [DllImport("bass.dll")]
        public static extern int BASS_StreamCreateFile(
            [MarshalAs(UnmanagedType.Bool)] bool memory,
            IntPtr file, long offset, long length, int flags);

        [DllImport("bass.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool BASS_StreamFree(int stream);

        [DllImport("bass.dll")]
        public static extern int BASS_ChannelGetData(
            int channel, float[] data, int length);

        [DllImport("bass.dll")]
        public static extern long BASS_ChannelSeconds2Bytes(
            int channel, double seconds);

        [DllImport("bass.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool BASS_ChannelSetPosition(
            int channel, long position, int mode);

        [DllImport("bass_fx.dll")]
        public static extern int BASS_FX_TempoCreate(
            int source, int flags);

        public static void SetOutput(int level)
        {
            BASS_SetConfig(SampleOutput, level);
            BASS_SetConfig(StreamOutput, level);
        }

        public static float Attribute(int channel, int name, float other)
        {
            return BASS_ChannelGetAttribute(channel, name, out float value)
                ? value : other;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct ChannelInfo
        {
            public int Frequency;
            public int Channels;
            public int Flags;
            public int Kind;
            public int OriginalResolution;
            public int Plugin;
            public int Sample;
            public IntPtr FileName;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SampleInfo
        {
            public int Frequency;
            public float Volume;
            public float Pan;
            public int Flags;
            public int Length;
            public int Most;
            public int OriginalResolution;
            public int Channels;
            public int Gap;
            public int Mode3D;
            public float NearestDistance;
            public float FarthestDistance;
            public int InsideAngle;
            public int OutsideAngle;
            public float OutsideVolume;
            public int VoiceMode;
            public int Priority;
        }
    }
}
