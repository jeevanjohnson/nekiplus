using System;

namespace NekiPlus.Runtime.Rendering.Audio
{
    public sealed class SoundWave
    {
        private readonly float[] left;
        private readonly float[] right;

        public SoundWave(float[] left, float[] right, bool loops)
        {
            this.left = left;
            this.right = right;
            Loops = loops;
        }

        public bool Loops { get; }

        public int Length => left.Length;

        public static SoundWave FromBytes(
            byte[] data, int channels, int bits, bool loops)
        {
            int bytesPerNumber = bits / 8;
            int length = data.Length / (bytesPerNumber * channels);
            float[] left = new float[length];
            float[] right = new float[length];
            for (int index = 0; index < length; index++)
            {
                int start = index * channels * bytesPerNumber;
                left[index] = Number(data, start, bits);
                right[index] = channels == 1
                    ? left[index]
                    : Number(data, start + bytesPerNumber, bits);
            }
            return new SoundWave(left, right, loops);
        }

        public (float Left, float Right) At(double place)
        {
            int before = (int)place;
            int after = before + 1;
            if (after >= Length)
            {
                after = Loops ? 0 : before;
            }
            float share = (float)(place - before);
            return (
                left[before] + ((left[after] - left[before]) * share),
                right[before] + ((right[after] - right[before]) * share));
        }

        private static float Number(byte[] data, int at, int bits)
        {
            const float eightBitMiddle = 128f;
            const float sixteenBitTop = 32768f;
            switch (bits)
            {
                case 8:
                    return (data[at] - eightBitMiddle) / eightBitMiddle;
                case 16:
                    return BitConverter.ToInt16(data, at) / sixteenBitTop;
                default:
                    return BitConverter.ToSingle(data, at);
            }
        }
    }
}
