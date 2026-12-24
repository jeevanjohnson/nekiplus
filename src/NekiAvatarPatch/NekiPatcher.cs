using dnlib.DotNet;
using dnlib.DotNet.Writer;
using NekiAvatarPatch.Rendering;

namespace NekiAvatarPatch;

public static class NekiPatcher
{
    public static void Patch(string inputPath, string outputPath)
    {
        ModuleDefMD module = ModuleDefMD.Load(File.ReadAllBytes(inputPath));

        Weaver weaver = new Weaver(module, GameRuntime.Load());

        weaver.Patch("avatar host", () => AvatarHostPatch.Apply(weaver));
        weaver.Patch("avatar gate", () => AvatarGatePatch.Apply(weaver));
        weaver.Patch("row avatars", () => RowAvatarOwnerPatch.Apply(weaver));
        weaver.Patch("launch notice", () => LaunchNoticePatch.Apply(weaver));
        weaver.Patch("rankings", () => RankingsPatch.Apply(weaver));
        weaver.Patch("replay videos", () => RenderPatch.Apply(weaver));
        weaver.Patch("logo", () => LogoPatch.Apply(module));
        weaver.Patch("icon", () => IconPatch.Apply(module));
        weaver.Finish();

        ModuleWriterOptions options = new ModuleWriterOptions(module);
        options.MetadataOptions.Flags |= MetadataFlags.PreserveAll;
        module.Write(outputPath, options);
    }

    public static string BuildId()
    {
        return typeof(NekiPatcher).Assembly.ManifestModule.ModuleVersionId.ToString();
    }
}
