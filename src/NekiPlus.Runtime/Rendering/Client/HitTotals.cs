using System.IO;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class HitTotals
    {
        private const int Taiko = 1;
        private const int Catch = 2;
        private const int Mania = 3;

        private readonly double great;
        private readonly double good;
        private readonly double meh;
        private readonly double perfect;
        private readonly double fine;
        private readonly double miss;

        public HitTotals(BinaryReader reader)
        {
            great = reader.ReadUInt16();
            good = reader.ReadUInt16();
            meh = reader.ReadUInt16();
            perfect = reader.ReadUInt16();
            fine = reader.ReadUInt16();
            miss = reader.ReadUInt16();
        }

        public double Accuracy(int mode)
        {
            switch (mode)
            {
                case Taiko:
                    return Share(
                        great + (good / 2), great + good + miss);
                case Catch:
                    return Share(
                        great + good + meh,
                        great + good + meh + fine + miss);
                case Mania:
                    return Share(
                        perfect + great + (fine * 2 / 3) + (good / 3)
                            + (meh / 6),
                        perfect + great + fine + good + meh + miss);
                default:
                    return Share(
                        great + (good / 3) + (meh / 6),
                        great + good + meh + miss);
            }
        }

        private static double Share(double earned, double most)
        {
            return most > 0 ? earned / most : 0;
        }
    }
}
