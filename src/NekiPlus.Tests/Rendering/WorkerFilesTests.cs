using NekiPlus.Runtime.Rendering.Client;
using NekiPlus.Runtime.Rendering.Jobs;
using Xunit;

namespace NekiPlus.Tests.Rendering;

public sealed class WorkerFilesTests : IDisposable
{
    private static readonly string[] Hud =
    {
        "[ur]", "Visible = 1", "[mods]", "X = 4", "Visible = 1",
        "[keypresses]", "Visible = 1",
    };

    private readonly string folder = Path.Combine(
        Path.GetTempPath(), "nekiplus-render-" + Guid.NewGuid());

    [Fact]
    public void A_worker_config_has_new_values_and_no_secrets()
    {
        List<string> lines = ConfigText.With(
            new[]
            {
                "# neki", "Username = jay", "Password = hunter2", "OsuApiClientSecret = s",
                "Skin = mine", "DimLevel = 95",
            },
            new Dictionary<string, string> { ["DimLevel"] = "30", ["Password"] = "x" });

        Assert.Equal(new[] { "# neki", "Skin = mine", "DimLevel = 30" }, lines);
    }

    [Fact]
    public void Exports_have_the_master_volume_and_previews_play_at_full_volume()
    {
        RenderChoices choices = new RenderChoices
        {
            Look = new Look { ShowHud = false }, MusicPercent = 40, MasterPercent = 20,
        };

        Dictionary<string, string> export = WorkerSettings.For(
            choices, new WorkerJob { Kind = JobKind.Export, Width = 1920, Height = 1080 });
        Dictionary<string, string> preview = WorkerSettings.For(
            choices, new WorkerJob { Kind = JobKind.Preview });

        Assert.Equal("20", export["VolumeUniversal"]);
        Assert.Equal("100", preview["VolumeUniversal"]);
        Assert.Equal("100", preview["VolumeInactive"]);
        Assert.Equal(1_000, WorkerSettings.OutputLevel(choices, 50));
        Assert.Equal("40", export["VolumeMusic"]);
        Assert.Equal("0", export["ShowInterface"]);
        Assert.False(export.ContainsKey("Skin"));
        Assert.Equal("1080", export["Height"]);
    }

    [Fact]
    public void Hiding_a_hud_part_only_touches_that_part()
    {
        List<string> lines = HudFile.With(Hud, HudFile.Mods, false);

        Assert.Equal(new[]
        {
            "[ur]", "Visible = 1", "[mods]", "Visible = 0", "X = 4",
            "[keypresses]", "Visible = 1",
        }, lines);
        Assert.False(HudFile.Shows(lines, HudFile.Mods));
        Assert.True(HudFile.Shows(lines, HudFile.Keys));
        Assert.Equal(Hud, HudFile.With(Hud, HudFile.Mods, true));
        Assert.True(HudFile.Shows(HudFile.With(lines, HudFile.Mods, true), HudFile.Mods));
    }

    [Fact]
    public void A_part_missing_from_the_layout_can_still_be_hidden()
    {
        Assert.Equal(new[] { "[mods]", "Visible = 0" },
            HudFile.With(Array.Empty<string>(), HudFile.Mods, false));
    }

    [Fact]
    public void A_copied_folder_loses_files_the_original_lost()
    {
        string from = Directory.CreateDirectory(Path.Combine(folder, "from")).FullName;
        string to = Path.Combine(folder, "to");
        File.WriteAllText(Path.Combine(from, "a"), "1");
        File.WriteAllText(Path.Combine(from, "b"), "2");
        FileMirror.CopyFolder(from, to);
        File.Delete(Path.Combine(from, "a"));
        File.WriteAllText(Path.Combine(from, "b"), "33");

        FileMirror.CopyFolder(from, to);

        Assert.Equal("33", File.ReadAllText(Assert.Single(Directory.GetFiles(to))));
    }

    [Fact]
    public void A_job_survives_the_trip_to_the_worker()
    {
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "job.json");
        new WorkerJob
        {
            Kind = JobKind.Export,
            StartMs = 5,
            OutputPath = "a é.mp4",
            ShowKeys = true,
        }.Write(path);

        WorkerJob job = WorkerJob.Read(path);

        Assert.Equal((JobKind.Export, 5, null, "a é.mp4", true, false),
            (job.Kind, job.StartMs, job.EndMs, job.OutputPath, job.ShowKeys, job.ShowScoreboard));
    }

    [Fact]
    public void The_hidden_neki_only_gets_the_map_gammas_it_should_use()
    {
        string install = Directory.CreateDirectory(Path.Combine(folder, "neki")).FullName;
        string InInstall(string name) => Path.Combine(install, name);
        File.WriteAllText(InInstall("replay.osr"), "");
        File.WriteAllText(InInstall("neki.gamma.json"), "{}");
        GameFiles files = new GameFiles(InInstall("neki.exe"), folder, folder, InInstall);
        string copy = Path.Combine(files.WorkFolder, "one", "data", "config", "neki.gamma.json");

        Prepare(new Look());
        Assert.True(File.Exists(copy));
        Prepare(new Look { IgnoresGamma = true });
        Assert.False(File.Exists(copy));
        Prepare(new Look());
        Assert.True(File.Exists(copy));

        void Prepare(Look look) => new WorkerFolder(files, "one").Prepare(
            new WorkerJob(), new RenderChoices { Look = look },
            new Dictionary<string, string>(), InInstall("replay.osr"));
    }

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, true);
        }
    }
}
