using System.Globalization;
using System.Text.Json;
using NekiPlus.Runtime.Updates;

namespace NekiPlus.Core.Updates;

// Does one update order for the game and tells how it goes in lines.
public sealed class UpdateErrand
{
    private const int Done = 0;
    private const int Failed = 1;
    private const int FullPercent = 100;

    private readonly HttpClient http;
    private readonly Version currentVersion;
    private readonly string exePath;
    private readonly TextWriter answer;

    public UpdateErrand(HttpClient http, Version currentVersion, string exePath, TextWriter answer)
    {
        this.http = http;
        this.currentVersion = currentVersion;
        this.exePath = exePath;
        this.answer = answer;
    }

    public async Task<int> RunAsync(string order, CancellationToken cancel)
    {
        try
        {
            AvailableUpdate? update = await new UpdateChecker(http, currentVersion).FindAsync(cancel);
            if (update != null)
            {
                Say(LauncherLink.VersionLine + update.Label);
            }
            return order == LauncherLink.GetUpdate ? await InstallAsync(update, cancel) : Done;
        }
        catch (Exception error) when (error is HttpRequestException or IOException
            or UnauthorizedAccessException or OperationCanceledException or JsonException)
        {
            return Failed;
        }
    }

    private async Task<int> InstallAsync(AvailableUpdate? update, CancellationToken cancel)
    {
        if (update == null)
        {
            return Failed;
        }
        UpdateInstaller installer = new UpdateInstaller(http, exePath);
        await installer.InstallAsync(update, new PercentReport(SayShare), cancel);
        return Done;
    }

    private void SayShare(int percent)
    {
        double share = (double)percent / FullPercent;
        Say(LauncherLink.ShareLine + share.ToString("0.00", CultureInfo.InvariantCulture));
    }

    private void Say(string line)
    {
        answer.WriteLine(line);
        answer.Flush();
    }

    private sealed class PercentReport(Action<int> tell) : IProgress<float>
    {
        private int told;

        public void Report(float value)
        {
            int percent = (int)(value * FullPercent);
            if (percent != told)
            {
                told = percent;
                tell(percent);
            }
        }
    }
}
