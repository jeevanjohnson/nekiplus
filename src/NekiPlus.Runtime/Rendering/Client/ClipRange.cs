using System;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class ClipRange
    {
        private const int ShortestMs = 1000;

        public ClipRange(int lengthMs)
        {
            LengthMs = lengthMs;
            EndMs = lengthMs;
        }

        public int LengthMs { get; private set; }

        public int StartMs { get; private set; }

        public int EndMs { get; private set; }

        public bool IsWhole => StartMs == 0 && EndMs == LengthMs;

        public string Text => TimeText.Clock(StartMs)
            + " to " + TimeText.Clock(EndMs);

        public void SetStart(int songMs)
        {
            StartMs = Within(songMs, 0, EndMs - ShortestMs);
        }

        public void SetEnd(int songMs)
        {
            EndMs = Within(songMs, StartMs + ShortestMs, LengthMs);
        }

        public void Reset()
        {
            StartMs = 0;
            EndMs = LengthMs;
        }

        public void SetLength(int lengthMs)
        {
            bool wasWhole = IsWhole;
            LengthMs = lengthMs;
            if (wasWhole)
            {
                Reset();
            }
            else
            {
                SetEnd(EndMs);
            }
        }

        public static int Within(int value, int least, int most)
        {
            return Math.Max(least, Math.Min(most, value));
        }
    }
}
