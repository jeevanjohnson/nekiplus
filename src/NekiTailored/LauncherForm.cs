using System.Diagnostics;
using NekiTailored.Core;

namespace NekiTailored;

public sealed class LauncherForm : Form
{
    private readonly string launcherFolder;
    private readonly PatchedGame game;
    private readonly Label status = new Label();
    private readonly LinkLabel locate = new LinkLabel();
    private readonly Button launch = new Button();
    private string? nekiExePath;

    public LauncherForm(string launcherFolder)
    {
        this.launcherFolder = launcherFolder;
        game = new PatchedGame(Path.Combine(launcherFolder, "game"));
        string title = new DirectoryInfo(launcherFolder).Name;

        Text = title;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(410, 450);
        BackColor = Palette.Background;
        Font = new Font("Segoe UI", 10);

        Controls.Add(BuildCloseButton());
        Controls.Add(BuildLogo(title));
        Controls.Add(BuildStatus());
        Controls.Add(BuildLocateLink());
        Controls.Add(BuildLaunchButton());
        MouseDown += DragWindow;

        LauncherSettings settings = LauncherSettings.Load(launcherFolder);
        ShowNeki(NekiLocator.Find(settings.NekiExePath, NekiLocator.DefaultInstallPath()));
    }

    private Button BuildCloseButton()
    {
        Button close = new Button
        {
            Text = "X",
            Bounds = new Rectangle(330, 0, 80, 26),
            BackColor = Palette.Close,
            ForeColor = Color.Black,
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            FlatStyle = FlatStyle.Flat,
            TabStop = false,
        };
        close.FlatAppearance.BorderSize = 0;
        close.Click += (_, _) => Close();
        return close;
    }

    private SplashLogo BuildLogo(string title)
    {
        SplashLogo logo = new SplashLogo(title) { Bounds = new Rectangle(0, 40, 410, 180) };
        logo.MouseDown += DragWindow;
        return logo;
    }

    private Label BuildStatus()
    {
        status.Bounds = new Rectangle(10, 228, 390, 40);
        status.TextAlign = ContentAlignment.MiddleCenter;
        status.Font = new Font("Segoe UI", 9);
        return status;
    }

    private LinkLabel BuildLocateLink()
    {
        locate.Text = "To change: Locate";
        locate.LinkArea = new LinkArea(11, 6);
        locate.Bounds = new Rectangle(10, 268, 390, 20);
        locate.TextAlign = ContentAlignment.MiddleCenter;
        locate.Font = new Font("Segoe UI", 9);
        locate.ForeColor = Palette.Found;
        locate.LinkColor = Palette.Text;
        locate.ActiveLinkColor = Color.White;
        locate.LinkClicked += (_, _) => PickNeki();
        return locate;
    }

    private Button BuildLaunchButton()
    {
        launch.Text = "Launch";
        launch.Bounds = new Rectangle(118, 340, 175, 50);
        launch.BackColor = Palette.Button;
        launch.ForeColor = Palette.Text;
        launch.Font = new Font("Segoe UI", 12);
        launch.FlatStyle = FlatStyle.Flat;
        launch.FlatAppearance.BorderSize = 0;
        launch.FlatAppearance.MouseOverBackColor = Palette.ButtonHover;
        launch.Click += async (_, _) => await LaunchAsync();
        return launch;
    }

    private void ShowNeki(string? exePath)
    {
        nekiExePath = exePath;
        launch.Enabled = exePath != null;
        if (exePath == null)
        {
            SetStatus("Couldn't find neki.exe", Palette.Problem);
            locate.Text = "Pick it: Locate";
            locate.LinkArea = new LinkArea(9, 6);
            return;
        }
        SetStatus("Found neki at " + exePath, Palette.Found);
        locate.Text = "To change: Locate";
        locate.LinkArea = new LinkArea(11, 6);
    }

    private void SetStatus(string text, Color color)
    {
        status.Text = text;
        status.ForeColor = color;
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
            SetStatus("That folder has no data folder next to the exe", Palette.Problem);
            return;
        }
        new LauncherSettings(dialog.FileName).Save(launcherFolder);
        ShowNeki(dialog.FileName);
    }

    private async Task LaunchAsync()
    {
        string originalExe = nekiExePath!;
        launch.Enabled = false;
        locate.Enabled = false;
        SetStatus("Getting the patched neki ready...", Palette.Text);
        try
        {
            await Task.Run(() => game.Prepare(originalExe));
            StartGame();
            Close();
        }
        catch (Exception error)
        {
            SetStatus("Couldn't launch: " + error.Message, Palette.Problem);
            launch.Enabled = true;
            locate.Enabled = true;
        }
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
