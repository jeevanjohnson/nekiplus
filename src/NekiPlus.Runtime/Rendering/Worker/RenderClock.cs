namespace NekiPlus.Runtime.Rendering
{
    public static class RenderClock
    {
        public const double DefaultStepMs = 1000.0 / 60.0;

        private static double now;

        public static double StepMs { get; set; } = DefaultStepMs;

        public static double NowMs => now;

        public static double Tick(double realMs)
        {
            if (!RenderMode.IsExport)
            {
                return realMs;
            }
            now += StepMs;
            return now;
        }

        public static double FrameLimit(double wantedMs)
        {
            return RenderMode.IsExport ? 0.0 : wantedMs;
        }
    }
}
