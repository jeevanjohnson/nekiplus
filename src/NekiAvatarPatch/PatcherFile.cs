namespace NekiAvatarPatch;

public static class PatcherFile
{
    public static byte[] Bytes(string name)
    {
        using Stream? resource = typeof(PatcherFile).Assembly.GetManifestResourceStream(name);
        if (resource == null)
        {
            throw new PatchException($"{name} is missing from the patcher.");
        }
        using MemoryStream copy = new MemoryStream();
        resource.CopyTo(copy);
        return copy.ToArray();
    }
}
