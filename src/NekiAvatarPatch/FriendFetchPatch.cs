using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// On a friend ranking, neki's online fetch hands its question to the runtime instead of asking for the global top.
public static class FriendFetchPatch
{
    public static void Apply(
        ModuleDefMD module,
        ModuleDefMD runtime,
        OnlineFetchParts fetch,
        LeaderboardParts leaderboard,
        NekiHelpers helpers,
        NekiSetting rankingByPp,
        NekiSetting rankingFriends)
    {
        IMethod ask = GameRuntime.Method(module, runtime, "FriendRanking", "AskShared");
        IList<Instruction> body = fetch.Fetch.Body.Instructions;
        Instruction global = fetch.AfterModsStored;
        Local question = fetch.Closure;
        Instruction keepGlobal = Instruction.Create(OpCodes.Nop);

        RankingDropdownPatch.InsertBeforeTarget(body, global, new[]
        {
            Instruction.Create(OpCodes.Ldsfld, rankingFriends.Field),
            Instruction.Create(OpCodes.Call, rankingFriends.Read),
            Instruction.Create(OpCodes.Brfalse, keepGlobal),
            Instruction.Create(OpCodes.Ldloc, question),
            Instruction.Create(OpCodes.Ldfld, fetch.BeatmapIdOfQuestion),
            Instruction.Create(OpCodes.Ldloc, question),
            Instruction.Create(OpCodes.Ldfld, fetch.ModeOfQuestion),
            Instruction.Create(OpCodes.Ldloc, question),
            Instruction.Create(OpCodes.Ldfld, fetch.ModsOfQuestion),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, leaderboard.MapStatus),
            Instruction.Create(OpCodes.Ldsfld, rankingByPp.Field),
            Instruction.Create(OpCodes.Call, rankingByPp.Read),
            Instruction.Create(OpCodes.Call, helpers.ProfileStore),
            Instruction.Create(OpCodes.Call, helpers.Profile),
            Instruction.Create(OpCodes.Ldloc, question),
            Instruction.Create(OpCodes.Ldfld, fetch.DoneOfQuestion),
            Instruction.Create(OpCodes.Call, helpers.Calls),
            Instruction.Create(OpCodes.Call, ask),
            Instruction.Create(OpCodes.Ret),
            keepGlobal,
        });
    }
}
