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
        ModuleDefMD module,
        ModuleDefMD runtime,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        NekiSetting rankingByPp,
        NekiSetting showScore,
        FieldDef ppByScoreId)
    {
        ScoreboardParts scoreboard = ScoreboardParts.Find(module, leaderboard.ScoreType);
        AddRowContract(module, runtime, leaderboard, scoreboard);
        KeepLocalPpOnlyWithScoreHidden(module, runtime, scoreboard, showScore);
        ShowPpOnPpBoards(module, runtime, songSelect, leaderboard, scoreboard, rankingByPp, showScore, ppByScoreId);
        RankingsPatch.FixBranchSizes(scoreboard.Load.DeclaringType);
    }

    private static void KeepLocalPpOnlyWithScoreHidden(
        ModuleDefMD module,
        ModuleDefMD runtime,
        ScoreboardParts scoreboard,
        NekiSetting showScore)
    {
        IMethod keeps = GameRuntime.Method(module, runtime, "InGameScoreboard", "KeepsLocalPp");
        RankingDropdownPatch.InsertBefore(scoreboard.Load.Body.Instructions, scoreboard.LocalPpStore, new[]
        {
            Instruction.Create(OpCodes.Ldsfld, showScore.Field),
            Instruction.Create(OpCodes.Call, showScore.Read),
            Instruction.Create(OpCodes.Call, keeps),
        });
    }

    private static void ShowPpOnPpBoards(
        ModuleDefMD module,
        ModuleDefMD runtime,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        ScoreboardParts scoreboard,
        NekiSetting rankingByPp,
        NekiSetting showScore,
        FieldDef ppByScoreId)
    {
        IMethod showPp = RuntimeCalls.ForType(
            GameRuntime.Method(module, runtime, "InGameScoreboard", "ShowPp"),
            leaderboard.ScoreType);
        List<Instruction> call = new List<Instruction>
        {
            Instruction.Create(OpCodes.Ldsfld, scoreboard.Board),
            Instruction.Create(OpCodes.Ldfld, scoreboard.Rows),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, scoreboard.Map),
            Instruction.Create(OpCodes.Ldsfld, ppByScoreId),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldftn, scoreboard.LocalPp),
            Instruction.Create(OpCodes.Newobj, PersonalBestPatch.NewLocalPpFunc(module, leaderboard, scoreboard.LocalPp)),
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
        RankingDropdownPatch.InsertBeforeTarget(scoreboard.Build.Body.Instructions, scoreboard.Layout, call);
    }

    private static void AddRowContract(
        ModuleDefMD module,
        ModuleDefMD runtime,
        LeaderboardParts leaderboard,
        ScoreboardParts scoreboard)
    {
        TypeDef row = scoreboard.Row;
        ITypeDefOrRef contract = module.Import(GameRuntime.Type(runtime, RowContract));
        ITypeDefOrRef scoreContract = module.Import(GameRuntime.Type(runtime, ScoreContract));
        row.Interfaces.Add(new InterfaceImplUser(contract));

        row.Methods.Add(Method("get_Score", scoreContract.ToTypeSig(), null, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, scoreboard.ScoreOfRow),
        }));
        row.Methods.Add(Method("get_IsPersonalBest", module.CorLibTypes.Boolean, null, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, scoreboard.Counted),
            Instruction.Create(OpCodes.Ldc_I4_0),
            Instruction.Create(OpCodes.Ceq),
        }));
        row.Methods.Add(Method("ShowPp", module.CorLibTypes.Void, scoreboard.ShowPp.MethodSig.Params[0], new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Call, scoreboard.ShowPp),
        }));
        row.Methods.Add(ShowScore(module, leaderboard, scoreboard, scoreContract));
        row.Methods.Add(ShowRank(module, scoreboard));
    }

    private static MethodDef ShowScore(
        ModuleDefMD module,
        LeaderboardParts leaderboard,
        ScoreboardParts scoreboard,
        ITypeDefOrRef scoreContract)
    {
        Local noPoints = new Local(scoreboard.SetScore.MethodSig.Params[1]);
        MethodDef method = Method("ShowScore", module.CorLibTypes.Void, scoreContract.ToTypeSig(), new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Castclass, leaderboard.ScoreType),
            Instruction.Create(OpCodes.Ldloca, noPoints),
            Instruction.Create(OpCodes.Initobj, noPoints.Type.ToTypeDefOrRef()),
            Instruction.Create(OpCodes.Ldloc, noPoints),
            Instruction.Create(OpCodes.Callvirt, scoreboard.SetScore),
        });
        method.Body.Variables.Add(noPoints);
        method.Body.InitLocals = true;
        return method;
    }

    // neki writes the rank only on counted rows, so the personal best row is counted just for this write.
    private static MethodDef ShowRank(ModuleDefMD module, ScoreboardParts scoreboard)
    {
        return Method("ShowRank", module.CorLibTypes.Void, module.CorLibTypes.Int32, new[]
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

    private static MethodDef Method(string name, TypeSig returnType, TypeSig? parameter, IList<Instruction> body)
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
        foreach (Instruction instruction in body)
        {
            method.Body.Instructions.Add(instruction);
        }
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        return method;
    }
}
