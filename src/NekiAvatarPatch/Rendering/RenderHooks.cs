using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Rendering;

public sealed class RenderHooks
{
    private const string RuntimeFolder = "Rendering.";

    private readonly Weaver weaver;

    public RenderHooks(Weaver weaver)
    {
        this.weaver = weaver;
    }

    public IMethod Method(string type, string name)
    {
        return weaver.Runtime(RuntimeFolder + type, name);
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
        weaver.Into(method).AtStart(added);
    }

    public void RunFirst(MethodDef method, string type, string name, params Instruction[] arguments)
    {
        List<Instruction> added = Copies(arguments).ToList();
        added.Add(Instruction.Create(OpCodes.Call, Method(type, name)));
        weaver.Into(method).AtStart(added);
    }

    public void ReturnEarly(MethodDef method, string type, string name, params Instruction[] arguments)
    {
        Instruction start = method.Body.Instructions[0];
        List<Instruction> added = Copies(arguments).ToList();
        added.Add(Instruction.Create(OpCodes.Call, Method(type, name)));
        added.Add(Instruction.Create(OpCodes.Brfalse, start));
        added.Add(Instruction.Create(OpCodes.Ret));
        weaver.Into(method).AtStart(added);
    }

    public void PassResultThrough(MethodDef method, string called, string type, string name)
    {
        WovenMethod code = weaver.Into(method);
        List<Instruction> calls = code.Code
            .Where(instruction => instruction.Operand is IMethod operand
                && operand.IsMethod && operand.Name == called)
            .ToList();
        if (calls.Count == 0)
        {
            throw new PatchException($"No call to '{called}' was found.");
        }
        foreach (Instruction call in calls)
        {
            code.After(call, Jumps.SkipNewCode, new[]
            {
                Instruction.Create(OpCodes.Call, Method(type, name)),
            });
        }
    }

    public void PassStoredThrough(MethodDef method, FieldDef field, string type, string name)
    {
        WovenMethod code = weaver.Into(method);
        List<Instruction> stores = code.Code
            .Where(instruction => instruction.OpCode == OpCodes.Stsfld && instruction.Operand == field)
            .ToList();
        foreach (Instruction store in stores)
        {
            code.Before(store, Jumps.RunNewCode, new[]
            {
                Instruction.Create(OpCodes.Call, Method(type, name)),
            });
        }
    }

    public void PassReturnThrough(MethodDef method, string type, string name)
    {
        WovenMethod code = weaver.Into(method);
        foreach (Instruction end in code.Returns)
        {
            code.Before(end, Jumps.RunNewCode, new[]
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
        MethodDef wrapper = AddWrapper(caller.DeclaringType, original, Method(type, name));
        foreach (Instruction call in calls)
        {
            weaver.Into(caller).Rewrite(call, call.OpCode, wrapper);
        }
    }

    public void HideWindow(TypeDef window)
    {
        ModuleDefMD target = weaver.Module;
        const string name = "SetVisibleCore";
        MethodSig signature = MethodSig.CreateInstance(
            target.CorLibTypes.Void, target.CorLibTypes.Boolean);
        MethodDef hide = new MethodDefUser(name, signature,
            MethodAttributes.Family | MethodAttributes.Virtual
            | MethodAttributes.HideBySig | MethodAttributes.ReuseSlot);
        IMethod original = new MemberRefUser(target, name, signature, window.BaseType);
        weaver.Add(window, hide, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Call, Method("RenderMode", "WindowVisible")),
            Instruction.Create(OpCodes.Call, original),
            Instruction.Create(OpCodes.Ret),
        });
    }

    private MethodDef AddWrapper(TypeDef home, MethodDef original, IMethod changeFirst)
    {
        MethodDef wrapper = new MethodDefUser(
            "NekiPlus" + original.Name, original.MethodSig.Clone(),
            MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig);
        List<Instruction> body = new List<Instruction>
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, changeFirst),
        };
        for (int index = 1; index < original.MethodSig.Params.Count; index++)
        {
            body.Add(Instruction.Create(OpCodes.Ldarg, wrapper.Parameters[index]));
        }
        body.Add(Instruction.Create(OpCodes.Call, original));
        body.Add(Instruction.Create(OpCodes.Ret));
        return weaver.Add(home, wrapper, body);
    }

    private static IEnumerable<Instruction> Copies(IEnumerable<Instruction> instructions)
    {
        return instructions.Select(instruction =>
            new Instruction(instruction.OpCode, instruction.Operand));
    }
}
