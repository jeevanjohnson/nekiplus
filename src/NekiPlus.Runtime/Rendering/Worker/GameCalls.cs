using System;
using System.Reflection;

namespace NekiPlus.Runtime.Rendering
{
    // The small methods the patcher adds to neki. They have no number the
    // member list could hold, but they keep their names.
    public static class GameCalls
    {
        public static NekiCalls Of(GameMembers members)
        {
            return (NekiCalls)Ask(members, "NekiPlusCalls");
        }

        public static string Profile(GameMembers members)
        {
            return (string)Ask(members, "NekiPlusProfile");
        }

        public static string ProfileStore(GameMembers members)
        {
            return (string)Ask(members, "NekiPlusProfileStore");
        }

        private static object Ask(GameMembers members, string name)
        {
            Type home = members.Type("onlineScores");
            return home.GetMethod(name,
                BindingFlags.Static | BindingFlags.NonPublic)!
                .Invoke(null, null)!;
        }
    }
}
