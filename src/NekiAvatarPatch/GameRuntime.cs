using dnlib.DotNet;

namespace NekiAvatarPatch;

public static class GameRuntime
{
    public const string FileName = "NekiPlus.Runtime.dll";

    private const string Namespace = "NekiPlus.Runtime.";

    public static byte[] Bytes()
    {
        return PatcherFile.Bytes(FileName);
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
}
