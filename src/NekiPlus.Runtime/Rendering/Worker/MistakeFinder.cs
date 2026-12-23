using System.Collections.Generic;
using System.Linq;

namespace NekiPlus.Runtime.Rendering
{
    // Jumps to the end of the paused replay once, because neki judges
    // everything it jumps over, then reads when the mistakes happened.
    public sealed class MistakeFinder
    {
        private const int MissCode = -131072;
        private const int SliderBreakCode = -262144;
        private const int NearEndMs = 500;
        private const int TimePlace = 0;
        private const int ResultPlace = 2;

        private readonly GameView game;
        private bool jumped;

        public MistakeFinder(GameView game)
        {
            this.game = game;
        }

        public bool HasFinished { get; private set; }

        public void Step()
        {
            int nearEnd = game.ReplayEndMs - NearEndMs;
            if (!game.IsReplayPaused)
            {
                game.ToggleReplay();
            }
            else if (!jumped)
            {
                jumped = true;
                game.SeekReplay(nearEnd);
            }
            else if (game.SongTimeMs >= nearEnd)
            {
                HasFinished = true;
                WorkerReport.Mistakes(Of(game.Judgements));
            }
        }

        public static ReplayMistakes Of(IReadOnlyList<int[]> judgements)
        {
            return new ReplayMistakes(
                Times(judgements, MissCode),
                Times(judgements, SliderBreakCode));
        }

        private static List<int> Times(
            IEnumerable<int[]> judgements, int code)
        {
            return judgements
                .Where(judgement => judgement[ResultPlace] == code)
                .Select(judgement => judgement[TimePlace]).ToList();
        }
    }
}
