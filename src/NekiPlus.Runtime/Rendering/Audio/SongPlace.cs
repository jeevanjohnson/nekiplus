namespace NekiPlus.Runtime.Rendering.Audio
{
    public sealed class SongPlace
    {
        public SongPlace(object track, int channel, double positionMs,
            double rate, bool isPlaying)
        {
            Track = track;
            Channel = channel;
            PositionMs = positionMs;
            Rate = rate;
            IsPlaying = isPlaying;
        }

        public object Track { get; }

        public int Channel { get; }

        public double PositionMs { get; }

        public double Rate { get; }

        public bool IsPlaying { get; }
    }
}
