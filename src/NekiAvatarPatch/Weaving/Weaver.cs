using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Weaving;

// Adds nekiplus's own code to neki and knows the rules for doing that safely.
public sealed class Weaver
{
    internal const string NoPatch = "patcher";

    private readonly ModuleDefMD runtime;
    private readonly Dictionary<MethodDef, WovenMethod> woven = new();
    private readonly Dictionary<Instruction, string> patchOf = new();
    private string currentPatch = NoPatch;

    public Weaver(ModuleDefMD module, ModuleDefMD runtime)
    {
        Module = module;
        this.runtime = runtime;
    }

    public ModuleDefMD Module { get; }

    public void Patch(string name, Action apply)
    {
        Patch(name, () =>
        {
            apply();
            return true;
        });
    }

    public T Patch<T>(string name, Func<T> apply)
    {
        string outerPatch = currentPatch;
        currentPatch = name;
        try
        {
            return apply();
        }
        catch (Exception problem) when (problem is not PatchException { Patch: not null })
        {
            throw PatchException.From(name, problem);
        }
        finally
        {
            currentPatch = outerPatch;
        }
    }

    public WovenMethod Into(MethodDef method)
    {
        if (!method.HasBody)
        {
            throw new PatchException($"'{method.FullName}' has no code to weave into.");
        }
        if (!woven.TryGetValue(method, out WovenMethod? known))
        {
            known = new WovenMethod(method, Remember);
            woven.Add(method, known);
        }
        return known;
    }

    public MethodDef Add(TypeDef home, MethodDef method, IEnumerable<Instruction> code)
    {
        method.Body ??= new CilBody();
        home.Methods.Add(method);
        Into(method).Append(code);
        return method;
    }

    public TypeDef RuntimeType(string name)
    {
        return GameRuntime.Type(runtime, name);
    }

    public IMethod Runtime(string type, string name)
    {
        MethodDef method = ModuleSearch.Single(
            RuntimeType(type).Methods.Where(candidate => candidate.Name == name),
            $"runtime method {type}.{name}");
        return Module.Import(method);
    }

    public void Finish()
    {
        CheckRuntimeCalls();
        foreach (WovenMethod method in woven.Values)
        {
            method.ResizeBranches();
        }
    }

    private void Remember(Instruction added)
    {
        patchOf[added] = currentPatch;
    }

    private void CheckRuntimeCalls()
    {
        RuntimeCallCheck check = new RuntimeCallCheck(runtime.Assembly.Name);
        foreach (MethodDef method in ModuleSearch.MethodsWithBodies(Module).Where(check.HasRuntimeCall))
        {
            check.Run(method, call => patchOf.GetValueOrDefault(call, NoPatch));
        }
    }
}
