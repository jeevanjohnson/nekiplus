namespace NekiPlus.Runtime.Rendering.Client
{
    public readonly struct WaveLevel
    {
        public WaveLevel(int firstRow, int moments)
        {
            FirstRow = firstRow;
            Moments = moments;
        }

        public int FirstRow { get; }

        public int Moments { get; }
    }
}
