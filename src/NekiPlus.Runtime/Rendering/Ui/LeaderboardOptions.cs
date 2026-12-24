using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class LeaderboardOptions : IOptionGroup
    {
        private const string Score = "show score on pp leaderboards";
        private const string ScoreHint = "off: rows show pp instead, and"
            + " the in-game leaderboard ranks by live pp.";

        private readonly LiveSettings live;

        public LeaderboardOptions(LiveSettings live)
        {
            this.live = live;
        }

        public string Title => "leaderboards";

        public string Words =>
            Title + " " + Score + " " + ScoreHint + " ranking";

        public float RowUnits => 52f;

        public string Shown => live.Text(LiveSettings.ScoreKey);

        public void Paint(OptionRows rows)
        {
            rows.Switch(RowUnits, Score, ScoreHint, LiveSettings.ScoreKey);
        }
    }
}
