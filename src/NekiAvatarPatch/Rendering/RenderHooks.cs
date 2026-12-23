using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Rendering;

public sealed class RenderHooks
{
    private const string RuntimeFolder = "Rendering.";

    private readonly ModuleDefMD module;
    private readonly ModuleDefMD runtime;

    public RenderHooks(ModuleDefMD module, ModuleDefMD runtime)
    {
        this.module = module;
        this.runtime = runtime;
    }

    public IMethod Method(string type, string name)
    {
        return GameRuntime.Method(module, runtime, RuntimeFolder + type, name);
    }

    public void Replace(MethodDef method, string type, string name, params Instruction[] arguments)
    {
        List<Instruction> added = Copies(arguments).ToList();
        added.Add(Instruction.Create(OpCodes.Call, Method(type, name)));
        When("get_IsExport", method, added.ToArray());
    }

    public void Skip(MethodDef method, params Instruction[] result)
    {
        When("get_IsOn", method, result);
    }

    public void When(string condition, MethodDef method, params Instruction[] result)
    {
        SkipWhile("RenderMode", condition, method, result);
    }

    public void SkipWhile(string type, string condition, MethodDef method, params Instruction[] result)
    {
        Instruction start = method.Body.Instructions[0];
        List<Instruction> added = new List<Instruction>
        {
            Instruction.Create(OpCodes.Call, Method(type, condition)),
            Instruction.Create(OpCodes.Brfalse, start),
        };
        added.AddRange(result);
        added.Add(Instruction.Create(OpCodes.Ret));
        AtStart(method, added);
    }

    public void RunFirst(MethodDef method, string type, string name, params Instruction[] arguments)
    {
        List<Instruction> added = Copies(arguments).ToList();
        added.Add(Instruction.Create(OpCodes.Call, Method(type, name)));
        AtStart(method, added);
    }

    public void ReturnEarly(MethodDef method, string type, string name, params Instruction[] arguments)
    {
        Instruction start = method.Body.Instructions[0];
        List<Instruction> added = Copies(arguments).ToList();
        added.Add(Instruction.Create(OpCodes.Call, Method(type, name)));
        added.Add(Instruction.Create(OpCodes.Brfalse, start));
        added.Add(Instruction.Create(OpCodes.Ret));
        AtStart(method, added);
    }

    public void PassResultThrough(IList<Instruction> body, string called, string type, string name)
    {
        List<Instruction> calls = body
            .Where(instruction => instruction.Operand is IMethod method
                && method.IsMethod && method.Name == called)
            .ToList();
        if (calls.Count == 0)
        {
            throw new PatchException($"No call to '{called}' was found.");
        }
        foreach (Instruction call in calls)
        {
            RankingDropdownPatch.InsertAfter(body, call, new[]
            {
                Instruction.Create(OpCodes.Call, Method(type, name)),
            });
        }
    }

    public void PassStoredThrough(IList<Instruction> body, FieldDef field, string type, string name)
    {
        List<Instruction> stores = body
            .Where(instruction => instruction.OpCode == OpCodes.Stsfld && instruction.Operand == field)
            .ToList();
        foreach (Instruction store in stores)
        {
            RankingDropdownPatch.InsertBeforeTarget(body, store, new[]
            {
                Instruction.Create(OpCodes.Call, Method(type, name)),
            });
        }
    }

    public void PassReturnThrough(MethodDef method, string type, string name)
    {
        IList<Instruction> body = method.Body.Instructions;
        foreach (Instruction end in body.Where(instruction => instruction.OpCode == OpCodes.Ret).ToList())
        {
            RankingDropdownPatch.InsertBeforeTarget(body, end, new[]
            {
                Instruction.Create(OpCodes.Call, Method(type, name)),
            });
        }
    }

    public void PassFirstArgumentThrough(MethodDef caller, string called, string type, string name)
    {
        List<Instruction> calls = caller.Body.Instructions
            .Where(instruction => instruction.Operand is IMethod method && method.Name == called)
            .ToList();
        MethodDef original = ((IMethod)calls[0].Operand).ResolveMethodDefThrow();
        MethodDef wrapper = Wrapper(original, Method(type, name));
        caller.DeclaringType.Methods.Add(wrapper);
        foreach (Instruction call in calls)
        {
            call.Operand = wrapper;
        }
    }

    public void HideWindow(ModuleDefMD target, TypeDef window)
    {
        const string name = "SetVisibleCore";
        MethodSig signature = MethodSig.CreateInstance(
            target.CorLibTypes.Void, target.CorLibTypes.Boolean);
        MethodDef hide = new MethodDefUser(name, signature,
            MethodAttributes.Family | MethodAttributes.Virtual
            | MethodAttributes.HideBySig | MethodAttributes.ReuseSlot)
        {
            Body = new CilBody(),
        };
        IMethod original = new MemberRefUser(target, name, signature, window.BaseType);
        foreach (Instruction instruction in new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Call, Method("RenderMode", "WindowVisible")),
            Instruction.Create(OpCodes.Call, original),
            Instruction.Create(OpCodes.Ret),
        })
        {
            hide.Body.Instructions.Add(instruction);
        }
        window.Methods.Add(hide);
    }

    private static MethodDef Wrapper(MethodDef original, IMethod changeFirst)
    {
        MethodDef wrapper = new MethodDefUser(
            "NekiPlus" + original.Name, original.MethodSig.Clone(),
            MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig)
        {
            Body = new CilBody(),
        };
        IList<Instruction> body = wrapper.Body.Instructions;
        body.Add(Instruction.Create(OpCodes.Ldarg_0));
        body.Add(Instruction.Create(OpCodes.Call, changeFirst));
        for (int index = 1; index < original.MethodSig.Params.Count; index++)
        {
            body.Add(Instruction.Create(OpCodes.Ldarg, wrapper.Parameters[index]));
        }
        body.Add(Instruction.Create(OpCodes.Call, original));
        body.Add(Instruction.Create(OpCodes.Ret));
        return wrapper;
    }

    private static void AtStart(MethodDef method, List<Instruction> added)
    {
        IList<Instruction> body = method.Body.Instructions;
        RankingDropdownPatch.InsertBefore(body, body[0], added);
    }

    private static IEnumerable<Instruction> Copies(IEnumerable<Instruction> instructions)
    {
        return instructions.Select(instruction =>
            new Instruction(instruction.OpCode, instruction.Operand));
    }
}
