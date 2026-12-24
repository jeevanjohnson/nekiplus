using System.Reflection;
using NekiPlus.Runtime.Notices;
using NekiPlus.Runtime.Rendering.Audio;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Plays through neki, so it is as loud as neki's own effects.
    public sealed class NoticeSound
    {
        private const int AtOnce = 1;
        private const int FullVolume = 100;

        private readonly MethodInfo play;
        private int sample;

        public NoticeSound(GameMembers members)
        {
            play = members.Method("playSample");
        }

        public void Play()
        {
            if (!IsLoaded())
            {
                byte[] wave = BubbleSound.Wave();
                sample = Bass.BASS_SampleLoad(
                    true, wave, 0, wave.Length, AtOnce, 0);
            }
            if (sample != 0)
            {
                play.Invoke(null, new object[]
                {
                    sample, FullVolume, 0f, false, 1f, false,
                });
            }
        }

        // Another sound card makes neki start its sound system again, and
        // every loaded sound is gone.
        private bool IsLoaded()
        {
            return sample != 0 && Bass.BASS_SampleGetInfo(sample, out _);
        }
    }
}
