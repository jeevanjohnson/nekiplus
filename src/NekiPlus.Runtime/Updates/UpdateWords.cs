using System;
using NekiPlus.Runtime.Notices;

namespace NekiPlus.Runtime.Updates
{
    public static class UpdateWords
    {
        public static NoticeWords Offer(string version, Action install)
        {
            return new NoticeWords(
                "nekiplus " + version + " is out", NoticeTone.News)
            {
                Detail = "click to update",
                Does = "update",
                Press = install,
                GoesOn = true,
            };
        }

        public static NoticeWords Loading(double share)
        {
            return new NoticeWords("updating nekiplus", NoticeTone.News)
            {
                Detail = "you can keep playing",
                Share = share,
                GoesOn = true,
            };
        }

        public static NoticeWords Ready(Action restart)
        {
            return new NoticeWords("update downloaded", NoticeTone.Good)
            {
                Detail = "click to restart",
                Does = "restart",
                Press = restart,
                Stays = true,
                GoesOn = true,
            };
        }

        public static NoticeWords Failed(Action retry)
        {
            return new NoticeWords(
                "the update failed to download", NoticeTone.Bad)
            {
                Detail = "click to try again",
                Does = "try again",
                Press = retry,
                Groups = NoticeGroup.Problems,
                GoesOn = true,
            };
        }

        public static NoticeWords Updated(
            string version, Action openRelease)
        {
            return new NoticeWords(
                "nekiplus is now " + version, NoticeTone.Good)
            {
                Detail = "click to see what's new",
                Does = "what's new",
                Press = openRelease,
            };
        }
    }
}
