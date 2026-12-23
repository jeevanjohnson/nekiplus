namespace NekiPlus.Runtime.Rendering
{
    public static class SoundLog
    {
        public static Audio.SoundMixer? Listener { get; set; }

        public static void Played(int channel)
        {
            Listener?.Play(channel);
        }

        public static void Stopped(int channel)
        {
            Listener?.Stop(channel);
        }
    }
}
