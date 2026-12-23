using System;
using System.IO;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class DiskCheck
    {
        private const long Fat32MostBytes = 4L * 1024 * 1024 * 1024;
        private const double LowestFreeShare = 0.10;

        public DiskCheck(string drive, string format,
            long totalBytes, long freeBytes, long fileBytes)
        {
            Drive = drive;
            FreeBytes = freeBytes;
            FileBytes = fileBytes;
            Verdict = Judge(format, totalBytes);
        }

        public string Drive { get; }

        public long FreeBytes { get; }

        public long FileBytes { get; }

        public long FreeAfterBytes => Math.Max(0, FreeBytes - FileBytes);

        public DiskVerdict Verdict { get; }

        public bool IsBlocked => Verdict == DiskVerdict.NotEnoughSpace
            || Verdict == DiskVerdict.FileTooBig;

        public string Message
        {
            get
            {
                switch (Verdict)
                {
                    case DiskVerdict.AlmostFull:
                        return "this leaves only "
                            + SizeText.Of(FreeAfterBytes) + " free on "
                            + Drive + ". pick another folder or"
                            + " lower the quality.";
                    case DiskVerdict.NotEnoughSpace:
                        return "not enough space on " + Drive + ". it has "
                            + SizeText.Of(FreeBytes) + " free. pick another"
                            + " drive or lower the quality.";
                    case DiskVerdict.FileTooBig:
                        return Drive + " is FAT32, which can't hold files"
                            + " over 4 GB. lower the quality or pick"
                            + " another drive.";
                    default:
                        return string.Empty;
                }
            }
        }

        public static DiskCheck? Of(string folder, long fileBytes)
        {
            try
            {
                string root = Path.GetPathRoot(Path.GetFullPath(folder))!;
                DriveInfo drive = new DriveInfo(root);
                return new DiskCheck(
                    root.TrimEnd('\\'), drive.DriveFormat,
                    drive.TotalSize, drive.AvailableFreeSpace, fileBytes);
            }
            catch (Exception problem) when (problem is IOException
                || problem is ArgumentException
                || problem is UnauthorizedAccessException)
            {
                return null;
            }
        }

        private DiskVerdict Judge(string format, long totalBytes)
        {
            bool isFat32 = format.Equals(
                "FAT32", StringComparison.OrdinalIgnoreCase);
            if (isFat32 && FileBytes >= Fat32MostBytes)
            {
                return DiskVerdict.FileTooBig;
            }
            if (FileBytes >= FreeBytes)
            {
                return DiskVerdict.NotEnoughSpace;
            }
            return FreeBytes - FileBytes < totalBytes * LowestFreeShare
                ? DiskVerdict.AlmostFull : DiskVerdict.Fine;
        }
    }
}
