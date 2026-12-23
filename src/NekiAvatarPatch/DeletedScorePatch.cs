using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// neki mixes the player's local scores into the online scores it keeps per map.
// A delete drops that kept list, so the next refresh asks again and the deleted score is gone.
public static class DeletedScorePatch
{
    public const string ForgetName = "NekiPlusForgetFetchedScores";

    public static void Apply(
        Weaver weaver,
        LeaderboardParts leaderboard,
        DeletedScoreParts deleted,
        MethodDef reloadLeaderboard)
    {
        MethodDef forget = AddForget(weaver, leaderboard, deleted);
        ForgetBeforeDelete(weaver, deleted.DeleteOne, forget);
        ForgetBeforeDelete(weaver, deleted.DeleteAllOfMap, forget);
        ReloadAfterProfileDelete(weaver, deleted.DeleteFromProfile, reloadLeaderboard);
    }

    // A new list, not a cleared one: the leaderboard on show can be drawing from the old list.
    private static MethodDef AddForget(Weaver weaver, LeaderboardParts leaderboard, DeletedScoreParts deleted)
    {
        ModuleDefMD module = weaver.Module;
        IField fetchedScores = leaderboard.FetchedScores;
        IMethod newList = new MemberRefUser(
            module,
            ".ctor",
            MethodSig.CreateInstance(module.CorLibTypes.Void),
            fetchedScores.FieldSig.Type.ToTypeDefOrRef());
        MethodDef forget = new MethodDefUser(
            ForgetName,
            MethodSig.CreateStatic(module.CorLibTypes.Void, module.CorLibTypes.String),
            MethodAttributes.Private | MethodAttributes.Static | MethodAttributes.HideBySig);
        forget.ParamDefs.Add(new ParamDefUser("mapHash", 1));
        Instruction unknownMap = Instruction.Create(OpCodes.Pop);
        return weaver.Add(deleted.ScoreStore, forget, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, deleted.MapByHash),
            Instruction.Create(OpCodes.Dup),
            Instruction.Create(OpCodes.Brfalse, unknownMap),
            Instruction.Create(OpCodes.Newobj, newList),
            Instruction.Create(OpCodes.Stfld, fetchedScores),
            Instruction.Create(OpCodes.Ret),
            unknownMap,
            Instruction.Create(OpCodes.Ret),
        });
    }

    private static void ForgetBeforeDelete(Weaver weaver, MethodDef delete, MethodDef forget)
    {
        weaver.Into(delete).AtStart(new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, forget),
        });
    }

    // neki reloads the leaderboard itself after a delete in song select, but not after one in the profile screen.
    private static void ReloadAfterProfileDelete(Weaver weaver, MethodDef delete, MethodDef reloadLeaderboard)
    {
        WovenMethod code = weaver.Into(delete);
        code.Before(code.Last, Jumps.SkipNewCode, new[]
        {
            Instruction.Create(OpCodes.Call, reloadLeaderboard),
        });
    }
}
