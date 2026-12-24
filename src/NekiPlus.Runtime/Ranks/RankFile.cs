using System.Collections.Generic;
using System.Runtime.Serialization;

namespace NekiPlus.Runtime.Ranks
{
    [DataContract]
    public sealed class RankFile
    {
        // When the points that come with nekiplus were collected, in seconds since 1970.
        [DataMember(Name = "collected", Order = 0, EmitDefaultValue = false)]
        public long Collected { get; set; }

        [DataMember(Name = "points", Order = 1)]
        public List<RankPoint>? Points { get; set; }
    }
}
