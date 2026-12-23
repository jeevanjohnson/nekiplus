using System;

namespace NekiPlus.Runtime.Rendering.Audio
{
    public sealed class Voice
    {
        private readonly SoundWave wave;
        private double place;

        public Voice(int channel, SoundWave wave)
        {
            Channel = channel;
            this.wave = wave;
            HasEnded = wave.Length == 0;
        }

        public int Channel { get; }

        public bool Loops => wave.Loops;

        public bool HasEnded { get; private set; }

        public void Stop()
        {
            HasEnded = true;
        }

        public void AddTo(
            float[] mix, VoiceSettings settings, int outputRate)
        {
            double step = settings.Frequency / outputRate;
            float leftGain = settings.Volume * Math.Min(1f, 1f - settings.Pan);
            float rightGain =
                settings.Volume * Math.Min(1f, 1f + settings.Pan);
            for (int index = 0; index < mix.Length && !HasEnded; index += 2)
            {
                (float left, float right) = wave.At(place);
                mix[index] += left * leftGain;
                mix[index + 1] += right * rightGain;
                Move(step);
            }
        }

        private void Move(double step)
        {
            place += step;
            if (place < wave.Length)
            {
                return;
            }
            if (wave.Loops)
            {
                place %= wave.Length;
            }
            else
            {
                HasEnded = true;
            }
        }
    }
}
