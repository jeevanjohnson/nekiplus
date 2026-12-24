using System;

namespace NekiPlus.Runtime.Notices
{
    public sealed class Notice
    {
        public Notice(NoticeWords words, DateTime arrived)
        {
            Words = words;
            Arrived = arrived;
        }

        public NoticeWords Words { get; internal set; }

        public DateTime Arrived { get; internal set; }

        public bool IsUnread { get; internal set; } = true;

        internal double RaisedMsLeft { get; set; }
    }
}
