using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// neki mixes the player's local scores into the online scores it keeps per map.
// A delete drops that kept list, so the next refresh asks again and the deleted score is gone.
public static class DeletedScorePatch
{
    public const string ForgetName = "NekiPlusForgetFetchedScores";

    public static void Apply(
        ModuleDefMD module,
        LeaderboardParts leaderboard,
        DeletedScoreParts deleted,
        MethodDef reloadLeaderboard)
    {
        MethodDef forget = AddForget(module, leaderboard, deleted);
        ForgetBeforeDelete(deleted.DeleteOne, forget);
        ForgetBeforeDelete(deleted.DeleteAllOfMap, forget);
        ReloadAfterProfileDelete(deleted.DeleteFromProfile, reloadLeaderboard);
    }

    // A new list, not a cleared one: the leaderboard on show can be drawing from the old list.
    private static MethodDef AddForget(ModuleDefMD module, LeaderboardParts leaderboard, DeletedScoreParts deleted)
    {
        IField fetchedScores = leaderboard.FetchedScores;
        IMethod newList = new MemberRefUser(
            module,
            ".ctor",
            MethodSig.CreateInstance(module.CorLibTypes.Void),
            fetchedScores.FieldSig.Type.ToTypeDefOrRef());
        MethodDef forget = new MethodDefUser(
            ForgetName,
            MethodSig.CreateStatic(module.CorLibTypes.Void, module.CorLibTypes.String),
            MethodAttributes.Private | MethodAttributes.Static | MethodAttributes.HideBySig)
        {
            Body = new CilBody(),
        };
        forget.ParamDefs.Add(new ParamDefUser("mapHash", 1));
        Instruction unknownMap = Instruction.Create(OpCodes.Pop);
        IList<Instruction> body = forget.Body.Instructions;
        body.Add(Instruction.Create(OpCodes.Ldarg_0));
        body.Add(Instruction.Create(OpCodes.Call, deleted.MapByHash));
        body.Add(Instruction.Create(OpCodes.Dup));
        body.Add(Instruction.Create(OpCodes.Brfalse, unknownMap));
        body.Add(Instruction.Create(OpCodes.Newobj, newList));
        body.Add(Instruction.Create(OpCodes.Stfld, fetchedScores));
        body.Add(Instruction.Create(OpCodes.Ret));
        body.Add(unknownMap);
        body.Add(Instruction.Create(OpCodes.Ret));
        deleted.ScoreStore.Methods.Add(forget);
        return forget;
    }

    private static void ForgetBeforeDelete(MethodDef delete, MethodDef forget)
    {
        IList<Instruction> body = delete.Body.Instructions;
        RankingDropdownPatch.InsertBefore(body, body[0], new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, forget),
        });
    }

    // neki reloads the leaderboard itself after a delete in song select, but not after one in the profile screen.
    private static void ReloadAfterProfileDelete(MethodDef delete, MethodDef reloadLeaderboard)
    {
        IList<Instruction> body = delete.Body.Instructions;
        RankingDropdownPatch.InsertBefore(body, body[body.Count - 1], new[]
        {
            Instruction.Create(OpCodes.Call, reloadLeaderboard),
        });
    }
}
