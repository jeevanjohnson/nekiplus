using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

public static class RowTextPatch
{
    public static void Apply(
        Weaver weaver, RuntimeCalls runtime, LeaderboardParts leaderboard, RowParts row, NekiSetting showScore)
    {
        WovenMethod drawRow = weaver.Into(row.DrawRow);
        drawRow.After(row.ScoreLineMade, Jumps.SkipNewCode, Rewrite(runtime.RowScoreLine, leaderboard, showScore));
        drawRow.After(row.SideTextMade, Jumps.SkipNewCode, Rewrite(runtime.RowSideText, leaderboard, showScore));
    }

    private static List<Instruction> Rewrite(IMethod rewrite, LeaderboardParts leaderboard, NekiSetting showScore)
    {
        return new List<Instruction>
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, leaderboard.ShownPp),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Ldsfld, showScore.Field),
            Instruction.Create(OpCodes.Call, showScore.Read),
            Instruction.Create(OpCodes.Call, RuntimeCalls.ForType(rewrite, leaderboard.ScoreType.ToTypeSig())),
        };
    }
}
