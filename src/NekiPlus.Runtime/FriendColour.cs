namespace NekiPlus.Runtime
{
    // Outside the friend rankings, a friend's row shows its name in yellow.
    public static class FriendColour
    {
        public static bool Shows(
            bool friends,
            int ranking,
            string profileStorePath,
            string profile,
            INekiScore? score)
        {
            if (score == null || RankingChoice.IsFriendBoard(friends, ranking))
            {
                return false;
            }
            return FriendBook.Shared(profileStorePath).Has(profile, score.PlayerId, score.Player);
        }
    }
}
