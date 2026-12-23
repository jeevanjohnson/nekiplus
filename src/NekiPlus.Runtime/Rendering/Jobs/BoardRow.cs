using System.Runtime.Serialization;

namespace NekiPlus.Runtime.Rendering.Jobs
{
    // One online score as neki writes it, and its pp when osu! gave it.
    [DataContract]
    public sealed class BoardRow
    {
        public BoardRow(string line, double? pp)
        {
            Line = line;
            Pp = pp;
        }

        [DataMember]
        public string Line { get; private set; }

        [DataMember]
        public double? Pp { get; private set; }
    }
}
