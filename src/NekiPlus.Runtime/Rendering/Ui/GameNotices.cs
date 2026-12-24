using System;
using NekiPlus.Runtime.Notices;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // What nekiplus tells the player in neki.
    public static class GameNotices
    {
        public static NoticeWords Launched()
        {
            return new NoticeWords(
                "you've successfully launched nekiplus!", NoticeTone.News);
        }

        public static NoticeWords ProfilesComingSoon()
        {
            return new NoticeWords(
                "nekiplus profiles are coming soon", NoticeTone.News);
        }

        public static NoticeWords Downloading()
        {
            return new NoticeWords(
                "downloading the replay", NoticeTone.News)
            {
                Groups = NoticeGroup.Videos,
            };
        }

        public static NoticeWords NoReplay()
        {
            return new NoticeWords(
                "this replay can't be downloaded", NoticeTone.Bad)
            {
                Groups = NoticeGroup.Videos | NoticeGroup.Problems,
            };
        }

        public static NoticeWords Video(RenderTask task, Action openQueue)
        {
            bool isDone = task.State == JobState.Done;
            return new NoticeWords(
                isDone ? "video saved" : "a video failed",
                isDone ? NoticeTone.Good : NoticeTone.Bad)
            {
                Detail = task.Ticket.ShortTitle,
                PicturePath = task.Ticket.PicturePath,
                Does = isDone ? "play" : "see why",
                Press = isDone
                    ? () => VideoActions.Play(task) : openQueue,
                Groups = isDone ? NoticeGroup.Videos
                    : NoticeGroup.Videos | NoticeGroup.Problems,
            };
        }
    }
}
