using NekiPlus.Runtime.Rendering.Client;
using Xunit;

namespace NekiPlus.Tests.Rendering;

public sealed class DiskCheckTests
{
    private const long Gigabyte = 1024L * 1024 * 1024;

    [Theory]
    [InlineData("NTFS", 500, 200, 2, DiskVerdict.Fine)]
    [InlineData("NTFS", 500, 51, 2, DiskVerdict.AlmostFull)]
    [InlineData("NTFS", 500, 2, 2, DiskVerdict.NotEnoughSpace)]
    [InlineData("NTFS", 500, 200, 8, DiskVerdict.Fine)]
    [InlineData("FAT32", 500, 200, 4, DiskVerdict.FileTooBig)]
    [InlineData("FAT32", 500, 200, 3, DiskVerdict.Fine)]
    public void A_drive_is_judged_by_space_and_format(
        string format, long total, long free, long file, DiskVerdict verdict)
    {
        DiskCheck check = Check(format, total, free, file);

        Assert.Equal(verdict, check.Verdict);
        Assert.Equal(verdict is DiskVerdict.NotEnoughSpace or DiskVerdict.FileTooBig, check.IsBlocked);
    }

    [Fact]
    public void Every_warning_names_the_drive()
    {
        Assert.Equal(string.Empty, Check("NTFS", 500, 200, 2).Message);
        Assert.StartsWith("this leaves only 49.0 GB free on D:.", Check("NTFS", 500, 51, 2).Message);
        Assert.StartsWith("not enough space on D:. it has 2.0 GB free.", Check("NTFS", 500, 2, 3).Message);
        Assert.StartsWith("D: is FAT32", Check("FAT32", 500, 200, 5).Message);
    }

    [Fact]
    public void A_folder_without_a_drive_has_no_check()
    {
        Assert.Null(DiskCheck.Of(string.Empty, 1));
    }

    private static DiskCheck Check(string format, long total, long free, long file)
    {
        return new DiskCheck("D:", format, total * Gigabyte, free * Gigabyte, file * Gigabyte);
    }
}
