using System;

namespace NekiPlus.Runtime.Notices
{
    // What a notice says and does. Without a press it only goes away.
    public sealed class NoticeWords
    {
        public NoticeWords(string title, NoticeTone tone)
        {
            Title = title;
            Tone = tone;
        }

        public string Title { get; }

        public NoticeTone Tone { get; }

        public string Detail { get; set; } = string.Empty;

        // The short word for what a click does.
        public string Does { get; set; } = string.Empty;

        public Action? Press { get; set; }

        public NoticeGroup Groups { get; set; }

        public string PicturePath { get; set; } = string.Empty;

        // Keeps the border raised until it is read.
        public bool Stays { get; set; }

        // From 0 to 1 while something is being loaded.
        public double? Share { get; set; }

        // Pressing it does not mark it as read, because it goes on.
        public bool GoesOn { get; set; }
    }
}
