using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// The song select leaderboard's extra rankings: Global (pp) and the four Friend rankings.
public static class RankingsPatch
{
    public static void Apply(ModuleDefMD module, ModuleDefMD runtime)
    {
        RuntimeCalls calls = RuntimeCalls.Import(module, runtime);
        SongSelectParts songSelect = SongSelectParts.Find(module);
        LeaderboardParts leaderboard = LeaderboardParts.Find(songSelect);
        RowParts row = RowParts.Find(songSelect, leaderboard);
        PersonalBestParts best = PersonalBestParts.Find(songSelect, leaderboard, row);
        OnlineFetchParts fetch = OnlineFetchParts.Find(module);
        FieldDef ppByScoreId = NekiScorePatch.FindPpByScoreId(module);
        NekiSetting rankingByPp = NekiSetting.Add(module, NekiSetting.RankingByPpKey, startsOn: false);
        NekiSetting rankingFriends = NekiSetting.Add(module, NekiSetting.RankingFriendsKey, startsOn: false);
        NekiSetting showScore = NekiSetting.Add(module, NekiSetting.ShowScoreOnPpBoardsKey, startsOn: true);

        NekiScorePatch.Apply(module, runtime, leaderboard, row, best, ppByScoreId);
        NekiHelpers helpers = NekiHelpersPatch.Apply(module, runtime, fetch, songSelect, best, ppByScoreId);
        RowTextPatch.Apply(calls, leaderboard, row, showScore);
        Instruction arranged = PpOrderPatch.Apply(calls, songSelect, leaderboard, rankingByPp, ppByScoreId);
        PersonalBestPatch.Apply(module, calls, songSelect, leaderboard, best, rankingByPp, ppByScoreId, arranged);
        LeaderboardNotePatch.Apply(module, calls, songSelect, leaderboard, row, fetch, rankingByPp, rankingFriends);
        RankingDropdownPatch.Apply(module, calls, songSelect, leaderboard, fetch, rankingByPp, rankingFriends);
        FetchedRankingPatch.Apply(calls, songSelect, leaderboard, helpers, rankingByPp, rankingFriends);
        FriendFetchPatch.Apply(module, runtime, fetch, leaderboard, helpers, rankingByPp, rankingFriends);
        FriendColourPatch.Apply(module, runtime, songSelect, row, helpers, rankingFriends);
        FriendPanelTypes panel = FriendPanelPatch.Apply(
            module, runtime, helpers, row);
        TypeDef profiles = FriendProfilePatch.Apply(module, runtime, helpers);
        ProfileSwitchPatch.Apply(profiles, fetch, helpers.ReloadLeaderboard);
        DeletedScoreParts deleted = DeletedScoreParts.Find(leaderboard, best, profiles);
        DeletedScorePatch.Apply(module, leaderboard, deleted, helpers.ReloadLeaderboard);
        OptionsPatch.Apply(module, calls, showScore);
        ScoreLinksPatch.Apply(module, runtime, leaderboard.ScoreType);
        InGameScoreboardPatch.Apply(module, runtime, songSelect, leaderboard, rankingByPp, showScore, ppByScoreId);

        FixBranchSizes(songSelect.SongSelect);
        FixBranchSizes(best.PickBest.DeclaringType);
        FixBranchSizes(rankingByPp.Field.DeclaringType);
        FixBranchSizes(fetch.Fetch.DeclaringType);
        FixBranchSizes(fetch.ApiClient);
        FixBranchSizes(leaderboard.ScoreType);
        FixBranchSizes(panel.Profile);
        FixBranchSizes(panel.Profile.BaseType.ResolveTypeDefThrow());
        FixBranchSizes(panel.Input);
        FixBranchSizes(profiles);
        FixBranchSizes(deleted.ScoreStore);
    }

    // Inserted code can push a short branch out of its range, so every touched body is re-sized.
    public static void FixBranchSizes(TypeDef type)
    {
        foreach (MethodDef method in type.Methods.Where(method => method.HasBody))
        {
            method.Body.SimplifyBranches();
            method.Body.OptimizeBranches();
        }
    }
}
