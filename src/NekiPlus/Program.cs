using System.Globalization;
using NekiPlus.Core.Updates;
using NekiPlus.Runtime.Updates;

namespace NekiPlus;

public static class Program
{
    [STAThread]
    public static int Main(string[] orders)
    {
        return orders switch
        {
            [LauncherLink.FindUpdate or LauncherLink.GetUpdate] => RunErrand(orders[0]),
            [LauncherLink.RestartAfter, string game] => OpenAfter(game),
            _ => Open(launchesAtOnce: false),
        };
    }

    private static int RunErrand(string order)
    {
        using HttpClient http = UpdateFlow.CreateHttpClient();
        UpdateErrand errand = new UpdateErrand(
            http, UpdateFlow.CurrentVersion, Environment.ProcessPath!, Console.Out);
        return errand.RunAsync(order, CancellationToken.None).GetAwaiter().GetResult();
    }

    private static int OpenAfter(string game)
    {
        if (int.TryParse(game, NumberStyles.None, CultureInfo.InvariantCulture, out int gameId))
        {
            ClosingGame.WaitFor(gameId);
        }
        return Open(launchesAtOnce: true);
    }

    private static int Open(bool launchesAtOnce)
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new LauncherForm(AppContext.BaseDirectory, launchesAtOnce));
        return 0;
    }
}
