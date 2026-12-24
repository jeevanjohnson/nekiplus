using System;
using System.Collections.Generic;
using System.Linq;

namespace NekiPlus.Runtime.Notices
{
    // Every notice since neki opened, the newest first. Some screens have no
    // room for notices: those that come then wait until there is.
    public sealed class NoticeList
    {
        public const int MostInView = 3;
        public const double RaisedMs = 6000;

        private readonly List<Notice> shown = new List<Notice>();
        private readonly List<Notice> waiting = new List<Notice>();
        private readonly Func<DateTime> now;
        private bool hasArrival;

        public NoticeList()
            : this(() => DateTime.Now)
        {
        }

        public NoticeList(Func<DateTime> now)
        {
            this.now = now;
        }

        // Without previews nothing is raised, only the number goes up.
        public bool HasPreviews { get; set; } = true;

        public int Unread => shown.Count(notice => notice.IsUnread);

        public bool HasRaised => shown.Any(IsRaised);

        // Goes up with every change, so a painted list knows it is old.
        public int Changes { get; private set; }

        public Notice Add(NoticeWords words)
        {
            Notice notice = new Notice(words, now());
            waiting.Add(notice);
            return notice;
        }

        // For something the player has just seen happen.
        public void AddRead(NoticeWords words)
        {
            shown.Insert(0, new Notice(words, now()) { IsUnread = false });
            Changes++;
        }

        // The same notice goes on with other words, where it is.
        public void Update(Notice notice, NoticeWords words)
        {
            notice.Words = words;
            Changes++;
        }

        // Its next step is news again.
        public void AddAgain(Notice notice, NoticeWords words)
        {
            Remove(notice);
            notice.Words = words;
            notice.Arrived = now();
            notice.IsUnread = true;
            waiting.Add(notice);
        }

        // There is room now. The bell never raises any.
        public void LetIn(bool raises)
        {
            if (waiting.Count == 0)
            {
                return;
            }
            waiting.ForEach(notice => shown.Insert(0, notice));
            if (raises && HasPreviews)
            {
                shown.Where(notice => waiting.Contains(notice)
                    || IsRaised(notice)).ToList()
                    .ForEach(notice => notice.RaisedMsLeft = RaisedMs);
            }
            waiting.Clear();
            hasArrival = true;
            Changes++;
        }

        // Several that come in together are one arrival.
        public bool TakeArrival()
        {
            bool had = hasArrival;
            hasArrival = false;
            return had;
        }

        public void Pass(double milliseconds)
        {
            bool wasRaised = HasRaised;
            shown.ForEach(notice => notice.RaisedMsLeft =
                Math.Max(0, notice.RaisedMsLeft - milliseconds));
            if (HasRaised != wasRaised)
            {
                Changes++;
            }
        }

        // The raised ones, or all unread ones while the mouse is on them.
        public IReadOnlyList<Notice> InView(bool isHeld)
        {
            bool onlyRaised = HasRaised && !isHeld;
            return shown
                .Where(notice => onlyRaised
                    ? IsRaised(notice) : notice.IsUnread)
                .Take(MostInView)
                .ToList();
        }

        public IReadOnlyList<Notice> Of(NoticeGroup group)
        {
            return shown.Where(notice => IsIn(notice, group)).ToList();
        }

        public void Press(Notice notice)
        {
            if (!notice.Words.GoesOn)
            {
                Read(notice);
            }
            notice.Words.Press?.Invoke();
        }

        public void Read(Notice notice)
        {
            notice.IsUnread = false;
            Changes++;
        }

        public void ReadAll()
        {
            shown.ForEach(Read);
        }

        public void Remove(Notice notice)
        {
            shown.Remove(notice);
            waiting.Remove(notice);
            Changes++;
        }

        public void Clear(NoticeGroup group)
        {
            shown.RemoveAll(notice => IsIn(notice, group));
            Changes++;
        }

        private bool IsRaised(Notice notice)
        {
            return HasPreviews && notice.IsUnread
                && (notice.Words.Stays || notice.RaisedMsLeft > 0);
        }

        private static bool IsIn(Notice notice, NoticeGroup group)
        {
            return group == NoticeGroup.None
                || (notice.Words.Groups & group) != 0;
        }
    }
}
