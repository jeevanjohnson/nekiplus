namespace NekiPlus.Runtime.Rendering
{
    public sealed class TrackPosition
    {
        private double positionMs;
        private double settledAtMs;

        public bool IsPlaying { get; private set; }

        public double At(double nowMs, double rate)
        {
            if (IsPlaying)
            {
                positionMs += (nowMs - settledAtMs) * rate;
            }
            settledAtMs = nowMs;
            return positionMs;
        }

        public void Play(double nowMs, double rate, bool restart)
        {
            At(nowMs, rate);
            if (restart)
            {
                positionMs = 0;
            }
            IsPlaying = true;
        }

        public void Pause(double nowMs, double rate)
        {
            At(nowMs, rate);
            IsPlaying = false;
        }

        public void Seek(double nowMs, double toMs)
        {
            positionMs = toMs;
            settledAtMs = nowMs;
        }

        public void StopAtEnd(double lengthMs)
        {
            if (positionMs >= lengthMs)
            {
                positionMs = lengthMs;
                IsPlaying = false;
            }
        }
    }
}
