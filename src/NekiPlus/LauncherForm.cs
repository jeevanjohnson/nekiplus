using System.Diagnostics;
using NekiPlus.Core;

namespace NekiPlus;

public sealed class LauncherForm : Form
{
    private const string Title = "nekiplus";
    private const string Tagline = "a patcher for your neki client";
    private const string LaunchText = "launch";
    private const string PreparingText = "preparing…";

    private static readonly Size WindowSize = new Size(410, 450);
    private static readonly Rectangle UpdateFace = new Rectangle(16, 14, 176, 26);
    private static readonly Rectangle CloseFace = new Rectangle(368, 12, 30, 30);
    private static readonly Rectangle TitleArea = new Rectangle(0, 70, 410, 48);
    private static readonly Rectangle TaglineArea = new Rectangle(0, 120, 410, 22);
    private static readonly Rectangle LocationArea = new Rectangle(28, 200, 310, 38);
    private static readonly Rectangle EditFace = new Rectangle(344, 200, 38, 38);
    private static readonly Rectangle HintArea = new Rectangle(28, 248, 354, 20);
    private static readonly Rectangle SwitchFace = new Rectangle(85, 290, 240, 30);
    private static readonly Rectangle LaunchFace = new Rectangle(125, 348, 160, 44);

    private readonly string launcherFolder;
    private readonly PatchedGame game;
    private readonly NekiWindowChoice nekiWindow;
    private readonly NekiWindowSwitch nekiWindowSwitch = new NekiWindowSwitch();
    private readonly LocationPill location = new LocationPill();
    private readonly EditButton edit = new EditButton();
    private readonly TextLine hint = new TextLine(12f, Palette.Muted, slanted: false);
    private readonly LaunchButton launch = new LaunchButton();
    private readonly UpdateChip updateChip = new UpdateChip();
    private readonly UpdateFlow updates;
    private readonly Fade entrance = new Fade(Fade.EnterMs);
    private bool cornersRounded;
    private string? nekiExePath;

    public LauncherForm(string launcherFolder)
    {
        this.launcherFolder = launcherFolder;
        game = new PatchedGame(Path.Combine(launcherFolder, "game"));
        nekiWindow = new NekiWindowChoice(game.IniPath);
        updates = new UpdateFlow(updateChip, Environment.ProcessPath!);

        Text = Title;
        Icon = LoadIcon();
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = WindowSize;
        BackColor = Palette.Background;
        DoubleBuffered = true;
        Opacity = 0;
        entrance.Changed += () => Opacity = entrance.Amount;

        AddHeader();
        AddLocationRow();
        AddNekiWindowSwitch();
        AddLaunchButton();
        MouseDown += DragWindow;

        LauncherSettings settings = LauncherSettings.Load(launcherFolder);
        ShowNeki(NekiLocator.Find(settings.NekiExePath, NekiLocator.DefaultInstallPath()));
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        cornersRounded = WindowFrame.TryRoundCorners(Handle);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ActiveControl = launch;
        entrance.To(1f);
        _ = updates.CheckAsync();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Backdrop.Paint(e.Graphics, ClientSize, DeviceDpi / 96f, drawBorder: !cornersRounded);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            entrance.Dispose();
            updates.Dispose();
        }
        base.Dispose(disposing);
    }

    private static Icon LoadIcon()
    {
        using Stream stream = typeof(LauncherForm).Assembly.GetManifestResourceStream("nekiplus.ico")!;
        return new Icon(stream);
    }

    private void AddHeader()
    {
        CloseButton close = new CloseButton { Bounds = PaintedButton.BoundsAround(CloseFace), TabIndex = 4 };
        close.Click += (_, _) => Close();

        TextLine title = new TextLine(34f, Palette.Text, slanted: false) { Bounds = TitleArea, Text = Title };
        TextLine tagline = new TextLine(13f, Palette.Muted, slanted: true) { Bounds = TaglineArea, Text = Tagline };
        title.MouseDown += DragWindow;
        tagline.MouseDown += DragWindow;

        updateChip.Bounds = PaintedButton.BoundsAround(UpdateFace);
        updateChip.TabIndex = 3;

        Controls.AddRange([updateChip, close, title, tagline]);
    }

    private void AddLocationRow()
    {
        location.Bounds = LocationArea;
        location.MouseDown += DragWindow;
        edit.Bounds = PaintedButton.BoundsAround(EditFace);
        edit.TabIndex = 1;
        edit.Click += (_, _) => PickNeki();
        hint.Bounds = HintArea;
        hint.MouseDown += DragWindow;
        Controls.AddRange([location, edit, hint]);
    }

    private void AddNekiWindowSwitch()
    {
        nekiWindowSwitch.Bounds = PaintedButton.BoundsAround(SwitchFace);
        nekiWindowSwitch.TabIndex = 2;
        nekiWindowSwitch.Picked += PickNekiWindow;
        Controls.Add(nekiWindowSwitch);
    }

    private void AddLaunchButton()
    {
        launch.Bounds = PaintedButton.BoundsAround(LaunchFace);
        launch.Text = LaunchText;
        launch.TabIndex = 0;
        launch.Click += async (_, _) => await LaunchAsync();
        Controls.Add(launch);
    }

    private void ShowNeki(string? exePath)
    {
        nekiExePath = exePath;
        launch.Enabled = exePath != null;
        LoadNekiWindowChoice(exePath);
        if (exePath == null)
        {
            location.ShowMissing();
            return;
        }
        location.ShowFound(exePath);
    }

    private void LoadNekiWindowChoice(string? exePath)
    {
        try
        {
            nekiWindow.Load(exePath);
        }
        catch (IOException error)
        {
            ShowProblem("Couldn't read neki.ini: " + error.Message);
        }
        nekiWindowSwitch.Show(nekiWindow.ShowsNekiWindow);
    }

    private void PickNekiWindow(bool showsNekiWindow)
    {
        try
        {
            nekiWindow.Pick(showsNekiWindow);
            ClearHint();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            ShowProblem("Couldn't save to neki.ini: " + error.Message);
        }
    }

    private void ShowProblem(string message)
    {
        hint.Show(message, Palette.Danger);
    }

    private void ClearHint()
    {
        hint.Show("", Palette.Muted);
    }

    private void PickNeki()
    {
        using OpenFileDialog dialog = new OpenFileDialog
        {
            Title = "Where is your neki.exe?",
            Filter = "neki|neki.exe|Programs|*.exe",
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }
        if (!NekiLocator.IsNekiExe(dialog.FileName))
        {
            ShowProblem("That folder has no data folder next to the exe");
            return;
        }
        ClearHint();
        new LauncherSettings(dialog.FileName).Save(launcherFolder);
        ShowNeki(dialog.FileName);
    }

    private async Task LaunchAsync()
    {
        if (nekiExePath == null || !launch.Enabled)
        {
            return;
        }
        string originalExe = nekiExePath;
        SetBusy(true);
        ClearHint();
        try
        {
            await Task.Run(() => PrepareGame(originalExe));
            StartGame();
            Close();
        }
        catch (Exception error)
        {
            ShowProblem("Couldn't launch: " + error.Message);
            SetBusy(false);
        }
    }

    private void PrepareGame(string originalExe)
    {
        game.Prepare(originalExe);
        nekiWindow.Apply();
    }

    private void SetBusy(bool busy)
    {
        launch.Text = busy ? PreparingText : LaunchText;
        launch.Enabled = !busy;
        edit.Enabled = !busy;
        nekiWindowSwitch.Enabled = !busy;
    }

    private void StartGame()
    {
        ProcessStartInfo start = new ProcessStartInfo(game.ExePath)
        {
            WorkingDirectory = Path.GetDirectoryName(game.ExePath)!,
            UseShellExecute = true,
        };
        Process.Start(start);
    }

    private void DragWindow(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            return;
        }
        WindowDrag.Start(Handle);
    }
}
