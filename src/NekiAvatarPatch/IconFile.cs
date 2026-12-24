using System.Buffers.Binary;

namespace NekiAvatarPatch;

// An .ico file, split the way Windows stores an icon inside an exe:
// a list of pictures, and each picture on its own under a number.
public sealed class IconFile
{
    private const int HeaderSize = 6;
    private const int CountAt = 4;
    private const int FileEntrySize = 16;
    private const int StoredEntrySize = 14;
    private const int SharedEntrySize = 12;
    private const int LengthAt = 8;
    private const int StartAt = 12;

    private IconFile(byte[] list, IReadOnlyList<byte[]> pictures)
    {
        List = list;
        Pictures = pictures;
    }

    public byte[] List { get; }

    public IReadOnlyList<byte[]> Pictures { get; }

    public static IconFile Read(byte[] file, int firstNumber)
    {
        int count = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(CountAt));
        byte[] list = new byte[HeaderSize + count * StoredEntrySize];
        file.AsSpan(0, HeaderSize).CopyTo(list);

        List<byte[]> pictures = new List<byte[]>();
        for (int index = 0; index < count; index++)
        {
            ReadOnlySpan<byte> entry = file.AsSpan(HeaderSize + index * FileEntrySize, FileEntrySize);
            Span<byte> stored = list.AsSpan(HeaderSize + index * StoredEntrySize, StoredEntrySize);
            entry[..SharedEntrySize].CopyTo(stored);
            ushort number = checked((ushort)(firstNumber + index));
            BinaryPrimitives.WriteUInt16LittleEndian(stored[SharedEntrySize..], number);
            pictures.Add(PictureOf(file, entry));
        }
        return new IconFile(list, pictures);
    }

    private static byte[] PictureOf(byte[] file, ReadOnlySpan<byte> entry)
    {
        int length = BinaryPrimitives.ReadInt32LittleEndian(entry[LengthAt..]);
        int start = BinaryPrimitives.ReadInt32LittleEndian(entry[StartAt..]);
        return file.AsSpan(start, length).ToArray();
    }
}
