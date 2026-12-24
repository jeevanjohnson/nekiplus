using System.Buffers.Binary;
using dnlib.DotNet;
using dnlib.W32Resources;
using NekiAvatarPatch;
using NekiAvatarPatch.Weaving;
using NekiPlus.Tests.Weaving;
using Xunit;

namespace NekiPlus.Tests;

public sealed class LogoPatchTests : IClassFixture<PatchedNeki>
{
    private const int PngWidthAt = 16;
    private const int PngHeightAt = 20;
    private const int IconPictures = 3;
    private const int IconLists = 14;

    private readonly PatchedNeki neki;

    public LogoPatchTests(PatchedNeki neki)
    {
        this.neki = neki;
    }

    [Theory]
    [InlineData("neki.Textures.menu-neki.png")]
    [InlineData("neki.Textures.menu-neki@2x.png")]
    public void The_logo_is_ours_and_as_big_as_nekis(string picture)
    {
        byte[] before = Stored(neki.Original)[picture];
        byte[] after = Stored(neki.Module)[picture];

        Assert.Equal(PatcherFile.Bytes(picture), after);
        Assert.NotEqual(before, after);
        Assert.Equal(Size(before), Size(after));
    }

    [Fact]
    public void Every_other_file_neki_stores_stays_the_same()
    {
        Dictionary<string, byte[]> before = Stored(neki.Original);
        Dictionary<string, byte[]> after = Stored(neki.Module);

        Assert.All(
            before.Where(file => !LogoPatch.Pictures.Contains(file.Key)),
            file => Assert.Equal(file.Value, after[file.Key]));
    }

    [Fact]
    public void The_exe_holds_every_picture_of_our_icon()
    {
        IconFile icon = IconFile.Read(PatcherFile.Bytes(IconPatch.FileName), firstNumber: 1);

        Assert.Equal(icon.Pictures, ExeFiles(neki.Module, IconPictures));
        Assert.Equal(new[] { icon.List }, ExeFiles(neki.Module, IconLists));
    }

    [Fact]
    public void A_neki_without_the_logo_is_refused()
    {
        ModuleDef other = new ModuleDefUser("other.exe");

        PatchException problem = Assert.Throws<PatchException>(() => LogoPatch.Apply(other));

        Assert.Contains("menu-neki.png", problem.Message);
    }

    [Fact]
    public void A_neki_without_an_icon_is_refused()
    {
        ModuleDef other = new ModuleDefUser("other.exe");

        Assert.Throws<PatchException>(() => IconPatch.Apply(other));
    }

    private static Dictionary<string, byte[]> Stored(ModuleDef module)
    {
        return module.Resources.OfType<EmbeddedResource>().ToDictionary(
            resource => resource.Name.String,
            resource => resource.CreateReader().ToArray());
    }

    private static List<byte[]> ExeFiles(ModuleDef module, int kind)
    {
        return module.Win32Resources.Root.Directories
            .Single(folder => folder.Name == new ResourceName(kind))
            .Directories
            .Select(file => file.Data.Single().CreateReader().ToArray())
            .ToList();
    }

    private static (int Width, int Height) Size(byte[] png)
    {
        return (
            BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(PngWidthAt)),
            BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(PngHeightAt)));
    }
}
