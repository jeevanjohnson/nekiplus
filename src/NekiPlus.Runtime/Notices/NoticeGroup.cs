using System;

namespace NekiPlus.Runtime.Notices
{
    // The panel's filters. A notice can be in more than one.
    [Flags]
    public enum NoticeGroup
    {
        None = 0,
        Scores = 1,
        Videos = 2,
        Problems = 4,
    }
}
