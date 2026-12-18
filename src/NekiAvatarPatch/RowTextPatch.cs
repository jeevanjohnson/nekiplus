using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

public static class RowTextPatch
{
    public static void Apply(RuntimeCalls runtime, LeaderboardParts leaderboard, RowParts row, NekiSetting showScore)
    {
        IList<Instruction> body = row.DrawRow.Body.Instructions;
        Instruction scoreLine = body[row.ScoreLineMade];
        Instruction sideText = body[row.SideTextMade];
        RankingDropdownPatch.InsertAfter(body, scoreLine, Rewrite(runtime.RowScoreLine, leaderboard, showScore));
        RankingDropdownPatch.InsertAfter(body, sideText, Rewrite(runtime.RowSideText, leaderboard, showScore));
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
            Instruction.Create(OpCodes.Call, RuntimeCalls.ForType(rewrite, leaderboard.ScoreType)),
        };
    }
}
