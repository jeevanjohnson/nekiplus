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

    [Fact]
    public void The_rank_server_is_only_asked_through_the_runtime()
    {
        MethodDef server = ModuleSearch.MethodsWithBodies(module)
            .Single(method => ModuleSearch.LoadsString(method, "https://scores.nekiak.com{0}/rank?pp={1}"));
        Instruction[] uses = ModuleSearch.MethodsWithBodies(module)
            .SelectMany(method => method.Body.Instructions)
            .Where(instruction => instruction.Operand == server)
            .ToArray();

        Assert.Equal(OpCodes.Ldftn, Assert.Single(uses).OpCode);
    }

    // The rank and its pp go in; what comes out is saved with the accuracy that follows.
    [Fact]
    public void The_best_rank_is_checked_right_before_it_is_saved()
    {
        IList<Instruction> body = ModuleSearch.MethodsWithBodies(module)
            .Select(method => method.Body.Instructions)
            .Single(instructions => instructions.Any(ChecksRankToSave));
        int check = body.IndexOf(body.Single(ChecksRankToSave));

        Assert.Equal(
            new[]
            {
                OpCodes.Ldarg_1, OpCodes.Ldarg_0, OpCodes.Ldfld, OpCodes.Call,
                OpCodes.Ldarg_0, OpCodes.Ldfld, OpCodes.Ldc_R8, OpCodes.Mul, OpCodes.Call,
            },
            body.Skip(check - 3).Take(9).Select(instruction => instruction.OpCode));
    }

    // The name of a personal best without a rank goes in, and what comes out is drawn.
    [Fact]
    public void The_map_place_gets_the_name_and_the_boards_choices()
    {
        IList<Instruction> body = ModuleSearch.MethodsWithBodies(module)
            .Select(method => method.Body.Instructions)
            .Single(instructions => instructions.Any(AsksForMapPlace));
        int label = body.IndexOf(body.Single(AsksForMapPlace));

        Assert.Equal(
            new[] { OpCodes.Ldarg_1, OpCodes.Ldfld, OpCodes.Ldarg_1, OpCodes.Ldarg_0, OpCodes.Ldfld },
            body.Skip(label - 16).Take(5).Select(instruction => instruction.OpCode));
        Assert.Equal(FlowControl.Branch, body[label + 1].OpCode.FlowControl);
    }

    // The text object goes in twice: to rename it later, and to be stored by neki as before.
    [Fact]
    public void The_map_place_gets_the_text_that_shows_the_name()
    {
        IList<Instruction> body = ModuleSearch.MethodsWithBodies(module)
            .Select(method => method.Body.Instructions)
            .Single(instructions => instructions.Any(AsksForMapPlace));
        int handOver = body.IndexOf(body.Single(instruction => instruction.OpCode == OpCodes.Call
            && instruction.Operand is IMethod { Name.String: "NameDrawn" }));

        Assert.Equal(
            new[] { OpCodes.Newobj, OpCodes.Dup, OpCodes.Dup, OpCodes.Ldvirtftn, OpCodes.Newobj, OpCodes.Call },
            body.Skip(handOver - 5).Take(6).Select(instruction => instruction.OpCode));
        Assert.True(body[handOver + 1].IsStloc());
    }

    private static bool AsksForMapPlace(Instruction instruction)
    {
        return instruction.OpCode == OpCodes.Call
            && instruction.Operand is IMethod { Name.String: "Label" };
    }

    private static bool ChecksRankToSave(Instruction instruction)
    {
        return instruction.OpCode == OpCodes.Call
            && instruction.Operand is IMethod { Name.String: "RankToSave" };
    }

    private static bool AddsNoteUnderRows(Instruction instruction)
    {
        return instruction.OpCode == OpCodes.Call
            && instruction.Operand is IMethod { Name.String: LeaderboardNotePatch.UnderRowsName };
    }
}
