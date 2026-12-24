using System.IO;
using System.Reflection;
using System.Runtime.Serialization.Json;

namespace NekiPlus.Runtime.Ranks
{
    // The points a new player starts with.
    public static class ShippedRanks
    {
        private const string ResourceName = "bancho-ranks.json";

        public static RankFile Read()
        {
            Assembly assembly = typeof(ShippedRanks).Assembly;
            using Stream? stream = assembly.GetManifestResourceStream(ResourceName);
            if (stream == null)
            {
                return new RankFile();
            }
            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(RankFile));
            return serializer.ReadObject(stream) as RankFile ?? new RankFile();
        }
    }
}
