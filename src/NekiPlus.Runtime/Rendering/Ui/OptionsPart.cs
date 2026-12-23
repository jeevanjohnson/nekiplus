using System;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class OptionsPart
    {
        private const string SpeedHint =
            "Background: low priority, play while it renders."
            + " Fast: uses all it can, best when you're away.";
        private const string NoRenders = "No renders";
        private const double FullPercent = 100.0;

        private readonly GameControls game;
        private readonly RenderQueue queue;
        private readonly OptionsControls controls;
        private readonly Action openQueue;
        private object? progress;
        private object? bar;
        private object? nameBox;
        private object? example;
        private object? folder;
        private string shown = string.Empty;

        public OptionsPart(
            GameControls game, RenderQueue queue, Action openQueue)
        {
            this.game = game;
            this.queue = queue;
            this.openQueue = openQueue;
            controls = new OptionsControls(game);
        }

        // neki builds its options again after some changes.
        public object Section()
        {
            LiveSettings live = game.Settings;
            progress = controls.Label(NoRenders + "\n ");
            bar = controls.AddBar(progress, GameTheme.Green);
            nameBox = controls.TextBox(
                "File name", live.Setting(LiveSettings.NameKey));
            example = controls.Label(Example(live.NamePattern));
            folder = controls.Button(
                FolderText(), GameTheme.Grey, PickFolder);
            shown = string.Empty;
            return controls.Section("Replay rendering", new[]
            {
                controls.Button(
                    "Open render queue", GameTheme.Pink, openQueue),
                progress,
                controls.Dropdown("Render speed",
                    live.Setting(LiveSettings.SpeedKey),
                    LiveSettings.Background, LiveSettings.Fast),
                controls.Label(SpeedHint),
                controls.Checkbox("Pause renders while playing a map",
                    live.Setting(LiveSettings.PauseKey)),
                controls.Checkbox(
                    "Show \"Render video\" on the results screen",
                    live.Setting(LiveSettings.ResultsKey)),
                nameBox,
                example,
                folder,
            });
        }

        public void Update()
        {
            if (progress == null)
            {
                return;
            }
            string pattern = OptionsControls.TypedText(nameBox!);
            string now = ProgressText() + pattern + FolderText();
            if (now == shown)
            {
                return;
            }
            shown = now;
            controls.SetText(progress, ProgressText());
            controls.SetBar(bar!, queue.Current?.Share ?? 0);
            controls.SetText(example!, Example(pattern));
            controls.SetText(folder!, FolderText());
        }

        private string ProgressText()
        {
            RenderTask? task = queue.Current;
            if (task == null)
            {
                return NoRenders;
            }
            return "1 rendering · " + queue.Waiting + " waiting\n"
                + task.Ticket.ShortTitle + " · "
                + (int)(task.Share * FullPercent) + "% · "
                + TimeText.About(task.SecondsLeft) + " left";
        }

        private static string Example(string pattern)
        {
            return "e.g. " + VideoName.Example.From(pattern)
                + VideoName.Ending;
        }

        private string FolderText()
        {
            return "Save to: "
                + ShortPath.Of(StartingChoices.SaveFolder(game));
        }

        private void PickFolder()
        {
            FolderPicker.Ask(StartingChoices.SaveFolder(game),
                picked => game.Settings.Folder = picked);
        }
    }
}
