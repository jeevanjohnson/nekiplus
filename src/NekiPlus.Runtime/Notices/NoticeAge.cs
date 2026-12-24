using System;

namespace NekiPlus.Runtime.Notices
{
    public static class NoticeAge
    {
        public static string Of(TimeSpan passed)
        {
            if (passed.TotalMinutes < 1)
            {
                return "now";
            }
            return passed.TotalHours < 1
                ? (int)passed.TotalMinutes + " min"
                : (int)passed.TotalHours + " h";
        }
    }
}
