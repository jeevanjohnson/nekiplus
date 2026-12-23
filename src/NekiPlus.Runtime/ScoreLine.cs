using System.Globalization;

namespace NekiPlus.Runtime
{
    // One online score as neki writes it: its fields joined by '|'.
    public sealed class ScoreLine
    {
        private const int IdField = 0;
        private const int PlayerField = 1;
        private const int ScoreField = 2;
        private const int ModsField = 11;
        private const int RankField = 13;

        private readonly string[] fields;

        public ScoreLine(string text)
        {
            fields = text.Split('|');
        }

        public long Id => Number(IdField);

        public string Player => fields.Length > PlayerField ? fields[PlayerField] : string.Empty;

        public long Score => Number(ScoreField);

        public int Mods => (int)Number(ModsField);

        public string AtRank(int rank)
        {
            string[] copy = (string[])fields.Clone();
            if (copy.Length > RankField)
            {
                copy[RankField] = rank.ToString(CultureInfo.InvariantCulture);
            }
            return string.Join("|", copy);
        }

        private long Number(int field)
        {
            if (field >= fields.Length)
            {
                return 0;
            }
            bool read = long.TryParse(fields[field], NumberStyles.Integer, CultureInfo.InvariantCulture, out long value);
            return read ? value : 0;
        }
    }
}
