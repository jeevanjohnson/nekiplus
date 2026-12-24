using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class NoticeOptions : IOptionGroup
    {
        private const string Previews = "show previews";
        private const string PreviewHint = "off: new ones go straight to"
            + " the panel, only the number goes up.";
        private const string Sound = "play a sound";
        private const float PreviewUnits = 52f;
        private const float SoundUnits = 30f;

        private readonly LiveSettings live;

        public NoticeOptions(LiveSettings live)
        {
            this.live = live;
        }

        public string Title => "notifications";

        public string Words =>
            Title + " " + Previews + " " + PreviewHint + " " + Sound;

        public float RowUnits => PreviewUnits + SoundUnits;

        public string Shown => live.Text(LiveSettings.PreviewsKey)
            + live.Text(LiveSettings.SoundKey);

        public void Paint(OptionRows rows)
        {
            rows.Switch(PreviewUnits, Previews, PreviewHint,
                LiveSettings.PreviewsKey);
            rows.Switch(SoundUnits, Sound, string.Empty,
                LiveSettings.SoundKey);
        }
    }
}
