using System;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Waits for neki to download the replay of an online score. neki may
    // answer from another thread, so the overlay asks once per frame.
    public sealed class ReplayFetch
    {
        private readonly GameControls game;
        private readonly (string Screen, object? Map) place;
        private volatile bool hasAnswer;

        public ReplayFetch(GameControls game, object score)
        {
            this.game = game;
            place = game.Place;
            Score = score;
        }

        public object Score { get; }

        public bool HasAnswer => hasAnswer;

        public bool IsLeftBehind => !place.Equals(game.Place);

        public void Start()
        {
            game.DownloadReplay(Score, Answer);
        }

        private void Answer(object score)
        {
            hasAnswer = true;
        }
    }
}
