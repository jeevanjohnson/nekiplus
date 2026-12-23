using System.Collections.Generic;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class RenderTools
    {
        public RenderTools(string? ffmpeg, IReadOnlyList<Encoder> encoders)
        {
            Ffmpeg = ffmpeg;
            Encoders = encoders;
        }

        public string? Ffmpeg { get; }

        public IReadOnlyList<Encoder> Encoders { get; }

        public static RenderTools Find(string gameFolder)
        {
            string? ffmpeg = FfmpegFinder.Find(gameFolder);
            return new RenderTools(ffmpeg, ffmpeg == null
                ? new List<Encoder>() : EncoderProbe.Working(ffmpeg));
        }
    }
}
