using System;
using System.Collections.Generic;

namespace NekiPlus.Runtime.Rendering.Audio
{
    // neki plays its sounds from another thread than the one that mixes.
    public sealed class SoundMixer : IDisposable
    {
        private const int Sides = 2;

        private readonly SoundLibrary library = new SoundLibrary();
        private readonly List<Voice> voices = new List<Voice>();
        private readonly object door = new object();
        private readonly SongVoice song;
        private readonly int rate;
        private long mixedFrames;

        public SoundMixer(int rate, Func<object, byte[]?> readSong)
        {
            this.rate = rate;
            song = new SongVoice(readSong);
        }

        public void Play(int channel)
        {
            lock (door)
            {
                SoundWave? wave = library.OfChannel(channel);
                if (wave == null)
                {
                    return;
                }
                StopLoop(channel);
                voices.Add(new Voice(channel, wave));
            }
        }

        public void Stop(int channel)
        {
            lock (door)
            {
                foreach (Voice voice in voices)
                {
                    if (voice.Channel == channel)
                    {
                        voice.Stop();
                    }
                }
            }
        }

        public void StopAll()
        {
            lock (door)
            {
                voices.Clear();
            }
        }

        public float[] MixUntil(double outputMs, SongPlace? place)
        {
            const double msPerSecond = 1000.0;
            long wanted = (long)Math.Round(outputMs * rate / msPerSecond);
            float[] mix = new float[(wanted - mixedFrames) * Sides];
            mixedFrames = wanted;
            if (place != null)
            {
                song.AddTo(mix, place, rate);
            }
            AddSounds(mix);
            return mix;
        }

        public void Dispose()
        {
            song.Dispose();
        }

        private void AddSounds(float[] mix)
        {
            lock (door)
            {
                foreach (Voice voice in voices)
                {
                    voice.AddTo(mix, VoiceSettings.Of(voice.Channel), rate);
                }
                voices.RemoveAll(voice => voice.HasEnded);
            }
        }

        private void StopLoop(int channel)
        {
            foreach (Voice voice in voices)
            {
                if (voice.Channel == channel && voice.Loops)
                {
                    voice.Stop();
                }
            }
        }
    }
}
