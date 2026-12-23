namespace NekiPlus.Runtime
{
    public static class FriendWords
    {
        public static string Count(int friends)
        {
            return friends + (friends == 1 ? " friend" : " friends");
        }

        public static string Whose(string profile, int friends)
        {
            return friends == 0
                ? profile + "'s list is empty"
                : Count(friends) + " on " + profile + "'s list";
        }

        public static string AskClear(int friends)
        {
            return friends == 1
                ? "remove your only friend?"
                : "remove all " + friends + " friends?";
        }

        public static string AskReplace(
            string target, int theirs, int friends)
        {
            return "replace " + target + "'s " + Count(theirs)
                + " with " + (friends == 1 ? "this one?"
                    : "these " + friends + "?");
        }
    }
}
