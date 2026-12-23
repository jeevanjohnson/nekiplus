using System.Collections.Generic;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Client
{
    // Lands a moment before the mistake, so the player sees it happen.
    public static class MistakeJump
    {
        public const int LeadMs = 700;

        // While a replay plays, going back twice must pass the last one.
        private const int BackRoomMs = 600;

        public static int? Next(IEnumerable<int> mistakes, int nowMs)
        {
            return Landings(mistakes)
                .Where(time => time > nowMs + 1)
                .Select(time => (int?)time).Min();
        }

        public static int? Previous(IEnumerable<int> mistakes, int nowMs)
        {
            return Landings(mistakes)
                .Where(time => time < nowMs - BackRoomMs)
                .Select(time => (int?)time).Max();
        }

        private static IEnumerable<int> Landings(IEnumerable<int> mistakes)
        {
            return mistakes.Select(
                time => time < LeadMs ? 0 : time - LeadMs);
        }
    }
}
