using dnlib.DotNet;
using dnlib.DotNet.Writer;

namespace NekiAvatarPatch;

public static class NekiPatcher
{
    public static void Patch(string inputPath, string outputPath)
    {
        ModuleDefMD module = ModuleDefMD.Load(File.ReadAllBytes(inputPath));

        AvatarHostPatch.Apply(module);
        AvatarGatePatch.Apply(module);
        RowAvatarOwnerPatch.Apply(module);
        LaunchNoticePatch.Apply(module);
        GlobalPpRankingPatch.Apply(module, GameRuntime.Load());

        ModuleWriterOptions options = new ModuleWriterOptions(module);
        options.MetadataOptions.Flags |= MetadataFlags.PreserveAll;
        module.Write(outputPath, options);
    }

    public static string BuildId()
    {
        return typeof(NekiPatcher).Assembly.ManifestModule.ModuleVersionId.ToString();
    }
}
