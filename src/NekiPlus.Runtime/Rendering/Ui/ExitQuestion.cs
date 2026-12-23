using System;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public static class ExitQuestion
    {
        private const double FullPercent = 100.0;

        public static void Ask(GameControls game, RenderQueue queue,
            Action openQueue, Action finishLater, Action cancel)
        {
            object dialog = game.ShowDialog(
                Text(queue.Left, queue.Current?.Share));
            game.AddButton(dialog, "Quit and finish later",
                GameTheme.Green, finishLater);
            game.AddButton(dialog, "Quit and cancel renders",
                GameTheme.Red, cancel);
            game.AddButton(dialog, "Open render queue",
                GameTheme.Blue, openQueue);
            game.AddButton(dialog, "Keep neki open",
                GameTheme.Grey, () => { });
        }

        public static string Text(int left, double? share)
        {
            string count = left == 1
                ? "1 video is still rendering"
                : left + " videos are still rendering";
            string later = left == 1
                ? "It continues next time you open neki."
                : "They continue next time you open neki.";
            string restarts = share is double part
                ? " The one in progress ("
                    + (int)(part * FullPercent) + "%) starts over."
                : string.Empty;
            return count + "\n" + later + restarts;
        }
    }
}
