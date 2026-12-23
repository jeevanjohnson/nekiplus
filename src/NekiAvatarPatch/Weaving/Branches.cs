using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Weaving;

internal static class Branches
{
    public static IEnumerable<Instruction> TargetsOf(Instruction instruction)
    {
        return instruction.Operand switch
        {
            Instruction target => new[] { target },
            Instruction[] targets => targets,
            _ => Array.Empty<Instruction>(),
        };
    }
}
