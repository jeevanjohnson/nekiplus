using System;
using System.IO.MemoryMappedFiles;

namespace NekiPlus.Runtime.Rendering.Video
{
    public sealed class PictureShare : IDisposable
    {
        public const int MostWidth = 1920;
        public const int MostHeight = 1200;

        private const int ColourBytes = 4;
        private const int NumberAt = 0;
        private const int WidthAt = 4;
        private const int HeightAt = 8;
        private const int SongMsAt = 12;
        private const int PixelsAt = 64;
        private const long Size =
            PixelsAt + ((long)MostWidth * MostHeight * ColourBytes);

        private readonly MemoryMappedFile file;
        private readonly MemoryMappedViewAccessor view;

        public PictureShare(string name)
        {
            file = MemoryMappedFile.CreateOrOpen(name, Size);
            view = file.CreateViewAccessor();
        }

        public int Number => view.ReadInt32(NumberAt);

        public int Width => view.ReadInt32(WidthAt);

        public int Height => view.ReadInt32(HeightAt);

        public int SongMs => view.ReadInt32(SongMsAt);

        public void SetSongMs(int songMs)
        {
            view.Write(SongMsAt, songMs);
        }

        public void Write(byte[] pixels, int width, int height)
        {
            view.Write(WidthAt, width);
            view.Write(HeightAt, height);
            view.WriteArray(
                PixelsAt, pixels, 0, width * height * ColourBytes);
            view.Write(NumberAt, Number + 1);
        }

        public int ReadInto(byte[] pixels)
        {
            int size = Math.Min(pixels.Length, Width * Height * ColourBytes);
            return view.ReadArray(PixelsAt, pixels, 0, size);
        }

        public void Dispose()
        {
            view.Dispose();
            file.Dispose();
        }
    }
}
