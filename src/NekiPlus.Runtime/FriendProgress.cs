namespace NekiPlus.Runtime
{
    // How far one map's friend ranking has got, for the line under its rows.
    public sealed class FriendProgress
    {
        public FriendProgress(int beatmapId, int friends)
        {
            BeatmapId = beatmapId;
            Friends = friends;
        }

        public int BeatmapId { get; }

        public int Friends { get; }

        public int Checked { get; set; }

        public int Failed { get; set; }

        public int Rows { get; set; }

        public bool Done => Checked + Failed >= Friends;

        public string? Note()
        {
            if (Friends == 0)
            {
                return "No friends yet.";
            }
            if (!Done || Failed > 0)
            {
                return Count();
            }
            return Rows == 0 ? "None of your " + Friends + " friends have played this map yet." : null;
        }

        public FriendProgress Copy()
        {
            return new FriendProgress(BeatmapId, Friends) { Checked = Checked, Failed = Failed, Rows = Rows };
        }

        private string Count()
        {
            string count = Checked + " / " + Friends + " checked";
            return Failed > 0 ? count + ", " + Failed + " failed" : count;
        }
    }
}
