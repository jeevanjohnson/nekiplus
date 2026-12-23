using dnlib.DotNet;
using dnlib.DotNet.Emit;
using NekiAvatarPatch;
using Xunit;

namespace NekiPlus.Tests.Weaving;

public sealed class PatchedPlacesTests : IClassFixture<PatchedNeki>
{
    private readonly ModuleDefMD module;

    public PatchedPlacesTests(PatchedNeki neki)
    {
        module = neki.Module;
    }

    // neki sizes the list to its rows; only a note called after that keeps its own scroll room.
    [Fact]
    public void The_note_under_the_rows_is_added_right_after_neki_sizes_the_list()
    {
        IList<Instruction> body = ModuleSearch.MethodsWithBodies(module)
            .Select(method => method.Body.Instructions)
            .Single(instructions => instructions.Any(AddsNoteUnderRows));
        int note = body.IndexOf(body.Single(AddsNoteUnderRows));

        Instruction[] before = body.Skip(note - 5).Take(5).ToArray();

        Assert.Equal(
            new[] { OpCodes.Mul, OpCodes.Conv_R4, OpCodes.Newobj, OpCodes.Callvirt, OpCodes.Ldarg_0 },
            before.Select(instruction => instruction.OpCode));
    }

    private static bool AddsNoteUnderRows(Instruction instruction)
    {
        return instruction.OpCode == OpCodes.Call
            && instruction.Operand is IMethod { Name.String: LeaderboardNotePatch.UnderRowsName };
    }
}
