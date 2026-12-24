using System;
using System.IO;
using NekiPlus.Runtime.Notices;
using NekiPlus.Runtime.Rendering.Client;
using NekiPlus.Runtime.Updates;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Watches for what the player should hear about: the launch, videos
    // that end and new versions of nekiplus.
    public sealed class NoticeNews
    {
        private readonly GameControls game;
        private readonly RenderQueue queue;
        private readonly NoticeList list;
        private readonly Action openQueue;
        private readonly GameUpdate? update;
        private RenderTask? lastEnded;

        public NoticeNews(GameControls game, RenderQueue queue,
            NoticeList list, Action openQueue, Action<Action> restart)
        {
            this.game = game;
            this.queue = queue;
            this.list = list;
            this.openQueue = openQueue;
            string launcher = Setting(LauncherLink.ExePathName);
            if (File.Exists(launcher))
            {
                LauncherOrders orders = new LauncherOrders(launcher);
                update = new GameUpdate(list, orders.Send,
                    () => DateTime.UtcNow, () => restart(orders.Restart));
            }
            list.Add(Welcome());
        }

        public NoticeWork? Work => queue.Current is RenderTask task
            ? new NoticeWork("video", task.Share)
            : update?.Share is double share
                ? new NoticeWork("update", share) : null;

        public void Update(bool seesVideos)
        {
            if (queue.LastEnded is RenderTask ended && ended != lastEnded)
            {
                lastEnded = ended;
                NoticeWords words = GameNotices.Video(ended, openQueue);
                if (seesVideos)
                {
                    list.AddRead(words);
                }
                else
                {
                    list.Add(words);
                }
            }
            update?.Update(!game.IsInGameplay && !game.IsFullyOffline);
        }

        // neki can start itself again. The new version is news only once.
        private static NoticeWords Welcome()
        {
            string version = Setting(LauncherLink.UpdatedToName);
            Environment.SetEnvironmentVariable(
                LauncherLink.UpdatedToName, null);
            return version.Length == 0 ? GameNotices.Launched()
                : UpdateWords.Updated(version, () => PageLink.Open(
                    LauncherLink.ReleasePage(version)));
        }

        private static string Setting(string name)
        {
            return Environment.GetEnvironmentVariable(name)
                ?? string.Empty;
        }
    }
}
