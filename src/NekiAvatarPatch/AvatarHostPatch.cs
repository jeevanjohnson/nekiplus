using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

public static class AvatarHostPatch
{
    public const string BlockedAvatarHost = "https://a.offline.invalid";
    public const string AvatarHost = "https://a.ppy.sh";

    public static void Apply(ModuleDefMD module)
    {
        IEnumerable<Instruction> hostStrings = ModuleSearch.MethodsWithBodies(module)
            .Where(method => method.IsStaticConstructor)
            .SelectMany(method => method.Body.Instructions)
            .Where(instruction => instruction.OpCode == OpCodes.Ldstr)
            .Where(instruction => (string)instruction.Operand == BlockedAvatarHost);

        Instruction hostString = ModuleSearch.Single(hostStrings, "blocked avatar host");
        hostString.Operand = AvatarHost;
    }
}
