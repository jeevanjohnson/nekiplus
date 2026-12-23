namespace NekiPlus.Runtime.Rendering.Client
{
    public readonly struct SongSpan
    {
        public SongSpan(int startMs, int endMs)
        {
            StartMs = startMs;
            EndMs = endMs;
        }

        public int StartMs { get; }

        public int EndMs { get; }

        public int LengthMs => EndMs - StartMs;
    }
}
