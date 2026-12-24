using dnlib.DotNet;
using dnlib.IO;
using dnlib.W32Resources;

namespace NekiAvatarPatch;

// Neki's window, taskbar and tray icon all come from the icon stored in its exe.
public static class IconPatch
{
    public const string FileName = "nekiplus.ico";

    private const int PictureKind = 3;
    private const int ListKind = 14;
    private const int FirstPicture = 1;

    public static void Apply(ModuleDef module)
    {
        ResourceDirectory stored = module.Win32Resources?.Root
            ?? throw new PatchException("neki.exe has no icon.");
        ResourceDirectory pictures = Folder(stored, PictureKind, "icon pictures");
        ResourceDirectory lists = Folder(stored, ListKind, "icon list");
        ResourceDirectory list = ModuleSearch.Single(lists.Directories, "icon");
        ResourceData nekis = ModuleSearch.Single(list.Data, "icon language");

        IconFile icon = IconFile.Read(PatcherFile.Bytes(FileName), FirstPicture);
        list.Data[0] = Data(nekis.Name, icon.List);
        pictures.Directories.Clear();
        for (int index = 0; index < icon.Pictures.Count; index++)
        {
            ResourceDirectory picture = new ResourceDirectoryUser(new ResourceName(FirstPicture + index));
            picture.Data.Add(Data(nekis.Name, icon.Pictures[index]));
            pictures.Directories.Add(picture);
        }
    }

    private static ResourceDirectory Folder(ResourceDirectory stored, int kind, string description)
    {
        return ModuleSearch.Single(
            stored.Directories.Where(folder => folder.Name == new ResourceName(kind)),
            description);
    }

    private static ResourceData Data(ResourceName language, byte[] bytes)
    {
        DataReaderFactory reader = ByteArrayDataReaderFactory.Create(bytes, filename: null);
        return new ResourceData(language, reader, 0, (uint)bytes.Length);
    }
}
