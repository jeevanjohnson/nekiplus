using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// The scoreboard beside gameplay follows "show score on pp leaderboards and in-game":
// off, pp boards rank it by pp the way Local Ranking (pp) does; on, every board ranks it by score.
public static class InGameScoreboardPatch
{
    private const string RowContract = "IScoreboardRow";
    private const string ScoreContract = "INekiScore";

    public static void Apply(
        Weaver weaver,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        NekiSetting rankingByPp,
        NekiSetting showScore,
        FieldDef ppByScoreId)
    {
        ScoreboardParts scoreboard = ScoreboardParts.Find(weaver.Module, leaderboard.ScoreType);
        AddRowContract(weaver, leaderboard, scoreboard);
        KeepLocalPpOnlyWithScoreHidden(weaver, scoreboard, showScore);
        ShowPpOnPpBoards(weaver, songSelect, leaderboard, scoreboard, rankingByPp, showScore, ppByScoreId);
    }

    private static void KeepLocalPpOnlyWithScoreHidden(
        Weaver weaver,
        ScoreboardParts scoreboard,
        NekiSetting showScore)
    {
        IMethod keeps = weaver.Runtime("InGameScoreboard", "KeepsLocalPp");
        weaver.Into(scoreboard.Load).Before(scoreboard.LocalPpStore, Jumps.SkipNewCode, new[]
        {
            Instruction.Create(OpCodes.Ldsfld, showScore.Field),
            Instruction.Create(OpCodes.Call, showScore.Read),
            Instruction.Create(OpCodes.Call, keeps),
        });
    }

    private static void ShowPpOnPpBoards(
        Weaver weaver,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        ScoreboardParts scoreboard,
        NekiSetting rankingByPp,
        NekiSetting showScore,
        FieldDef ppByScoreId)
    {
        IMethod showPp = RuntimeCalls.ForType(
            weaver.Runtime("InGameScoreboard", "ShowPp"),
            leaderboard.ScoreType.ToTypeSig());
        IMethod newLocalPp = PersonalBestPatch.NewLocalPpFunc(weaver.Module, leaderboard, scoreboard.LocalPp);
        List<Instruction> call = new List<Instruction>
        {
            Instruction.Create(OpCodes.Ldsfld, scoreboard.Board),
            Instruction.Create(OpCodes.Ldfld, scoreboard.Rows),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, scoreboard.Map),
            Instruction.Create(OpCodes.Ldsfld, ppByScoreId),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldftn, scoreboard.LocalPp),
            Instruction.Create(OpCodes.Newobj, newLocalPp),
        };
        call.AddRange(scoreboard.CanWorkOutPp.Select(original => new Instruction(original.OpCode, original.Operand)));
        call.AddRange(new[]
        {
            Instruction.Create(OpCodes.Ldsfld, showScore.Field),
            Instruction.Create(OpCodes.Call, showScore.Read),
            Instruction.Create(OpCodes.Ldsfld, rankingByPp.Field),
            Instruction.Create(OpCodes.Call, rankingByPp.Read),
            Instruction.Create(OpCodes.Ldsfld, songSelect.RankingSetting),
            Instruction.Create(OpCodes.Callvirt, songSelect.RankingSettingGet),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, scoreboard.Map),
            Instruction.Create(OpCodes.Ldfld, leaderboard.MapStatus),
            Instruction.Create(OpCodes.Call, showPp),
        });
        weaver.Into(scoreboard.Build).Before(scoreboard.Layout, Jumps.RunNewCode, call);
    }

    private static void AddRowContract(
        Weaver weaver,
        LeaderboardParts leaderboard,
        ScoreboardParts scoreboard)
    {
        ModuleDefMD module = weaver.Module;
        TypeDef row = scoreboard.Row;
        ITypeDefOrRef contract = module.Import(weaver.RuntimeType(RowContract));
        ITypeDefOrRef scoreContract = module.Import(weaver.RuntimeType(ScoreContract));
        row.Interfaces.Add(new InterfaceImplUser(contract));

        AddRowMethod(weaver, row, NewMethod("get_Score", scoreContract.ToTypeSig(), null), new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, scoreboard.ScoreOfRow),
        });
        AddRowMethod(weaver, row, NewMethod("get_IsPersonalBest", module.CorLibTypes.Boolean, null), new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, scoreboard.Counted),
            Instruction.Create(OpCodes.Ldc_I4_0),
            Instruction.Create(OpCodes.Ceq),
        });
        TypeSig pp = scoreboard.ShowPp.MethodSig.Params[0];
        AddRowMethod(weaver, row, NewMethod("ShowPp", module.CorLibTypes.Void, pp), new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Call, scoreboard.ShowPp),
        });
        AddShowScore(weaver, leaderboard, scoreboard, scoreContract);
        AddShowRank(weaver, scoreboard);
    }

    private static void AddShowScore(
        Weaver weaver,
        LeaderboardParts leaderboard,
        ScoreboardParts scoreboard,
        ITypeDefOrRef scoreContract)
    {
        Local noPoints = new Local(scoreboard.SetScore.MethodSig.Params[1]);
        MethodDef method = NewMethod(
            "ShowScore", weaver.Module.CorLibTypes.Void, scoreContract.ToTypeSig());
        method.Body.Variables.Add(noPoints);
        method.Body.InitLocals = true;
        AddRowMethod(weaver, scoreboard.Row, method, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Castclass, leaderboard.ScoreType),
            Instruction.Create(OpCodes.Ldloca, noPoints),
            Instruction.Create(OpCodes.Initobj, noPoints.Type.ToTypeDefOrRef()),
            Instruction.Create(OpCodes.Ldloc, noPoints),
            Instruction.Create(OpCodes.Callvirt, scoreboard.SetScore),
        });
    }

    // neki writes the rank only on counted rows, so the personal best row is counted just for this write.
    private static void AddShowRank(Weaver weaver, ScoreboardParts scoreboard)
    {
        ICorLibTypes types = weaver.Module.CorLibTypes;
        AddRowMethod(weaver, scoreboard.Row, NewMethod("ShowRank", types.Void, types.Int32), new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldc_I4_1),
            Instruction.Create(OpCodes.Stfld, scoreboard.Counted),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Callvirt, scoreboard.SetRank),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldc_I4_0),
            Instruction.Create(OpCodes.Stfld, scoreboard.Counted),
        });
    }

    private static void AddRowMethod(
        Weaver weaver, TypeDef row, MethodDef method, IEnumerable<Instruction> body)
    {
        weaver.Add(row, method, body.Append(Instruction.Create(OpCodes.Ret)));
    }

    private static MethodDef NewMethod(string name, TypeSig returnType, TypeSig? parameter)
    {
        MethodSig signature = parameter == null
            ? MethodSig.CreateInstance(returnType)
            : MethodSig.CreateInstance(returnType, parameter);
        MethodAttributes attributes = MethodAttributes.Public | MethodAttributes.Virtual
            | MethodAttributes.Final | MethodAttributes.NewSlot | MethodAttributes.HideBySig;
        MethodDef method = new MethodDefUser(name, signature, attributes) { Body = new CilBody() };
        if (name.StartsWith("get_", StringComparison.Ordinal))
        {
            method.Attributes |= MethodAttributes.SpecialName;
        }
        if (parameter != null)
        {
            method.ParamDefs.Add(new ParamDefUser("value", 1));
        }
        return method;
    }
}
