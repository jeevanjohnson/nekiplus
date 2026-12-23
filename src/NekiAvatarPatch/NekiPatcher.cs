using dnlib.DotNet;
using dnlib.DotNet.Writer;
using NekiAvatarPatch.Rendering;

namespace NekiAvatarPatch;

public static class NekiPatcher
{
    public static void Patch(string inputPath, string outputPath)
    {
        ModuleDefMD module = ModuleDefMD.Load(File.ReadAllBytes(inputPath));

        AvatarHostPatch.Apply(module);
        AvatarGatePatch.Apply(module);
        RowAvatarOwnerPatch.Apply(module);
        ModuleDefMD runtime = GameRuntime.Load();
        LaunchNoticePatch.Apply(module, runtime);
        RankingsPatch.Apply(module, runtime);
        RenderPatch.Apply(module, runtime);

        ModuleWriterOptions options = new ModuleWriterOptions(module);
        options.MetadataOptions.Flags |= MetadataFlags.PreserveAll;
        module.Write(outputPath, options);
    }

    public static string BuildId()
    {
        return typeof(NekiPatcher).Assembly.ManifestModule.ModuleVersionId.ToString();
    }
}
