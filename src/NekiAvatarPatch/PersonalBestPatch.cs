using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// On a pp board the personal best is the player's highest-pp score, ranked by its place in the pp order.
public static class PersonalBestPatch
{
    public const string ShownBestName = "NekiPlusShownBest";
    public const string LocalPpName = "NekiPlusLocalPp";

    public static void Apply(
        ModuleDefMD module,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        PersonalBestParts best,
        NekiSetting rankingByPp,
        FieldDef ppByScoreId,
        Instruction arranged)
    {
        KeepLocalScores(runtime, best);
        RefreshWhenLocalPpIsReady(runtime, leaderboard, best, rankingByPp);

        FieldDef shownBest = new FieldDefUser(
            ShownBestName,
            new FieldSig(leaderboard.ScoreType.ToTypeSig()),
            FieldAttributes.Private);
        songSelect.SongSelect.Fields.Add(shownBest);
        MethodDef localPp = AddLocalPp(songSelect, leaderboard, best);

        IList<Instruction> refresh = songSelect.Refresh.Body.Instructions;
        List<Instruction> show = ShowBest(module, runtime, leaderboard, best, ppByScoreId, localPp);
        show.AddRange(PpOrderPatch.PpOrderInputs(songSelect, leaderboard, rankingByPp));
        show.Add(Instruction.Create(OpCodes.Call, RuntimeCalls.ForType(runtime.PersonalBestShow, leaderboard.ScoreType)));
        show.Add(Instruction.Create(OpCodes.Stfld, shownBest));
        RankingDropdownPatch.InsertAfter(refresh, arranged, show);

        DrawShownBest(best, shownBest);
    }

    private static void KeepLocalScores(RuntimeCalls runtime, PersonalBestParts best)
    {
        IList<Instruction> body = best.PickBest.Body.Instructions;
        RankingDropdownPatch.InsertBeforeTarget(body, body[0], new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, runtime.PoolClear),
        });
        RankingDropdownPatch.InsertBeforeTarget(body, best.ScorePassed, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldloc, best.PassedScore),
            Instruction.Create(OpCodes.Call, runtime.PoolAdd),
        });
    }

    // neki recalculates the board when a local pp is ready only on Local Ranking (pp); pp boards need it too.
    private static void RefreshWhenLocalPpIsReady(
        RuntimeCalls runtime,
        LeaderboardParts leaderboard,
        PersonalBestParts best,
        NekiSetting rankingByPp)
    {
        IList<Instruction> body = best.LocalPpReady.Body.Instructions;
        Instruction check = best.LocalPerformanceCheck;
        Instruction branch = body[body.IndexOf(check) + 1];
        RankingDropdownPatch.ReplaceKeepingBranches(body, check, new[]
        {
            Instruction.Create(OpCodes.Ldsfld, rankingByPp.Field),
            Instruction.Create(OpCodes.Call, rankingByPp.Read),
            Instruction.Create(OpCodes.Call, leaderboard.CurrentMap),
            Instruction.Create(OpCodes.Ldfld, leaderboard.MapStatus),
            Instruction.Create(OpCodes.Call, runtime.WantsLocalPp),
        });
        branch.OpCode = OpCodes.Brfalse;
    }

    private static MethodDef AddLocalPp(
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        PersonalBestParts best)
    {
        MethodSig signature = MethodSig.CreateInstance(best.LocalPp.MethodSig.RetType, leaderboard.ScoreType.ToTypeSig());
        MethodDef localPp = new MethodDefUser(LocalPpName, signature, MethodAttributes.Private | MethodAttributes.HideBySig)
        {
            Body = new CilBody(),
        };
        localPp.ParamDefs.Add(new ParamDefUser("score", 1));
        IList<Instruction> body = localPp.Body.Instructions;
        body.Add(Instruction.Create(OpCodes.Ldarg_1));
        body.Add(Instruction.Create(OpCodes.Call, leaderboard.CurrentMap));
        body.Add(Instruction.Create(OpCodes.Ldarg_0));
        body.Add(Instruction.Create(OpCodes.Ldftn, best.LocalPpReady));
        body.Add(Instruction.Create(OpCodes.Newobj, best.NewAction));
        body.Add(Instruction.Create(OpCodes.Call, best.LocalPp));
        body.Add(Instruction.Create(OpCodes.Ret));
        songSelect.SongSelect.Methods.Add(localPp);
        return localPp;
    }

    private static List<Instruction> ShowBest(
        ModuleDefMD module,
        RuntimeCalls runtime,
        LeaderboardParts leaderboard,
        PersonalBestParts best,
        FieldDef ppByScoreId,
        MethodDef localPp)
    {
        return new List<Instruction>
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, leaderboard.CurrentMap),
            Instruction.Create(OpCodes.Ldfld, best.NekiBest),
            Instruction.Create(OpCodes.Call, leaderboard.CurrentMap),
            Instruction.Create(OpCodes.Call, RuntimeCalls.ForType(runtime.PoolOf, leaderboard.ScoreType)),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, leaderboard.ShownScores),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, leaderboard.ShownPp),
            Instruction.Create(OpCodes.Ldsfld, ppByScoreId),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldftn, localPp),
            Instruction.Create(OpCodes.Newobj, NewLocalPpFunc(module, leaderboard, localPp)),
        };
    }

    private static IMethod NewLocalPpFunc(ModuleDefMD module, LeaderboardParts leaderboard, MethodDef localPp)
    {
        TypeRef func = new TypeRefUser(module, "System", "Func`2", module.CorLibTypes.AssemblyRef);
        GenericInstSig funcOfScore = new GenericInstSig(
            new ClassSig(func),
            leaderboard.ScoreType.ToTypeSig(),
            localPp.MethodSig.RetType);
        MethodSig constructor = MethodSig.CreateInstance(
            module.CorLibTypes.Void,
            module.CorLibTypes.Object,
            module.CorLibTypes.IntPtr);
        return new MemberRefUser(module, ".ctor", constructor, new TypeSpecUser(funcOfScore));
    }

    // Each "current map's personal best" load under the rows reads the shown best instead.
    private static void DrawShownBest(PersonalBestParts best, FieldDef shownBest)
    {
        foreach (Instruction load in best.BestDrawLoads)
        {
            load.Operand = shownBest;
        }
        foreach (Instruction mapCall in best.BestDrawMapCalls)
        {
            mapCall.OpCode = OpCodes.Ldarg_0;
            mapCall.Operand = null;
        }
    }
}
