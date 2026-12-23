using NekiPlus.Core.Launching;
using Xunit;

namespace NekiPlus.Tests.Launching;

public sealed class FolderCopyTests : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("nekiplus-test-");

    [Fact]
    public void CopiesEveryFileAndFolderAndReportsEachFile()
    {
        string source = Path.Combine(root.FullName, "source");
        string target = Path.Combine(root.FullName, "target");
        Directory.CreateDirectory(Path.Combine(source, "empty"));
        Directory.CreateDirectory(Path.Combine(source, "a", "b"));
        File.WriteAllText(Path.Combine(source, "top.txt"), "top");
        File.WriteAllText(Path.Combine(source, "a", "b", "deep.txt"), "deep");
        List<float> parts = new List<float>();

        FolderCopy.Copy(source, target, parts.Add);

        Assert.Equal("top", File.ReadAllText(Path.Combine(target, "top.txt")));
        Assert.Equal("deep", File.ReadAllText(Path.Combine(target, "a", "b", "deep.txt")));
        Assert.True(Directory.Exists(Path.Combine(target, "empty")));
        Assert.Equal(new[] { 0.5f, 1f }, parts);
    }

    public void Dispose()
    {
        root.Delete(recursive: true);
    }
}
