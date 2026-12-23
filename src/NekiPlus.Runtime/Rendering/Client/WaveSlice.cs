namespace NekiPlus.Runtime.Rendering.Client
{
    // The part of one level that is on screen, counted in its moments.
    public readonly struct WaveSlice
    {
        public WaveSlice(WaveLevel level, float first, float moments)
        {
            Level = level;
            First = first;
            Moments = moments;
        }

        public WaveLevel Level { get; }

        public float First { get; }

        public float Moments { get; }
    }
}
