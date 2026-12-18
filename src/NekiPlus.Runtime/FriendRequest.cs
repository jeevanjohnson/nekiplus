using System.Globalization;
using System.Text;

namespace NekiPlus.Runtime
{
    // The osu! API call for one friend's scores on one map, and the answer made readable for neki.
    public static class FriendRequest
    {
        private const string ScoresOfUser =
            "https://osu.ppy.sh/api/v2/beatmaps/{0}/scores/users/{1}/all?mode={2}&legacy_only=1";

        private const string UserIdKey = "\"user_id\":";

        public static string Url(int beatmapId, long userId, string mode)
        {
            return string.Format(CultureInfo.InvariantCulture, ScoresOfUser, beatmapId, userId, mode);
        }

        // This answer has no user object, and neki skips any score without a username.
        public static string WithUsername(string answer, string username)
        {
            string user = "\"user\":{\"username\":" + JsonText(username) + "},";
            return answer.Replace(UserIdKey, user + UserIdKey);
        }

        private static string JsonText(string text)
        {
            StringBuilder json = new StringBuilder("\"");
            foreach (char letter in text)
            {
                if (letter == '"' || letter == '\\')
                {
                    json.Append('\\');
                }
                if (letter < ' ')
                {
                    json.Append(' ');
                    continue;
                }
                json.Append(letter);
            }
            return json.Append('"').ToString();
        }
    }
}
