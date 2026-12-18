using System.Runtime.Serialization;

namespace NekiPlus.Runtime
{
    // Usernames can change, so the osu! user id is what makes a friend; the name is only for display.
    [DataContract]
    public sealed class Friend
    {
        [DataMember(Name = "id", Order = 0)]
        private long id;

        [DataMember(Name = "name", Order = 1)]
        private string? name;

        public Friend(long id, string name)
        {
            this.id = id;
            this.name = name;
        }

        public long Id => id;

        public string Name => name ?? string.Empty;
    }
}
