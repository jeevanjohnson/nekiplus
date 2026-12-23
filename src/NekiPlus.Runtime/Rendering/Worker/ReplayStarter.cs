namespace NekiPlus.Runtime.Rendering
{
    // neki opens the replay on its results screen; from there the starter
    // presses "watch replay" once the screen has settled.
    public sealed class ReplayStarter
    {
        private const int SettleFrames = 60;

        private readonly GameView game;
        private int settled;
        private bool asked;

        public ReplayStarter(GameView game)
        {
            this.game = game;
        }

        public bool HasStarted => asked && game.IsPlaying;

        public void Step()
        {
            if (asked || !game.ShowsResults)
            {
                return;
            }
            settled++;
            if (settled > SettleFrames)
            {
                asked = true;
                game.WatchReplay();
            }
        }
    }
}
