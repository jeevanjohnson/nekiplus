using System.Collections.Generic;
using System.Diagnostics;
using NekiPlus.Runtime.Rendering.Audio;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering
{
    // Mixes what the preview plays a second time, without playing it, to
    // measure how loud the video will be.
    public sealed class PreviewMeter
    {
        private const int Rate = 44100;
        private const double LeastChunkMs = 20.0;
        private const long ReportEveryMs = 100;

        private readonly SoundMixer mixer =
            new SoundMixer(Rate, GameView.SongFile);
        private readonly LoudnessMeter meter = new LoudnessMeter(Rate);
        private readonly Stopwatch playClock = new Stopwatch();
        private readonly Stopwatch reportClock = Stopwatch.StartNew();
        private readonly Dictionary<string, int> volumes =
            new Dictionary<string, int>();
        private double mixedMs;

        public void Step(SongPlace? song)
        {
            SoundLog.Listener ??= mixer;
            if (song == null || !song.IsPlaying)
            {
                Rest();
                return;
            }
            playClock.Start();
            double now = playClock.Elapsed.TotalMilliseconds;
            if (now - mixedMs < LeastChunkMs)
            {
                return;
            }
            mixedMs = now;
            meter.Add(mixer.MixUntil(now, song));
            if (reportClock.ElapsedMilliseconds >= ReportEveryMs)
            {
                reportClock.Restart();
                WorkerReport.Sound(meter.Reading);
            }
        }

        public void Cut()
        {
            mixer.StopAll();
        }

        // Another volume makes another video, so measuring starts over.
        public void Change(string setting, int value)
        {
            bool isNew = !volumes.TryGetValue(setting, out int before)
                || before != value;
            if (isNew && WorkerSettings.IsVolume(setting))
            {
                volumes[setting] = value;
                meter.Reset();
            }
        }

        private void Rest()
        {
            if (playClock.IsRunning)
            {
                playClock.Stop();
                WorkerReport.Sound(meter.Reading.Still());
            }
        }
    }
}
