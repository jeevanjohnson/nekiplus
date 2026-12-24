using System;
using NekiPlus.Runtime.Notices;

namespace NekiPlus.Runtime.Updates
{
    // Looks for a new nekiplus while neki is open, and takes the player
    // through the update in one notice.
    public sealed class GameUpdate
    {
        public static readonly TimeSpan CheckEvery =
            TimeSpan.FromMinutes(30);

        private readonly NoticeList list;
        private readonly Func<string, UpdateRun> send;
        private readonly Func<DateTime> now;
        private readonly Action restart;
        private DateTime nextCheck = DateTime.MinValue;
        private string offered = string.Empty;
        private UpdateRun? check;
        private UpdateRun? download;
        private Notice? notice;
        private int shownPercent;
        private bool isReady;

        public GameUpdate(NoticeList list, Func<string, UpdateRun> send,
            Func<DateTime> now, Action restart)
        {
            this.list = list;
            this.send = send;
            this.now = now;
            this.restart = restart;
        }

        // Known while the update downloads.
        public double? Share => download?.Share;

        public void Update(bool mayCheck)
        {
            if (check?.IsOver == true)
            {
                Offer(check.Version);
                check = null;
            }
            if (download != null)
            {
                Follow(download);
                return;
            }
            if (mayCheck && !isReady && check == null
                && now() >= nextCheck)
            {
                nextCheck = now() + CheckEvery;
                check = send(LauncherLink.FindUpdate);
            }
        }

        private void Offer(string version)
        {
            if (version.Length == 0 || version == offered
                || download != null || isReady)
            {
                return;
            }
            offered = version;
            Show(UpdateWords.Offer(version, Install));
        }

        private void Install()
        {
            if (download != null)
            {
                return;
            }
            shownPercent = 0;
            download = send(LauncherLink.GetUpdate);
            list.Update(notice!, UpdateWords.Loading(0));
        }

        private void Follow(UpdateRun run)
        {
            const int full = 100;
            if (run.IsOver)
            {
                download = null;
                isReady = run.IsDone;
                Show(run.IsDone ? UpdateWords.Ready(restart)
                    : UpdateWords.Failed(Install));
                return;
            }
            int percent = (int)(run.Share * full);
            if (percent != shownPercent)
            {
                shownPercent = percent;
                list.Update(notice!, UpdateWords.Loading(run.Share));
            }
        }

        private void Show(NoticeWords words)
        {
            if (notice == null)
            {
                notice = list.Add(words);
                return;
            }
            list.AddAgain(notice, words);
        }
    }
}
