using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// neki's one call to its rank server goes through the runtime, which can answer when the server cannot.
public static class BackupRankPatch
{
    private const string BackupRank = "Ranks.BackupRank";

    public static void Apply(Weaver weaver, NekiHelpers helpers)
    {
        RankServerParts parts = RankServerParts.Find(weaver.Module);
        AskThroughRuntime(weaver, helpers, parts);
        KeepEstimatesOutOfBestRank(weaver, parts);
    }

    private static void AskThroughRuntime(Weaver weaver, NekiHelpers helpers, RankServerParts parts)
    {
        ModuleDefMD module = weaver.Module;
        IMethod ask = weaver.Runtime(BackupRank, "Ask");
        ITypeDefOrRef askServer = ask.MethodSig.Params[2].ToTypeDefOrRef();
        MethodSig constructor = MethodSig.CreateInstance(
            module.CorLibTypes.Void, module.CorLibTypes.Object, module.CorLibTypes.IntPtr);
        weaver.Into(parts.Asker).Replace(new[] { parts.ServerCall }, new[]
        {
            Instruction.Create(OpCodes.Ldnull),
            Instruction.Create(OpCodes.Ldftn, parts.AskServer),
            Instruction.Create(OpCodes.Newobj, new MemberRefUser(module, ".ctor", constructor, askServer)),
            Instruction.Create(OpCodes.Call, helpers.ProfileStore),
            Instruction.Create(OpCodes.Call, ask),
        });
    }

    // neki keeps the best rank a profile ever had, so one wrong rank there would stay for good.
    private static void KeepEstimatesOutOfBestRank(Weaver weaver, RankServerParts parts)
    {
        weaver.Into(parts.RankShown).After(parts.RankToSave, Jumps.SkipNewCode, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, parts.PpOfProfile),
            Instruction.Create(OpCodes.Call, weaver.Runtime(BackupRank, "RankToSave")),
        });
    }
}
