using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// The song select leaderboard's extra rankings: Global (pp) and the four Friend rankings.
public static class RankingsPatch
{
    public static void Apply(Weaver weaver)
    {
        ModuleDefMD module = weaver.Module;
        RuntimeCalls calls = new RuntimeCalls(weaver);
        SongSelectParts songSelect = SongSelectParts.Find(module);
        LeaderboardParts leaderboard = LeaderboardParts.Find(songSelect);
        RowParts row = RowParts.Find(songSelect, leaderboard);
        PersonalBestParts best = PersonalBestParts.Find(songSelect, leaderboard, row);
        OnlineFetchParts fetch = OnlineFetchParts.Find(module);
        FieldDef ppByScoreId = NekiScorePatch.FindPpByScoreId(module);
        NekiSetting rankingByPp = NekiSetting.Add(weaver, NekiSetting.RankingByPpKey, startsOn: false);
        NekiSetting rankingFriends = NekiSetting.Add(weaver, NekiSetting.RankingFriendsKey, startsOn: false);
        NekiSetting showScore = NekiSetting.Add(weaver, NekiSetting.ShowScoreOnPpBoardsKey, startsOn: true);

        weaver.Patch("neki scores", () =>
            NekiScorePatch.Apply(weaver, leaderboard, row, best, ppByScoreId));
        NekiHelpers helpers = weaver.Patch("neki helpers", () =>
            NekiHelpersPatch.Apply(weaver, fetch, songSelect, best, ppByScoreId));
        weaver.Patch("row text", () =>
            RowTextPatch.Apply(weaver, calls, leaderboard, row, showScore));
        Instruction arranged = weaver.Patch("pp order", () =>
            PpOrderPatch.Apply(weaver, calls, songSelect, leaderboard, rankingByPp, ppByScoreId));
        weaver.Patch("personal best", () => PersonalBestPatch.Apply(
            weaver, calls, songSelect, leaderboard, best, rankingByPp, ppByScoreId, arranged));
        weaver.Patch("leaderboard note", () => LeaderboardNotePatch.Apply(
            weaver, calls, songSelect, leaderboard, row, fetch, rankingByPp, rankingFriends));
        weaver.Patch("ranking menu", () => RankingDropdownPatch.Apply(
            weaver, songSelect, leaderboard, fetch, rankingByPp, rankingFriends));
        weaver.Patch("fetched ranking", () => FetchedRankingPatch.Apply(
            weaver, calls, songSelect, leaderboard, helpers, rankingByPp, rankingFriends));
        weaver.Patch("friend fetch", () => FriendFetchPatch.Apply(
            weaver, fetch, leaderboard, helpers, rankingByPp, rankingFriends));
        weaver.Patch("friend colour", () =>
            FriendColourPatch.Apply(weaver, songSelect, row, helpers, rankingFriends));
        weaver.Patch("friends link", () => FriendsLinkPatch.Apply(weaver, helpers, songSelect));
        TypeDef profiles = weaver.Patch("friend profiles", () =>
            FriendProfilePatch.Apply(weaver, helpers));
        weaver.Patch("profile switch", () =>
            ProfileSwitchPatch.Apply(weaver, profiles, fetch, helpers.ReloadLeaderboard));
        weaver.Patch("deleted scores", () => DeletedScorePatch.Apply(
            weaver, leaderboard, DeletedScoreParts.Find(leaderboard, best, profiles), helpers.ReloadLeaderboard));
        weaver.Patch("backup rank", () => BackupRankPatch.Apply(weaver, helpers));
        weaver.Patch("map place", () => MapPlacePatch.Apply(
            weaver, songSelect, leaderboard, row, fetch, helpers, rankingByPp, rankingFriends));
        weaver.Patch("options", () => OptionsPatch.Apply(weaver, calls, showScore));
        weaver.Patch("score links", () => ScoreLinksPatch.Apply(weaver, leaderboard.ScoreType));
        weaver.Patch("in-game scoreboard", () => InGameScoreboardPatch.Apply(
            weaver, songSelect, leaderboard, rankingByPp, showScore, ppByScoreId));
    }
}
