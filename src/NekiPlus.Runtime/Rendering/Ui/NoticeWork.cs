namespace NekiPlus.Runtime.Rendering.Ui
{
    // Something that takes a while: a video that renders, or an update
    // that downloads.
    public sealed class NoticeWork
    {
        private const double FullPercent = 100.0;

        public NoticeWork(string name, double share)
        {
            Name = name;
            Share = share;
        }

        public string Name { get; }

        public double Share { get; }

        public string Percent => (int)(Share * FullPercent) + "%";

        public string Text => Name + " " + Percent;
    }
}
