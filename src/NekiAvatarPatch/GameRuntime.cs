using dnlib.DotNet;

namespace NekiAvatarPatch;

public static class GameRuntime
{
    public const string FileName = "NekiPlus.Runtime.dll";

    private const string Namespace = "NekiPlus.Runtime.";

    public static byte[] Bytes()
    {
        using Stream? resource = typeof(GameRuntime).Assembly.GetManifestResourceStream(FileName);
        if (resource == null)
        {
            throw new PatchException($"{FileName} is missing from the patcher.");
        }
        using MemoryStream copy = new MemoryStream();
        resource.CopyTo(copy);
        return copy.ToArray();
    }

    public static ModuleDefMD Load()
    {
        return ModuleDefMD.Load(Bytes());
    }

    public static TypeDef Type(ModuleDefMD runtime, string name)
    {
        return runtime.Find(Namespace + name, isReflectionName: false)
            ?? throw new PatchException($"Runtime type '{name}' was not found.");
    }

    public static IMethod Method(ModuleDefMD target, ModuleDefMD runtime, string type, string name)
    {
        MethodDef method = ModuleSearch.Single(
            Type(runtime, type).Methods.Where(candidate => candidate.Name == name),
            $"runtime method {type}.{name}");
        return target.Import(method);
    }
}
