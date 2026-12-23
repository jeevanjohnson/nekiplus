using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

public static class AvatarHostPatch
{
    public const string BlockedAvatarHost = "https://a.offline.invalid";
    public const string AvatarHost = "https://a.ppy.sh";

    public static void Apply(Weaver weaver)
    {
        MethodDef hosts = ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(weaver.Module).Where(method =>
                method.IsStaticConstructor && ModuleSearch.LoadsString(method, BlockedAvatarHost)),
            "list of hosts");
        WovenMethod code = weaver.Into(hosts);
        Instruction host = code.Place("blocked avatar host", instruction =>
            instruction.OpCode == OpCodes.Ldstr && (string)instruction.Operand == BlockedAvatarHost);
        code.Rewrite(host, OpCodes.Ldstr, AvatarHost);
    }
}
