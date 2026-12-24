namespace NekiPlus.Runtime.Pictures
{
    // Which frame of a gif shows, and from when to when.
    public readonly struct GifMoment
    {
        public GifMoment(int frame, long starts, long ends)
        {
            Frame = frame;
            Starts = starts;
            Ends = ends;
        }

        public int Frame { get; }

        public long Starts { get; }

        public long Ends { get; }
    }
}
