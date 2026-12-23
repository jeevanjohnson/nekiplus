using System;
using System.Collections.Generic;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Client
{
    public static class EncoderBook
    {
        public static readonly Encoder[] GraphicsCards =
        {
            Encoder.Nvenc, Encoder.Amf, Encoder.Qsv,
        };

        public static string Name(Encoder encoder)
        {
            switch (encoder)
            {
                case Encoder.Nvenc: return "NVENC";
                case Encoder.Amf: return "AMD AMF";
                case Encoder.Qsv: return "intel quick sync";
                case Encoder.X264: return "cpu x264";
                default: return "auto";
            }
        }

        public static Encoder Pick(
            Encoder wanted, IReadOnlyCollection<Encoder> working)
        {
            if (wanted != Encoder.Auto)
            {
                return wanted;
            }
            return GraphicsCards.Where(working.Contains)
                .DefaultIfEmpty(Encoder.X264).First();
        }

        public static string Arguments(Encoder encoder, VideoQuality quality)
        {
            string pixels = " -pix_fmt yuv420p";
            switch (encoder)
            {
                case Encoder.Nvenc:
                    return "-c:v h264_nvenc -rc vbr -b:v 0"
                        + Choose(quality, " -preset p2 -cq 26",
                            " -preset p5 -cq 21", " -preset p7 -cq 17")
                        + pixels;
                case Encoder.Amf:
                    return "-c:v h264_amf -rc cqp"
                        + Choose(quality,
                            " -quality speed -qp_i 25 -qp_p 27",
                            " -quality balanced -qp_i 20 -qp_p 22",
                            " -quality quality -qp_i 16 -qp_p 18")
                        + pixels;
                case Encoder.Qsv:
                    return "-c:v h264_qsv"
                        + Choose(quality,
                            " -preset veryfast -global_quality 27",
                            " -preset medium -global_quality 22",
                            " -preset veryslow -global_quality 18")
                        + " -pix_fmt nv12";
                case Encoder.X264:
                    return "-c:v libx264"
                        + Choose(quality, " -preset veryfast -crf 23",
                            " -preset fast -crf 19",
                            " -preset slow -crf 16")
                        + pixels;
                default:
                    throw new ArgumentOutOfRangeException(nameof(encoder));
            }
        }

        private static string Choose(VideoQuality quality,
            string fast, string balanced, string best)
        {
            switch (quality)
            {
                case VideoQuality.Fast: return fast;
                case VideoQuality.Quality: return best;
                default: return balanced;
            }
        }
    }
}
