using System;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class Estimate
    {
        private const double PixelsPerSecond = 250_000_000.0;
        private const double GuessedStepsPerSecond = 900.0;
        private const double GuessedStartSeconds = 8.0;
        private const double SoundBitsPerSecond = 192_000.0;
        private const double BitsPerByte = 8.0;

        private Estimate(double startSeconds,
            double framesPerSecond, double bytesPerSecond, bool isMeasured)
        {
            StartSeconds = startSeconds;
            FramesPerSecond = framesPerSecond;
            BytesPerSecond = bytesPerSecond;
            IsMeasured = isMeasured;
        }

        public double StartSeconds { get; }

        public double FramesPerSecond { get; }

        public double BytesPerSecond { get; }

        public bool IsMeasured { get; }

        public static Estimate Guess(RenderChoices choices)
        {
            double pixels = (double)choices.Width * choices.Height;
            int steps = new Jobs.StepPlan(
                choices.FramesPerSecond, choices.BlurSubframes).StepsPerFrame;
            double frames = Math.Min(
                PixelsPerSecond / pixels, GuessedStepsPerSecond / steps);
            double videoBits = pixels * choices.FramesPerSecond
                * BitsPerPixel(choices.Quality);
            return new Estimate(GuessedStartSeconds, frames,
                (videoBits + SoundBitsPerSecond) / BitsPerByte, false);
        }

        public static Estimate Measured(
            double startSeconds, double framesPerSecond,
            long bytes, double videoSeconds)
        {
            return new Estimate(startSeconds, framesPerSecond,
                bytes / videoSeconds, true);
        }

        public double Seconds(RenderOrder order)
        {
            return StartSeconds + (order.Seconds
                * order.Choices.FramesPerSecond / FramesPerSecond);
        }

        public long Bytes(RenderOrder order)
        {
            return (long)(order.Seconds * BytesPerSecond);
        }

        private static double BitsPerPixel(VideoQuality quality)
        {
            switch (quality)
            {
                case VideoQuality.Fast: return 0.05;
                case VideoQuality.Quality: return 0.16;
                default: return 0.09;
            }
        }
    }
}
