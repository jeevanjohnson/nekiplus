using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

public static class FriendProfilePatch
{
    public static TypeDef Apply(
        Weaver weaver, NekiHelpers helpers)
    {
        MethodDef delete = ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(weaver.Module).Where(method =>
                ModuleSearch.LoadsString(method,
                    "The profile in use cannot be deleted.")),
            "profile delete");
        TypeDef store = delete.DeclaringType;
        MethodDef rename = FindTransfer(store, "Move");
        MethodDef clone = FindTransfer(store, "Copy");
        MethodDef merge = ModuleSearch.Single(store.Methods.Where(method =>
            method.HasBody && method.IsStatic
            && HasTwoNames(method)
            && method.ReturnType.ElementType == ElementType.Class),
            "profile merge");
        Hook(weaver, helpers, rename, "Rename", OpCodes.Blt);
        Hook(weaver, helpers, clone, "Clone", OpCodes.Blt);
        Hook(weaver, helpers, merge, "Merge", OpCodes.Brfalse);
        Hook(weaver, helpers, delete, "Delete", OpCodes.Brtrue);
        return store;
    }

    private static bool HasTwoNames(MethodDef method)
    {
        return method.MethodSig.Params.Count == 2
            && method.MethodSig.Params.All(parameter =>
                parameter.ElementType == ElementType.String);
    }

    private static MethodDef FindTransfer(TypeDef store, string call)
    {
        return ModuleSearch.Single(store.Methods.Where(method =>
            method.HasBody && method.IsStatic && HasTwoNames(method)
            && method.ReturnType.ElementType == ElementType.I4
            && method.Body.Instructions.Any(instruction =>
                instruction.Operand is IMethod called
                && called.Name == call)), "profile " + call);
    }

    private static void Hook(
        Weaver weaver, NekiHelpers helpers,
        MethodDef method, string operation, OpCode failure)
    {
        WovenMethod code = weaver.Into(method);
        foreach (Instruction end in code.Returns)
        {
            Instruction done = Instruction.Create(OpCodes.Ret);
            List<Instruction> hook = new()
            {
                Instruction.Create(OpCodes.Dup),
            };
            if (failure == OpCodes.Blt)
            {
                hook.Add(Instruction.Create(OpCodes.Ldc_I4_0));
            }
            hook.Add(Instruction.Create(failure, done));
            hook.Add(Instruction.Create(OpCodes.Call, helpers.ProfileStore));
            hook.Add(Instruction.Create(OpCodes.Call,
                weaver.Runtime("FriendBook", "Shared")));
            hook.Add(Instruction.Create(OpCodes.Ldarg_0));
            if (operation != "Delete")
            {
                hook.Add(Instruction.Create(OpCodes.Ldarg_1));
            }
            hook.Add(Instruction.Create(OpCodes.Callvirt,
                weaver.Runtime("FriendBook", operation)));
            hook.Add(Instruction.Create(OpCodes.Call, helpers.ReloadLeaderboard));
            hook.Add(done);
            code.Replace(new[] { end }, hook);
        }
    }
}
