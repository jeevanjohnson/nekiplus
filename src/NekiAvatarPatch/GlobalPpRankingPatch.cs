using dnlib.DotNet;

namespace NekiAvatarPatch;

public static class GlobalPpRankingPatch
{
    public static void Apply(ModuleDefMD module, ModuleDefMD runtime)
    {
        RuntimeCalls calls = RuntimeCalls.Import(module, runtime);
        SongSelectParts songSelect = SongSelectParts.Find(module);
        LeaderboardParts leaderboard = LeaderboardParts.Find(songSelect);
        RowParts row = RowParts.Find(songSelect, leaderboard);
        FieldDef ppByScoreId = NekiScorePatch.FindPpByScoreId(module);
        NekiSetting rankingByPp = NekiSetting.Add(module, NekiSetting.RankingByPpKey, startsOn: false);
        NekiSetting showScore = NekiSetting.Add(module, NekiSetting.ShowScoreOnPpBoardsKey, startsOn: true);

        NekiScorePatch.Apply(module, runtime, leaderboard, row, ppByScoreId);
        RowTextPatch.Apply(calls, leaderboard, row, showScore);
        PpOrderPatch.Apply(module, calls, songSelect, leaderboard, rankingByPp, ppByScoreId);
        RankingDropdownPatch.Apply(module, calls, songSelect, leaderboard, rankingByPp);
        OptionsPatch.Apply(module, calls, showScore);

        FixBranchSizes(songSelect.SongSelect);
        FixBranchSizes(rankingByPp.Field.DeclaringType);
    }

    // Inserted code can push a short branch out of its range, so every touched body is re-sized.
    private static void FixBranchSizes(TypeDef type)
    {
        foreach (MethodDef method in type.Methods.Where(method => method.HasBody))
        {
            method.Body.SimplifyBranches();
            method.Body.OptimizeBranches();
        }
    }
}
