using System;
using System.Reflection;
using NekiPlus.Runtime.Rendering.Audio;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Makes the music quieter while the notices panel is open. neki sets
    // the same volume when the player turns the knob, so a value that is
    // not from here is the new full one.
    public sealed class MusicDimmer
    {
        private const float QuietShare = 0.4f;
        private const float SameVolume = 0.0001f;
        private const float Untouched = -1f;

        private readonly FieldInfo track;
        private readonly MethodInfo channel;
        private readonly Glide share = new Glide(1f);
        private float full;
        private float written = Untouched;

        public MusicDimmer(GameMembers members)
        {
            track = members.Field("currentTrack");
            channel = members.Method("trackChannel");
        }

        public void Update(bool isQuiet)
        {
            float now = share.To(isQuiet ? QuietShare : 1f);
            if (now == 1f && written == Untouched)
            {
                return;
            }
            bool isHeard = Channel() is int music
                && Write(music, now);
            if (!isHeard || now == 1f)
            {
                written = Untouched;
            }
        }

        private int? Channel()
        {
            return track.GetValue(null) is object current
                && channel.DeclaringType!.IsInstanceOfType(current)
                ? (int)channel.Invoke(current, null)! : (int?)null;
        }

        private bool Write(int music, float now)
        {
            if (!Bass.BASS_ChannelGetAttribute(
                music, Bass.Volume, out float heard))
            {
                return false;
            }
            if (Math.Abs(heard - written) > SameVolume)
            {
                full = heard;
            }
            written = full * now;
            return Bass.BASS_ChannelSetAttribute(
                music, Bass.Volume, written);
        }
    }
}
