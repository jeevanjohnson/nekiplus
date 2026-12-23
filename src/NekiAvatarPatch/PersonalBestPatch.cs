using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// On a pp board the personal best is the player's highest-pp score, ranked by its place in the pp order.
public static class PersonalBestPatch
{
    public const string ShownBestName = "NekiPlusShownBest";
    public const string LocalPpName = "NekiPlusLocalPp";

    public static void Apply(
        Weaver weaver,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        PersonalBestParts best,
        NekiSetting rankingByPp,
        FieldDef ppByScoreId,
        Instruction arranged)
    {
        KeepLocalScores(weaver, runtime, best);
        RefreshWhenLocalPpIsReady(weaver, runtime, leaderboard, best, rankingByPp);

        FieldDef shownBest = new FieldDefUser(
            ShownBestName,
            new FieldSig(leaderboard.ScoreType.ToTypeSig()),
            FieldAttributes.Private);
        songSelect.SongSelect.Fields.Add(shownBest);
        MethodDef localPp = AddLocalPp(weaver, songSelect, leaderboard, best);

        List<Instruction> show = ShowBest(weaver.Module, runtime, leaderboard, best, ppByScoreId, localPp);
        show.AddRange(PpOrderPatch.PpOrderInputs(songSelect, leaderboard, rankingByPp));
        IMethod showBest = RuntimeCalls.ForType(runtime.PersonalBestShow, leaderboard.ScoreType.ToTypeSig());
        show.Add(Instruction.Create(OpCodes.Call, showBest));
        show.Add(Instruction.Create(OpCodes.Stfld, shownBest));
        weaver.Into(songSelect.Refresh).After(arranged, Jumps.SkipNewCode, show);

        DrawShownBest(weaver.Into(songSelect.Refresh), best, shownBest);
    }

    private static void KeepLocalScores(Weaver weaver, RuntimeCalls runtime, PersonalBestParts best)
    {
        WovenMethod pick = weaver.Into(best.PickBest);
        pick.Before(pick.First, Jumps.RunNewCode, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, runtime.PoolClear),
        });
        pick.Before(best.ScorePassed, Jumps.RunNewCode, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldloc, best.PassedScore),
            Instruction.Create(OpCodes.Call, runtime.PoolAdd),
        });
    }

    // neki recalculates the board when a local pp is ready only on Local Ranking (pp); pp boards need it too.
    private static void RefreshWhenLocalPpIsReady(
        Weaver weaver,
        RuntimeCalls runtime,
        LeaderboardParts leaderboard,
        PersonalBestParts best,
        NekiSetting rankingByPp)
    {
        WovenMethod ready = weaver.Into(best.LocalPpReady);
        Instruction branch = ready.Next(best.LocalPerformanceCheck);
        ready.Rewrite(branch, OpCodes.Brfalse, branch.Operand);
        ready.Replace(new[] { best.LocalPerformanceCheck }, new[]
        {
            Instruction.Create(OpCodes.Ldsfld, rankingByPp.Field),
            Instruction.Create(OpCodes.Call, rankingByPp.Read),
            Instruction.Create(OpCodes.Call, leaderboard.CurrentMap),
            Instruction.Create(OpCodes.Ldfld, leaderboard.MapStatus),
            Instruction.Create(OpCodes.Call, runtime.WantsLocalPp),
        });
    }

    private static MethodDef AddLocalPp(
        Weaver weaver,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        PersonalBestParts best)
    {
        MethodSig signature = MethodSig.CreateInstance(best.LocalPp.MethodSig.RetType, leaderboard.ScoreType.ToTypeSig());
        MethodDef localPp = new MethodDefUser(
            LocalPpName, signature, MethodAttributes.Private | MethodAttributes.HideBySig);
        localPp.ParamDefs.Add(new ParamDefUser("score", 1));
        return weaver.Add(songSelect.SongSelect, localPp, new[]
        {
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Call, leaderboard.CurrentMap),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldftn, best.LocalPpReady),
            Instruction.Create(OpCodes.Newobj, best.NewAction),
            Instruction.Create(OpCodes.Call, best.LocalPp),
            Instruction.Create(OpCodes.Ret),
        });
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
            Instruction.Create(OpCodes.Call, RuntimeCalls.ForType(runtime.PoolOf, leaderboard.ScoreType.ToTypeSig())),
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

    public static IMethod NewLocalPpFunc(ModuleDefMD module, LeaderboardParts leaderboard, IMethod localPp)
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
    private static void DrawShownBest(WovenMethod refresh, PersonalBestParts best, FieldDef shownBest)
    {
        foreach (Instruction load in best.BestDrawLoads)
        {
            refresh.Rewrite(load, load.OpCode, shownBest);
        }
        foreach (Instruction mapCall in best.BestDrawMapCalls)
        {
            refresh.Rewrite(mapCall, OpCodes.Ldarg_0, null);
        }
    }
}
