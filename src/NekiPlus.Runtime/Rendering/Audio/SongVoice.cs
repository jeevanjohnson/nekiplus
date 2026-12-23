using System;

namespace NekiPlus.Runtime.Rendering.Audio
{
    public sealed class SongVoice : IDisposable
    {
        private const double JumpMs = 30.0;
        private const double MsPerSecond = 1000.0;
        private const float FullRate = 100f;

        private readonly Func<object, byte[]?> readSong;
        private object? track;
        private float tempo;
        private SongDecoder? decoder;
        private double placeMs;

        public SongVoice(Func<object, byte[]?> readSong)
        {
            this.readSong = readSong;
        }

        public void AddTo(float[] mix, SongPlace song, int outputRate)
        {
            Follow(song);
            if (decoder == null || !song.IsPlaying)
            {
                return;
            }
            double wantedMs = song.PositionMs;
            if (Math.Abs(wantedMs - placeMs) > JumpMs)
            {
                decoder.Seek(wantedMs);
                placeMs = wantedMs;
            }
            float frequency = Bass.Attribute(
                song.Channel, Bass.Frequency, decoder.Frequency);
            float volume = Bass.Attribute(song.Channel, Bass.Volume, 1f);
            decoder.AddTo(mix, frequency / outputRate, volume);
            double lengthMs = mix.Length / 2 * MsPerSecond / outputRate;
            placeMs += lengthMs * song.Rate;
        }

        public void Dispose()
        {
            decoder?.Dispose();
            decoder = null;
        }

        private void Follow(SongPlace song)
        {
            float wanted = Bass.Attribute(song.Channel, Bass.Tempo, 0f);
            bool same = ReferenceEquals(track, song.Track)
                && Math.Abs(tempo - wanted) < 1f / FullRate;
            if (same)
            {
                return;
            }
            Dispose();
            track = song.Track;
            tempo = wanted;
            placeMs = 0;
            byte[]? file = readSong(song.Track);
            decoder = file == null ? null : new SongDecoder(file, tempo);
        }
    }
}
