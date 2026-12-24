using System.Diagnostics;
using NekiPlus.Core;
using NekiPlus.Core.Launching;
using NekiPlus.Runtime.Updates;

namespace NekiPlus;

public sealed class LaunchFlow : IDisposable
{
    private const int RedrawEveryMs = 30;
    private const int ShowFullMs = 250;

    private readonly LaunchButton button;
    private readonly PatchedGame game;
    private readonly NekiWindowChoice nekiWindow;
    private readonly string updatedTo;
    private readonly string gameFolder;
    private readonly CancellationTokenSource closing = new CancellationTokenSource();
    private readonly System.Windows.Forms.Timer redraw =
        new System.Windows.Forms.Timer { Interval = RedrawEveryMs };
    private LaunchProgress progress = NewProgress(OpenTime.MenuGuess);

    public LaunchFlow(LaunchButton button, PatchedGame game, NekiWindowChoice nekiWindow, string updatedTo)
    {
        this.button = button;
        this.game = game;
        this.nekiWindow = nekiWindow;
        this.updatedTo = updatedTo;
        gameFolder = Path.GetDirectoryName(game.ExePath)!;
        redraw.Tick += (_, _) => ShowProgress();
    }

    public async Task RunAsync(string originalExe)
    {
        CancellationToken cancel = closing.Token;
        OpenGoal goal = nekiWindow.ShowsNekiWindow ? OpenGoal.NekiWindow : OpenGoal.MainMenu;
        OpenTime openTime = new OpenTime(gameFolder, goal);
        progress = NewProgress(openTime.Load());
        ShowProgress();
        redraw.Start();
        try
        {
            await Task.Run(() => PrepareGame(originalExe), cancel);
            cancel.ThrowIfCancellationRequested();
            openTime.Save(await OpenGameAsync(goal, cancel));
            ShowProgress();
            await Task.Delay(ShowFullMs, cancel);
        }
        finally
        {
            redraw.Stop();
        }
    }

    public void Dispose()
    {
        closing.Cancel();
        closing.Dispose();
        redraw.Dispose();
    }

    private static LaunchProgress NewProgress(TimeSpan openTime)
    {
        return new LaunchProgress(openTime, TimeProvider.System);
    }

    private static string TextFor(LaunchStep step)
    {
        return step switch
        {
            LaunchStep.CopyingFiles => "copying files",
            LaunchStep.PatchingNeki => "patching neki",
            LaunchStep.OpeningNeki => "opening neki",
            _ => "starting",
        };
    }

    private void ShowProgress()
    {
        LaunchMoment moment = progress.Read();
        button.ShowProgress(TextFor(moment.Step), moment.Amount);
    }

    private void PrepareGame(string originalExe)
    {
        game.Prepare(originalExe, progress);
        nekiWindow.Apply();
    }

    private async Task<TimeSpan> OpenGameAsync(OpenGoal goal, CancellationToken cancel)
    {
        progress.Start(LaunchStep.OpeningNeki);
        Stopwatch opening = Stopwatch.StartNew();
        using GameOpening gameOpening = new GameOpening();
        using Process process = StartGame();
        await gameOpening.WaitAsync(process, goal, cancel);
        progress.ReportOpen();
        return opening.Elapsed;
    }

    private Process StartGame()
    {
        TellGame();
        ProcessStartInfo start = new ProcessStartInfo(game.ExePath)
        {
            WorkingDirectory = gameFolder,
            UseShellExecute = true,
        };
        return Process.Start(start)
            ?? throw new InvalidOperationException("Windows did not start neki.");
    }

    // neki starts with a copy of the launcher's own variables.
    private void TellGame()
    {
        Environment.SetEnvironmentVariable(LauncherLink.ExePathName, Environment.ProcessPath);
        Environment.SetEnvironmentVariable(LauncherLink.UpdatedToName, updatedTo);
    }
}
