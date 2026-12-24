using System.Drawing;
using NekiPlus.Runtime.Notices;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public static class NoticeColours
    {
        private const int EdgeAlpha = 122;

        public static Color Of(NoticeTone tone)
        {
            switch (tone)
            {
                case NoticeTone.Good:
                    return Theme.Good;
                case NoticeTone.Warning:
                    return Theme.Warn;
                case NoticeTone.Bad:
                    return Theme.Bad;
                default:
                    return Theme.Accent;
            }
        }

        public static Color Edge(NoticeTone tone)
        {
            return Color.FromArgb(EdgeAlpha, Of(tone));
        }
    }
}
