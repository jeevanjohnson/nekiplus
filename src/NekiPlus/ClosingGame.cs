using System.Diagnostics;

namespace NekiPlus;

public static class ClosingGame
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    public static void WaitFor(int gameId)
    {
        try
        {
            using Process game = Process.GetProcessById(gameId);
            game.WaitForExit(Patience);
        }
        catch (ArgumentException)
        {
            // Windows says this when it has closed already.
        }
    }
}
