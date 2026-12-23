using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace NekiPlus.Runtime
{
    // Reads osu!'s answer about one player.
    public static class FriendLookup
    {
        private const string Nobody = "null";

        public static Friend? Read(string? answer)
        {
            byte[] json = Encoding.UTF8.GetBytes(answer ?? Nobody);
            using MemoryStream stream = new MemoryStream(json);
            User? user = (User?)new DataContractJsonSerializer(typeof(User))
                .ReadObject(stream);
            return user == null
                ? null : new Friend(user.Id, user.Name ?? string.Empty);
        }

        [DataContract]
        private sealed class User
        {
            [DataMember(Name = "id")]
            public long Id { get; set; }

            [DataMember(Name = "username")]
            public string? Name { get; set; }
        }
    }
}
