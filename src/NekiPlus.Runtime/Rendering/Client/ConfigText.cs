using System.Collections.Generic;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Client
{
    public static class ConfigText
    {
        private static readonly string[] Secrets =
        {
            "Username", "Password", "DiscordBotToken",
            "OsuApiClientId", "OsuApiClientSecret", "CredentialEndpoint",
        };

        public static List<string> With(IEnumerable<string> lines,
            IReadOnlyDictionary<string, string> values)
        {
            List<string> kept = lines
                .Where(line => !Secrets.Contains(Key(line))
                    && !values.ContainsKey(Key(line)))
                .ToList();
            kept.AddRange(values
                .Where(pair => !Secrets.Contains(pair.Key))
                .Select(pair => pair.Key + " = " + pair.Value));
            return kept;
        }

        public static Dictionary<string, string> WithoutSecrets(
            IReadOnlyDictionary<string, string> values)
        {
            return values
                .Where(pair => !Secrets.Contains(pair.Key))
                .ToDictionary(pair => pair.Key, pair => pair.Value);
        }

        public static string Key(string line)
        {
            int middle = line.IndexOf('=');
            return middle < 0 ? string.Empty
                : line.Substring(0, middle).Trim();
        }
    }
}
