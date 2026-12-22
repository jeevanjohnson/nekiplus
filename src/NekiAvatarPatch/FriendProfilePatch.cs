using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

public static class FriendProfilePatch
{
    public static TypeDef Apply(
        ModuleDefMD module, ModuleDefMD runtime, NekiHelpers helpers)
    {
        MethodDef delete = ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(module).Where(method =>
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
        Hook(module, runtime, helpers, rename, "Rename", OpCodes.Blt);
        Hook(module, runtime, helpers, clone, "Clone", OpCodes.Blt);
        Hook(module, runtime, helpers, merge, "Merge", OpCodes.Brfalse);
        Hook(module, runtime, helpers, delete, "Delete", OpCodes.Brtrue);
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
        ModuleDefMD module, ModuleDefMD runtime, NekiHelpers helpers,
        MethodDef method, string operation, OpCode failure)
    {
        IList<Instruction> body = method.Body.Instructions;
        foreach (Instruction end in body.Where(instruction =>
            instruction.OpCode == OpCodes.Ret).ToArray())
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
                GameRuntime.Method(module, runtime, "FriendBook", "Shared")));
            hook.Add(Instruction.Create(OpCodes.Ldarg_0));
            if (operation != "Delete")
            {
                hook.Add(Instruction.Create(OpCodes.Ldarg_1));
            }
            hook.Add(Instruction.Create(OpCodes.Callvirt,
                GameRuntime.Method(module, runtime, "FriendBook", operation)));
            hook.Add(Instruction.Create(OpCodes.Call, helpers.ReloadLeaderboard));
            hook.Add(done);
            RankingDropdownPatch.ReplaceKeepingBranches(body, end, hook);
        }
    }
}
