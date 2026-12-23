using System.Runtime.CompilerServices;

namespace NekiPlus.Runtime.Rendering
{
    public static class VirtualTrack
    {
        private const double FullRate = 100.0;

        private static readonly ConditionalWeakTable<object, TrackPosition>
            Positions = new ConditionalWeakTable<object, TrackPosition>();

        public static double Position(
            object track, double percentRate, double lengthMs)
        {
            TrackPosition position = Positions.GetOrCreateValue(track);
            position.At(RenderClock.NowMs, percentRate / FullRate);
            position.StopAtEnd(lengthMs);
            return position.At(RenderClock.NowMs, percentRate / FullRate);
        }

        public static bool IsPlaying(object track)
        {
            return Positions.GetOrCreateValue(track).IsPlaying;
        }

        public static void Play(
            object track, double percentRate, bool restart)
        {
            Positions.GetOrCreateValue(track).Play(
                RenderClock.NowMs, percentRate / FullRate, restart);
        }

        public static void Pause(object track, double percentRate)
        {
            Positions.GetOrCreateValue(track).Pause(
                RenderClock.NowMs, percentRate / FullRate);
        }

        public static bool Toggle(object track, double percentRate)
        {
            bool wasPlaying = IsPlaying(track);
            if (wasPlaying)
            {
                Pause(track, percentRate);
            }
            else
            {
                Play(track, percentRate, restart: false);
            }
            return wasPlaying;
        }

        public static void Seek(object track, double toMs)
        {
            Positions.GetOrCreateValue(track).Seek(RenderClock.NowMs, toMs);
        }

        public static void RateChanges(object track, double oldPercentRate)
        {
            Positions.GetOrCreateValue(track).At(
                RenderClock.NowMs, oldPercentRate / FullRate);
        }
    }
}
