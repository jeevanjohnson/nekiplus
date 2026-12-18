namespace NekiPlus.Runtime
{
    // Which map, mode and mods a friend ranking is for, and whether it picks each friend's best pp.
    public sealed class FriendQuestion
    {
        public FriendQuestion(int beatmapId, string mode, string[]? selectedMods, bool byPp)
        {
            BeatmapId = beatmapId;
            Mode = mode;
            SelectedMods = selectedMods;
            ByPp = byPp;
        }

        public int BeatmapId { get; }

        public string Mode { get; }

        public string[]? SelectedMods { get; }

        public bool ByPp { get; }
    }
}
