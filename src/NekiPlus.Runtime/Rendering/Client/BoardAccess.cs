using System;
using System.Collections.Generic;

namespace NekiPlus.Runtime.Rendering.Client
{
    // What it takes to ask osu! about the map of one replay.
    public sealed class BoardAccess
    {
        public BoardAccess(NekiCalls calls, FriendRanking friendRanking,
            Func<List<Friend>> friends, int beatmapId, int mapStatus)
        {
            Calls = calls;
            FriendRanking = friendRanking;
            Friends = friends;
            BeatmapId = beatmapId;
            Status = mapStatus;
        }

        public NekiCalls Calls { get; }

        public FriendRanking FriendRanking { get; }

        public Func<List<Friend>> Friends { get; }

        public int BeatmapId { get; }

        public bool HasScores => MapStatus.HasLeaderboard(Status, BeatmapId);

        public bool GivesPp => MapStatus.GivesPp(Status);

        private int Status { get; }
    }
}
