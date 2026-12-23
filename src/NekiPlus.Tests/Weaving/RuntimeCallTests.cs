using dnlib.DotNet;
using dnlib.DotNet.Emit;
using NekiAvatarPatch.Weaving;
using Xunit;

namespace NekiPlus.Tests.Weaving;

public sealed class RuntimeCallTests
{
    private readonly TinyProgram program = new(trail => new[]
    {
        Instruction.Create(OpCodes.Ldloc, trail),
        Instruction.Create(OpCodes.Ret),
    });

    [Fact]
    public void A_call_that_fits_is_accepted()
    {
        CallTell(Instruction.Create(OpCodes.Ldstr, "text"), Instruction.Create(OpCodes.Ldarg_0));

        program.Weaver.Finish();
    }

    [Fact]
    public void A_wrong_argument_stops_the_patch_and_is_named()
    {
        CallTell(Instruction.Create(OpCodes.Ldarg_0), Instruction.Create(OpCodes.Ldarg_0));

        Assert.Equal(
            "my patch: the call to Helper.Tell needs System.String as argument 1 but gets System.Int32.",
            Refusal());
    }

    [Fact]
    public void A_wrong_argument_on_only_one_path_is_found()
    {
        Instruction text = Instruction.Create(OpCodes.Ldstr, "text");
        Instruction number = Instruction.Create(OpCodes.Ldarg_0);
        CallTell(
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Brtrue, text),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Br, number),
            text,
            number);

        Assert.StartsWith("my patch: the call to Helper.Tell needs System.String as argument 1", Refusal());
    }

    [Fact]
    public void Swapped_arguments_are_found()
    {
        CallTell(Instruction.Create(OpCodes.Ldarg_0), Instruction.Create(OpCodes.Ldstr, "text"));

        Assert.StartsWith("my patch: the call to Helper.Tell needs System.String", Refusal());
    }

    [Fact]
    public void Too_few_arguments_stop_the_patch()
    {
        CallTell(Instruction.Create(OpCodes.Ldstr, "text"));

        Assert.Equal("my patch: the call to Helper.Tell needs 2 arguments but gets 1.", Refusal());
    }

    [Fact]
    public void Too_many_arguments_stop_the_patch()
    {
        CallTell(
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldstr, "text"),
            Instruction.Create(OpCodes.Ldarg_0));

        string refusal = Refusal();
        Assert.StartsWith("my patch: ", refusal);
        Assert.EndsWith("ends with 1 unused values.", refusal);
    }

    [Fact]
    public void Paths_that_meet_with_other_stacks_name_the_patch()
    {
        Instruction meet = Instruction.Create(OpCodes.Nop);
        program.Weaver.Patch("my patch", () => program.Run.AtStart(new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Brtrue, meet),
            Instruction.Create(OpCodes.Ldarg_0),
            meet,
        }));
        CallTell(Instruction.Create(OpCodes.Ldstr, "text"), Instruction.Create(OpCodes.Ldarg_0));

        string refusal = Refusal();
        Assert.StartsWith("my patch: two paths", refusal);
    }

    [Fact]
    public void Null_is_text_but_not_a_number()
    {
        CallTell(Instruction.Create(OpCodes.Ldnull), Instruction.Create(OpCodes.Ldnull));

        Assert.Equal(
            "my patch: the call to Helper.Tell needs System.Int32 as argument 2 but gets null.", Refusal());
    }

    [Fact]
    public void Any_object_is_not_text()
    {
        CallTell(
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Box, program.Weaver.Module.CorLibTypes.Int32.TypeDefOrRef),
            Instruction.Create(OpCodes.Ldarg_0));

        Assert.EndsWith("needs System.String as argument 1 but gets System.Object.", Refusal());
    }

    [Fact]
    public void A_written_out_number_is_not_text()
    {
        CallTell(Instruction.Create(OpCodes.Ldc_I4_1), Instruction.Create(OpCodes.Ldc_I4_1));

        Assert.EndsWith("needs System.String as argument 1 but gets a small number.", Refusal());
    }

    [Theory]
    [InlineData("Gone", "Expected one runtime method Helper.Gone, found 0.")]
    [InlineData("Twice", "Expected one runtime method Helper.Twice, found 2.")]
    public void A_runtime_method_must_exist_once(string name, string problem)
    {
        PatchException refused = Assert.Throws<PatchException>(() =>
            program.Weaver.Patch("my patch", () => program.Weaver.Runtime(TinyProgram.Helper, name)));

        Assert.Equal("my patch: " + problem, refused.Message);
    }

    private void CallTell(params Instruction[] arguments)
    {
        program.Weaver.Patch("my patch", () =>
        {
            IMethod tell = program.Weaver.Runtime(TinyProgram.Helper, "Tell");
            program.Run.AtStart(arguments.Append(Instruction.Create(OpCodes.Call, tell)));
        });
    }

    private string Refusal()
    {
        return Assert.Throws<PatchException>(program.Weaver.Finish).Message;
    }
}
