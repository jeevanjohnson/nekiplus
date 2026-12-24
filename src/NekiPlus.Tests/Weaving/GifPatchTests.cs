using dnlib.DotNet;
using dnlib.DotNet.Emit;
using NekiAvatarPatch;
using Xunit;

namespace NekiPlus.Tests.Weaving;

public sealed class GifPatchTests : IClassFixture<PatchedNeki>
{
    private readonly ModuleDefMD module;

    public GifPatchTests(PatchedNeki neki)
    {
        module = neki.Module;
    }

    // The gif has to be there before neki loads the new picture. A failed pick must not get here.
    [Fact]
    public void The_gif_is_saved_after_the_still_picture_and_before_the_reload()
    {
        MethodDef pick = Calling("Picked");
        IList<Instruction> body = pick.Body.Instructions;
        int call = IndexOf(body, "Picked");
        Instruction start = body[call - 2];

        Assert.Equal(new[] { 0, 1 }, new[] { body[call - 2], body[call - 1] }
            .Select(load => load.GetLocal(pick.Body.Variables).Index));
        Assert.Equal(OpCodes.Call, body[call + 1].OpCode);
        Assert.StartsWith("Profile picture set", (string)body[call + 2].Operand);
        Instruction jump = Assert.Single(body, instruction => instruction.Operand == start);
        Assert.Contains("File::Move", body[body.IndexOf(jump) - 1].ToString());
    }

    [Fact]
    public void Every_texture_made_from_a_file_is_reported()
    {
        IList<Instruction> body = Calling("Loaded").Body.Instructions;

        Instruction[] ends = body.Where(instruction => instruction.OpCode == OpCodes.Ret).ToArray();

        Assert.NotEmpty(ends);
        Assert.All(ends, end => Assert.Equal(
            new[] { OpCodes.Dup, OpCodes.Ldarg_0, OpCodes.Call },
            body.Skip(body.IndexOf(end) - 3).Take(3).Select(instruction => instruction.OpCode)));
    }

    private MethodDef Calling(string name)
    {
        return ModuleSearch.MethodsWithBodies(module)
            .Single(method => IndexOf(method.Body.Instructions, name) >= 0);
    }

    private static int IndexOf(IList<Instruction> body, string name)
    {
        return body.ToList().FindIndex(instruction => instruction.Operand is IMethod called
            && called.Name == name && called.DeclaringType.Name == "GifHost");
    }
}
