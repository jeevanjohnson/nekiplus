using System.Reflection;
using dnlib.DotNet;
using dnlib.DotNet.Emit;
using NekiAvatarPatch.Weaving;
using MethodAttributes = dnlib.DotNet.MethodAttributes;
using MethodImplAttributes = dnlib.DotNet.MethodImplAttributes;
using TypeAttributes = dnlib.DotNet.TypeAttributes;

namespace NekiPlus.Tests.Weaving;

// A made-up game with one method, Run(pick), and a made-up runtime for it to call.
// Every step writes its digit behind the trail, so the result tells what ran, in which order.
public sealed class TinyProgram
{
    public const string Helper = "Helper";

    private const string HomeName = "Program";
    private const string RunName = "Run";

    private readonly ModuleDefMD module;

    public TinyProgram(Func<Local, Instruction[]> code, Action<MethodDef>? shape = null)
    {
        module = Reload(NewGame(code, shape));
        Weaver = new Weaver(module, Reload(NewRuntime()));
        Trail = Method.Body.Variables[0];
    }

    public Weaver Weaver { get; }

    public Local Trail { get; }

    public MethodDef Method => module.Find(HomeName, isReflectionName: false).FindMethod(RunName);

    public WovenMethod Run => Weaver.Into(Method);

    public static Instruction[] Step(Local trail, int digit)
    {
        return new[]
        {
            Instruction.Create(OpCodes.Ldloc, trail),
            Instruction.Create(OpCodes.Ldc_I4, 10),
            Instruction.Create(OpCodes.Mul),
            Instruction.Create(OpCodes.Ldc_I4, digit),
            Instruction.Create(OpCodes.Add),
            Instruction.Create(OpCodes.Stloc, trail),
        };
    }

    public Instruction[] Step(int digit)
    {
        return Step(Trail, digit);
    }

    public Instruction StartOfStep(int digit)
    {
        Instruction number = Run.Place($"step {digit}", instruction =>
            instruction.IsLdcI4() && instruction.GetLdcI4Value() == digit);
        return Run.Code[Run.Code.ToList().IndexOf(number) - 3];
    }

    public int Play(int pick = 0)
    {
        Weaver.Finish();
        using MemoryStream saved = new MemoryStream();
        module.Write(saved);
        MethodInfo run = Assembly.Load(saved.ToArray()).GetType(HomeName)!.GetMethod(RunName)!;
        return (int)run.Invoke(null, new object[] { pick })!;
    }

    private static ModuleDefUser NewGame(Func<Local, Instruction[]> code, Action<MethodDef>? shape)
    {
        ModuleDefUser game = NewModule("TinyGame");
        MethodDef run = NewMethod(RunName, MethodSig.CreateStatic(game.CorLibTypes.Int32, game.CorLibTypes.Int32));
        Local trail = run.Body.Variables.Add(new Local(game.CorLibTypes.Int32));
        run.Body.InitLocals = true;
        foreach (Instruction instruction in code(trail))
        {
            run.Body.Instructions.Add(instruction);
        }
        AddType(game, "", HomeName).Methods.Add(run);
        shape?.Invoke(run);
        return game;
    }

    private static ModuleDefUser NewRuntime()
    {
        ModuleDefUser runtime = NewModule("NekiPlus.Runtime");
        ICorLibTypes types = runtime.CorLibTypes;
        TypeDef helper = AddType(runtime, "NekiPlus.Runtime", Helper);
        helper.Methods.Add(Empty("Tell", types.Void, types.String, types.Int32));
        helper.Methods.Add(Empty("Twice", types.Void));
        helper.Methods.Add(Empty("Twice", types.Void, types.Int32));
        return runtime;
    }

    private static MethodDef Empty(string name, TypeSig result, params TypeSig[] arguments)
    {
        MethodDef method = NewMethod(name, MethodSig.CreateStatic(result, arguments));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        return method;
    }

    private static MethodDef NewMethod(string name, MethodSig signature)
    {
        return new MethodDefUser(
            name, signature, MethodImplAttributes.IL, MethodAttributes.Public | MethodAttributes.Static)
        {
            Body = new CilBody(),
        };
    }

    private static TypeDef AddType(ModuleDef module, string space, string name)
    {
        TypeDef type = new TypeDefUser(space, name, module.CorLibTypes.Object.TypeDefOrRef)
        {
            Attributes = TypeAttributes.Public,
        };
        module.Types.Add(type);
        return type;
    }

    private static ModuleDefUser NewModule(string name)
    {
        ModuleDefUser module = new ModuleDefUser(name + ".dll") { Kind = ModuleKind.Dll };
        new AssemblyDefUser(name, new Version(1, 0)).Modules.Add(module);
        return module;
    }

    private static ModuleDefMD Reload(ModuleDefUser made)
    {
        using MemoryStream saved = new MemoryStream();
        made.Write(saved);
        return ModuleDefMD.Load(saved.ToArray());
    }
}
