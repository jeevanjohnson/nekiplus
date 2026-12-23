using System.Diagnostics;
using NekiAvatarPatch;
using NekiPlus.Core.Launching;

namespace NekiPlus;

public sealed class GameOpening : IDisposable
{
    private const int CheckEveryMs = 50;

    private readonly EventWaitHandle menuOpen =
        new EventWaitHandle(false, EventResetMode.ManualReset, LaunchNoticePatch.MenuOpenSignal);

    public GameOpening()
    {
        menuOpen.Reset();
    }

    public async Task WaitAsync(Process game, OpenGoal goal, CancellationToken cancel)
    {
        while (!IsReached(game, goal))
        {
            if (game.HasExited)
            {
                throw new InvalidOperationException("neki closed. is it already open?");
            }
            await Task.Delay(CheckEveryMs, cancel);
        }
    }

    public void Dispose()
    {
        menuOpen.Dispose();
    }

    private bool IsReached(Process game, OpenGoal goal)
    {
        return goal == OpenGoal.MainMenu ? menuOpen.WaitOne(0) : HasWindow(game);
    }

    private static bool HasWindow(Process game)
    {
        game.Refresh();
        return !game.HasExited && game.MainWindowHandle != IntPtr.Zero;
    }
}
