using System.Collections.Generic;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class VideoPreset
    {
        public static readonly IReadOnlyList<VideoPreset> All = new[]
        {
            new VideoPreset("quick", 1280, 720, 60, RenderChoices.NoBlur),
            new VideoPreset("smooth", 1920, 1080, 60, 16),
            new VideoPreset("sharp", 1920, 1080, 120, RenderChoices.NoBlur),
            new VideoPreset("best", 3840, 2160, 60, 32),
        };

        private readonly int width;
        private readonly int height;
        private readonly int framesPerSecond;
        private readonly int blurSubframes;

        private VideoPreset(string name, int width, int height,
            int framesPerSecond, int blurSubframes)
        {
            Name = name;
            this.width = width;
            this.height = height;
            this.framesPerSecond = framesPerSecond;
            this.blurSubframes = blurSubframes;
        }

        public string Name { get; }

        public static VideoPreset? Of(RenderChoices choices)
        {
            return All.FirstOrDefault(preset => preset.Matches(choices));
        }

        public void ApplyTo(RenderChoices choices)
        {
            choices.Width = width;
            choices.Height = height;
            choices.FramesPerSecond = framesPerSecond;
            choices.BlurSubframes = blurSubframes;
            choices.Quality = VideoQuality.Balanced;
        }

        private bool Matches(RenderChoices choices)
        {
            return choices.Width == width
                && choices.Height == height
                && choices.FramesPerSecond == framesPerSecond
                && choices.BlurSubframes == blurSubframes
                && choices.Quality == VideoQuality.Balanced;
        }
    }
}
