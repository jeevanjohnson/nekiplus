using System.IO;
using System.Text;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class ReplayFile
    {
        public const int OsuMode = 0;

        private const byte TextFollows = 0x0B;

        private ReplayFile(string path, BinaryReader reader)
        {
            Path = path;
            Mode = reader.ReadByte();
            reader.ReadInt32();
            Text(reader);
            Player = Text(reader);
            Text(reader);
            Hits = new HitTotals(reader);
            Points = reader.ReadInt32();
            reader.ReadUInt16();
            reader.ReadBoolean();
            Mods = reader.ReadInt32();
        }

        public string Path { get; }

        public int Mode { get; }

        public string Player { get; }

        public HitTotals Hits { get; }

        public int Points { get; }

        public int Mods { get; }

        public double Accuracy => Hits.Accuracy(Mode);

        public static ReplayFile Read(string path)
        {
            using FileStream file = File.OpenRead(path);
            return Read(path, file);
        }

        public static ReplayFile Read(string path, Stream stream)
        {
            using BinaryReader reader =
                new BinaryReader(stream, Encoding.UTF8);
            return new ReplayFile(path, reader);
        }

        private static string Text(BinaryReader reader)
        {
            return reader.ReadByte() == TextFollows
                ? reader.ReadString() : string.Empty;
        }
    }
}
