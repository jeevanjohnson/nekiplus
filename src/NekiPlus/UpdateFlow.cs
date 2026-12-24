using System.Diagnostics;
using System.Reflection;
using NekiPlus.Core.Updates;

namespace NekiPlus;

public sealed class UpdateFlow : IDisposable
{
    private const string ClientName = "nekiplus-launcher";

    private readonly HttpClient http = CreateHttpClient();
    private readonly UpdateChip chip;
    private readonly string exePath;
    private readonly CancellationTokenSource closing = new CancellationTokenSource();
    private AvailableUpdate? update;

    public UpdateFlow(UpdateChip chip, string exePath)
    {
        this.chip = chip;
        this.exePath = exePath;
        chip.Click += async (_, _) => await InstallAsync();
    }

    public static Version CurrentVersion =>
        Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(0, 0);

    public static string CurrentLabel => AppVersion.Label(CurrentVersion);

    public async Task CheckAsync()
    {
        UpdateInstaller.RemoveOldCopy(exePath);
        try
        {
            UpdateChecker checker = new UpdateChecker(http, CurrentVersion);
            update = await checker.FindAsync(closing.Token);
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException
            or System.Text.Json.JsonException)
        {
            return;
        }
        if (update != null)
        {
            chip.ShowOffer(update.Label);
        }
    }

    public void Dispose()
    {
        closing.Cancel();
        closing.Dispose();
        http.Dispose();
    }

    private async Task InstallAsync()
    {
        if (update == null || !chip.Enabled)
        {
            return;
        }
        chip.ShowProgress(0f);
        Progress<float> progress = new Progress<float>(chip.ShowProgress);
        UpdateInstaller installer = new UpdateInstaller(http, exePath);
        try
        {
            await installer.InstallAsync(update, progress, closing.Token);
        }
        catch (OperationCanceledException) when (closing.IsCancellationRequested)
        {
            return;
        }
        catch (Exception error) when (error is HttpRequestException or IOException
            or UnauthorizedAccessException or TaskCanceledException)
        {
            chip.ShowFailure();
            return;
        }
        Restart();
    }

    private void Restart()
    {
        Process.Start(new ProcessStartInfo(exePath) { UseShellExecute = true });
        Application.Exit();
    }

    public static HttpClient CreateHttpClient()
    {
        HttpClient client = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(ClientName);
        return client;
    }
}
