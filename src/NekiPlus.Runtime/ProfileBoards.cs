using System;
using System.Collections.Generic;

namespace NekiPlus.Runtime
{
    // An online list has the player's own score mixed in, so it is only right for the profile it was fetched for.
    // Each profile gets its own number, which keeps one profile's lists from being reused for another.
    public static class ProfileBoards
    {
        private const int ProfileOffset = 1000;

        private static readonly Dictionary<string, int> Numbers =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public static int Tag(int fetchedAs, string? profile)
        {
            return fetchedAs + NumberOf(profile ?? string.Empty) * ProfileOffset;
        }

        private static int NumberOf(string profile)
        {
            lock (Numbers)
            {
                if (!Numbers.TryGetValue(profile, out int number))
                {
                    number = Numbers.Count;
                    Numbers[profile] = number;
                }
                return number;
            }
        }
    }
}
