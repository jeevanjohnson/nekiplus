using dnlib.DotNet;
using NekiAvatarPatch;

namespace NekiPlus.Tests.Weaving;

public sealed class PatchedNeki : IDisposable
{
    private readonly FakeInstall install = new();

    public PatchedNeki()
    {
        string patched = Path.Combine(install.Root, "patched.exe");
        NekiPatcher.Patch(install.OriginalExe, patched);
        Module = ModuleDefMD.Load(File.ReadAllBytes(patched));
    }

    public ModuleDefMD Module { get; }

    public void Dispose()
    {
        Module.Dispose();
        install.Dispose();
    }
}
