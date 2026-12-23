namespace NekiPlus.Runtime.Rendering.Jobs
{
    // Replays only judge every hit right when neki steps at least 240 times
    // a second, so slower videos take several steps per picture.
    public sealed class StepPlan
    {
        public const int LowestStepRate = 240;

        private const double MsPerSecond = 1000.0;

        public StepPlan(int framesPerSecond, int subframes)
        {
            Subframes = subframes;
            int pictures = framesPerSecond * subframes;
            StepsPerSubframe =
                (LowestStepRate + pictures - 1) / pictures;
            StepMs = MsPerSecond / (pictures * StepsPerSubframe);
        }

        public int Subframes { get; }

        public int StepsPerSubframe { get; }

        public double StepMs { get; }

        public int StepsPerFrame => StepsPerSubframe * Subframes;
    }
}
