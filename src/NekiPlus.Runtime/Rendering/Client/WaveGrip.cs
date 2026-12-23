namespace NekiPlus.Runtime.Rendering.Client
{
    // Decides which handle the mouse is on. The Start label sits right of
    // its line and the End label left of it, so they never cover each other
    // while the clip is wide enough for both.
    public sealed class WaveGrip
    {
        private readonly float labelWidth;
        private readonly float reach;

        public WaveGrip(float labelWidth, float reach)
        {
            this.labelWidth = labelWidth;
            this.reach = reach;
        }

        public WaveHandle At(
            float mouse, float start, float end, bool isOnLabels)
        {
            float width = isOnLabels ? labelWidth : reach;
            bool onStart = mouse >= start - reach && mouse <= start + width;
            bool onEnd = mouse >= end - width && mouse <= end + reach;
            if (onStart && onEnd)
            {
                return mouse - start <= end - mouse
                    ? WaveHandle.Start : WaveHandle.End;
            }
            if (onStart)
            {
                return WaveHandle.Start;
            }
            return onEnd ? WaveHandle.End : WaveHandle.None;
        }
    }
}
