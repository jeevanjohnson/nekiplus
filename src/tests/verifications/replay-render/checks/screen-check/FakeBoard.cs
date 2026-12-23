using System;
using System.Collections.Generic;
using System.Linq;
using NekiPlus.Runtime;
using NekiPlus.Runtime.Rendering.Client;

namespace ScreenCheck
{
    // Online scores that look like osu!'s, without asking osu!.
    public static class FakeBoard
    {
        public const int Others = 7;

        private const int Ranked = 4;
        private const int AnyMap = 1;

        public static BoardSource For(ReplayFile replay)
        {
            Dictionary<long, double> pp = Enumerable.Range(1, Others)
                .ToDictionary(place => (long)place, place => (place % 4 * 60.0) + 20);
            NekiCalls calls = new NekiCalls(url => url, _ => Lines(replay),
                _ => new[] { "NM" }, work => work(), () => { }, pp);
            FriendRanking friends = new FriendRanking(work => work(),
                new RequestPacer(() => DateTime.UtcNow), _ => { });
            return new BoardSource(new BoardAccess(calls, friends,
                () => new List<Friend>(), AnyMap, Ranked), replay);
        }

        // The last line is the replay itself, which neki+ leaves out.
        private static List<string> Lines(ReplayFile replay)
        {
            List<string> lines = Enumerable.Range(1, Others).Select(place =>
                Line(place, "player " + place, 900_000 / place)).ToList();
            lines.Add(Line(Others + 1, replay.Player, replay.Points));
            return lines;
        }

        private static string Line(int place, string player, int score)
        {
            return $"{place}|{player}|{score}|100|0|1|200|0|0|0|1|0|{place}|{place}|1700000000|1";
        }
    }
}
