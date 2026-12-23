using NekiPlus.Runtime.Rendering.Audio;

namespace NekiPlus.Runtime.Rendering.Messages
{
    // What a hidden neki has said about itself so far.
    public sealed class RunNews
    {
        public double Share { get; internal set; }

        public double FramesPerSecond { get; internal set; }

        public ReplayMistakes? Mistakes { get; internal set; }

        public double? Speed { get; internal set; }

        public SoundReading? Sound { get; internal set; }

        public bool IsDone { get; internal set; }

        public string? Problem { get; internal set; }
    }
}
