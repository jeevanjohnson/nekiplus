using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Rendering;

// Tells nekiplus which picture the player picked, and each texture neki makes from a picture file.
public static class GifPatch
{
    private const string Host = "Ui.GifHost";

    public static void Apply(Weaver weaver, ProfilePictureParts parts, RenderHooks hooks)
    {
        weaver.Into(parts.Pick).Before(parts.PickIsSaved, Jumps.RunNewCode, new[]
        {
            Instruction.Create(OpCodes.Ldloc, parts.PickedPath),
            Instruction.Create(OpCodes.Ldloc, parts.StillPath),
            Instruction.Create(OpCodes.Call, hooks.Method(Host, "Picked")),
        });

        WovenMethod load = weaver.Into(parts.LoadFile);
        foreach (Instruction end in load.Returns)
        {
            load.Before(end, Jumps.RunNewCode, new[]
            {
                Instruction.Create(OpCodes.Dup),
                Instruction.Create(OpCodes.Ldarg_0),
                Instruction.Create(OpCodes.Call, hooks.Method(Host, "Loaded")),
            });
        }
    }
}
