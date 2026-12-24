using dnlib.DotNet;

namespace NekiAvatarPatch;

// Every logo inside neki is drawn from these two pictures.
public static class LogoPatch
{
    public static readonly IReadOnlyList<string> Pictures = new[]
    {
        "neki.Textures.menu-neki.png",
        "neki.Textures.menu-neki@2x.png",
    };

    public static void Apply(ModuleDef module)
    {
        foreach (string picture in Pictures)
        {
            Replace(module.Resources, picture);
        }
    }

    private static void Replace(IList<Resource> stored, string picture)
    {
        Resource nekis = ModuleSearch.Single(
            stored.Where(resource => resource.Name == picture),
            $"logo picture '{picture}'");
        byte[] ours = PatcherFile.Bytes(picture);
        stored[stored.IndexOf(nekis)] = new EmbeddedResource(picture, ours, nekis.Attributes);
    }
}
