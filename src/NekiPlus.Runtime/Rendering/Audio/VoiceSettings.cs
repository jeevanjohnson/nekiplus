namespace NekiPlus.Runtime.Rendering.Audio
{
    public readonly struct VoiceSettings
    {
        public VoiceSettings(float volume, float pan, float frequency)
        {
            Volume = volume;
            Pan = pan;
            Frequency = frequency;
        }

        public float Volume { get; }

        public float Pan { get; }

        public float Frequency { get; }

        public static VoiceSettings Of(int channel)
        {
            const float usualFrequency = 44100f;
            return new VoiceSettings(
                Bass.Attribute(channel, Bass.Volume, 1f),
                Bass.Attribute(channel, Bass.Pan, 0f),
                Bass.Attribute(channel, Bass.Frequency, usualFrequency));
        }
    }
}
