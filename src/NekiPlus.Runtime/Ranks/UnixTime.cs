using System;

namespace NekiPlus.Runtime.Ranks
{
    internal static class UnixTime
    {
        public static long Of(DateTime utc)
        {
            return new DateTimeOffset(utc).ToUnixTimeSeconds();
        }
    }
}
