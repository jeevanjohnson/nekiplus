using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// neki leaves the leaderboard as it was after a switch to another profile, so the switch reloads it.
public static class ProfileSwitchPatch
{
    public static void Apply(
        Weaver weaver, TypeDef profiles, OnlineFetchParts fetch, MethodDef reloadLeaderboard)
    {
        WovenMethod code = weaver.Into(FindSwitch(profiles, fetch.UsernameSetting));
        foreach (Instruction end in code.Returns)
        {
            code.Before(end, Jumps.RunNewCode, new[]
            {
                Instruction.Create(OpCodes.Call, reloadLeaderboard),
            });
        }
    }

    // The one method that takes just a name and stores it as the player's name.
    private static MethodDef FindSwitch(TypeDef profiles, IField usernameSetting)
    {
        IEnumerable<MethodDef> candidates = profiles.Methods
            .Where(method => method.HasBody && method.IsStatic)
            .Where(method => method.ReturnType.ElementType == ElementType.Void)
            .Where(method => method.MethodSig.Params.Count == 1
                && method.MethodSig.Params[0].ElementType == ElementType.String)
            .Where(method => StoresUsername(method.Body.Instructions, usernameSetting));
        return ModuleSearch.Single(candidates, "profile switch");
    }

    private static bool StoresUsername(IList<Instruction> body, IField usernameSetting)
    {
        return Enumerable.Range(0, Math.Max(0, body.Count - 2)).Any(index =>
            body[index].Operand is IField loaded
            && loaded.FullName == usernameSetting.FullName
            && body[index + 2].Operand is IMethod { Name.String: "SetValue" });
    }
}
