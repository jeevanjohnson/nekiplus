using System.Runtime.Serialization;

namespace NekiPlus.Runtime.Ranks
{
    // One thing known for sure: a player with this pp had this global rank.
    [DataContract]
    public sealed class RankPoint
    {
        [DataMember(Name = "mode", Order = 0)]
        public string Mode { get; set; } = string.Empty;

        [DataMember(Name = "pp", Order = 1)]
        public double Pp { get; set; }

        [DataMember(Name = "rank", Order = 2)]
        public int Rank { get; set; }

        // In seconds since 1970.
        [DataMember(Name = "seen", Order = 3, EmitDefaultValue = false)]
        public long Seen { get; set; }

        public bool MakesSense => !string.IsNullOrEmpty(Mode) && Pp > 0 && Rank > 0;
    }
}
