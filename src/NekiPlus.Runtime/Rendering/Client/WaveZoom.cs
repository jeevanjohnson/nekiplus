using System;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class WaveZoom
    {
        private const double ShortestMs = 1000.0;
        private const double FollowPlace = 0.1;

        public WaveZoom(double songMs)
        {
            SongMs = songMs;
            LengthMs = songMs;
        }

        public double SongMs { get; }

        public double StartMs { get; private set; }

        public double LengthMs { get; private set; }

        public double EndMs => StartMs + LengthMs;

        public bool IsWhole => LengthMs >= SongMs;

        public bool Shows(double songMs)
        {
            return songMs >= StartMs && songMs <= EndMs;
        }

        public double ShareOf(double songMs)
        {
            return (songMs - StartMs) / LengthMs;
        }

        public double MsAt(double share)
        {
            return StartMs + (share * LengthMs);
        }

        public void Scroll(double shares)
        {
            StartMs = Clamp(
                StartMs + (shares * LengthMs), 0, SongMs - LengthMs);
        }

        public void Zoom(double factor, double aroundShare)
        {
            double around = MsAt(aroundShare);
            LengthMs = Clamp(LengthMs * factor,
                Math.Min(ShortestMs, SongMs), SongMs);
            StartMs = Clamp(
                around - (aroundShare * LengthMs), 0, SongMs - LengthMs);
        }

        public void Follow(double songMs)
        {
            if (!Shows(songMs))
            {
                StartMs = Clamp(songMs - (FollowPlace * LengthMs),
                    0, SongMs - LengthMs);
            }
        }

        private static double Clamp(double value, double least, double most)
        {
            return Math.Max(least, Math.Min(Math.Max(least, most), value));
        }
    }
}
