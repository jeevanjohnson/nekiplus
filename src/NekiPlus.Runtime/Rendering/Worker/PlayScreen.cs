namespace NekiPlus.Runtime.Rendering
{
    // neki learns where the playfield is on the screen when it first draws
    // it, and counts spins around that place. Spinners that are skipped
    // before then are judged wrong, so nothing may skip ahead earlier.
    public sealed class PlayScreen
    {
        private readonly GameView game;

        public PlayScreen(GameView game)
        {
            this.game = game;
        }

        public bool HasBeenDrawn { get; private set; }

        public void FrameDrawn()
        {
            HasBeenDrawn |= game.IsPlaying && game.CanControlReplay;
        }
    }
}
