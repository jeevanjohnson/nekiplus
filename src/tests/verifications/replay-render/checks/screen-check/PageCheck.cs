using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using NekiPlus.Runtime.Rendering.Audio;
using NekiPlus.Runtime.Rendering.Client;
using NekiPlus.Runtime.Rendering.Ui;

namespace ScreenCheck
{
    // Opens the real render screen on a throwaway neki folder and uses it.
    public sealed class PageCheck
    {
        // Places on the screen, counted in its own units.
        private static readonly PointF Pause = new PointF(50.6f, 374);
        private static readonly PointF NextMistake = new PointF(505, 374);
        private static readonly PointF SoundTab = new PointF(752, 25);
        private static readonly PointF LookTab = new PointF(841, 25);
        private static readonly PointF MasterKnob = new PointF(651, 62);
        private static readonly PointF MusicKnob = new PointF(718, 62);
        private static readonly PointF UsualLoudness = new PointF(658, 205);
        private static readonly PointF SameAsGame = new PointF(657, 71);
        private static readonly PointF SaveLook = new PointF(758, 71);
        private static readonly PointF Skins = new PointF(811, 97);
        private static readonly PointF FirstSkin = new PointF(811, 117);
        private static readonly PointF Hud = new PointF(636, 178);
        private static readonly PointF KeyOverlay = new PointF(719, 178);
        private static readonly PointF Scoreboard = new PointF(778, 178);
        private static readonly PointF GlobalScores = new PointF(752, 233);
        private static readonly PointF FriendScores = new PointF(840, 233);
        private static readonly PointF ByPp = new PointF(637, 255);
        private static readonly PointF Panel = new PointF(752, 250);
        private static readonly PointF Softening = new PointF(657, 357);
        private static readonly PointF StartLabel = new PointF(27, 396.5f);
        private static readonly PointF EndLabel = new PointF(576.5f, 396.5f);
        private static readonly PointF WholeMap = new PointF(567, 469);
        private static readonly PointF WaveMiddle = new PointF(302, 426);
        private static readonly PointF Render = new PointF(752, 478.5f);

        private readonly HiddenScreen screen;
        private readonly Report report;
        private readonly GameFolder game;
        private readonly PageMouse mouse;
        private RenderQueue? queue;
        private RenderScreen? page;

        public PageCheck(
            HiddenScreen screen, Report report, GameFolder game, string pictures)
        {
            this.screen = screen;
            this.report = report;
            this.game = game;
            mouse = new PageMouse(screen, pictures);
        }

        public void Run()
        {
            File.Delete(LooksPath);
            Open();
            report.Check("the preview and the waveform open",
                Wait(90, () => Player.Pictures?.Number > 0 && Studio.Wave != null), "");
            Wait(4, () => false);
            Save("1 video");
            CheckSound();
            Click(LookTab);
            Click(Pause);
            CheckSlowChange();
            CheckLiveChange();
            CheckLooks();
            CheckScoreboard();
            CheckSwitches();
            CheckSkin();
            report.Check("the last tab is remembered",
                game.Settings.Tab == "look", game.Settings.Tab);
            CheckMistakes();
            CheckHandles();
            CheckZoom();
            Click(Render);
            Wait(1, () => false);
            Save("10 waiting");
            queue!.CancelAll();
            queue.WaitForCleanUp();
            page!.Closed();
        }

        private void CheckSound()
        {
            const double halfOf = 6.02;
            Click(SoundTab);
            Drag(MusicKnob, new PointF(MusicKnob.X, MusicKnob.Y + 20));
            report.Check("a knob turns its own volume only",
                Studio.Choices.MusicPercent < 80 && Studio.Choices.MasterPercent == 100,
                "music " + Studio.Choices.MusicPercent);
            Wait(5, () => false);
            Save("2 sound");
            Click(Pause);
            Wait(1, () => false);
            SoundReading full = Studio.Sound!;
            Drag(MasterKnob, new PointF(MasterKnob.X, MasterKnob.Y + 50));
            SoundReading half = Studio.Sound!;
            report.Check("half the master volume shows 6 dB less",
                Studio.Choices.MasterPercent == 50
                    && Math.Abs(full.Lufs - half.Lufs - halfOf) < 0.1
                    && Math.Abs(full.Peak - half.Peak - halfOf) < 0.1,
                SoundAdvice.Lufs(full) + " to " + SoundAdvice.Lufs(half));
            Click(UsualLoudness);
            report.Check("one click sets the usual loudness",
                Math.Abs(Studio.Sound!.Lufs - SoundReading.UsualLufs) < 0.5,
                "master " + Studio.Choices.MasterPercent);
            Save("3 usual loudness");
            Click(Pause);
        }

        private void CheckSlowChange()
        {
            Click(KeyOverlay);
            Wait(1.5, () => false);
            Save("4 applying");
            report.Check("a slow change shows it is applying",
                Player.Applying.SequenceEqual(new[] { SlowPart.Keys })
                    && Player.ApplyShare > 0, Player.ApplyShare.ToString("0.00"));
            report.Check("it ends with applied", WaitApplied(SlowPart.Keys), "");
            Save("5 applied");
            Wait(2, () => false);
            report.Check("the word goes away", Player.Applied.Count == 0, "");
        }

        private void CheckLiveChange()
        {
            Click(Hud);
            Wait(1, () => false);
            report.Check("HUD changes without a loading bar",
                !Studio.Choices.Look.ShowHud && Player.Applying.Count == 0, "");
            Click(Hud);
        }

        private void CheckLooks()
        {
            Click(SaveLook);
            foreach (Keys key in new[] { Keys.Back, Keys.Back, Keys.K, Keys.D7 })
            {
                page!.KeyDown(key);
            }
            Save("6 naming a look");
            page!.KeyDown(Keys.Enter);
            Save("7 saved look");
            SavedLook? saved = new LookBook(LooksPath).Looks.SingleOrDefault();
            report.Check("a look is saved under its typed name",
                saved?.Name == "my lookk7" && !saved.Look.ShowKeys, saved?.Name ?? "none");
            Click(SameAsGame);
            report.Check("same as game brings the game's look back",
                Studio.Choices.Look.ShowKeys, "");
            WaitApplied(SlowPart.Keys);
        }

        private void CheckScoreboard()
        {
            Click(Scoreboard);
            Click(GlobalScores);
            report.Check("online scores reach the scoreboard",
                WaitApplied(SlowPart.Scoreboard)
                    && Studio.Choices.BoardRows.Count == FakeBoard.Others, "");
            Save("7d global scores");
            Click(ByPp);
            report.Check("the scoreboard can rank by pp",
                WaitApplied(SlowPart.Scoreboard) && Studio.Choices.Look.Board.ByPp, "");
            Save("7e global pp");
            Click(FriendScores);
            report.Check("friends without a score show the local ones",
                Wait(5, () => Studio.Choices.BoardRows.Count == 0), "");
            WaitApplied(SlowPart.Scoreboard);
            Save("7f no friends");
            Click(Scoreboard);
            WaitApplied(SlowPart.Scoreboard);
        }

        private void CheckSwitches()
        {
            page!.Wheel(mouse.Spot(Panel), -20, false);
            Wait(1, () => false);
            Save("7b switches");
            Click(Softening);
            report.Check("softening also turns on shaders",
                Studio.Choices.Look.Switches.Contains("Shaders")
                    && Studio.Choices.Look.Switches.Contains("BloomSoftening"), "");
            report.Check("neki's switches reach the preview",
                WaitApplied(SlowPart.Effects), "");
            Save("7c softening");
            page!.Wheel(mouse.Spot(Panel), 20, false);
            Wait(1, () => false);
        }

        private void CheckSkin()
        {
            string before = Studio.Choices.Look.Skin;
            Click(Skins);
            Save("8 skins");
            Click(FirstSkin);
            report.Check("another skin can be picked",
                Studio.Choices.Look.Skin != before
                    && WaitApplied(SlowPart.Skin), Studio.Choices.Look.Skin);
            Save("9 other skin");
        }

        private void CheckMistakes()
        {
            int wanted = MistakeJump.Next(Studio.Misses
                .Concat(Studio.SliderBreaks), Player.SongMs)!.Value;
            Click(NextMistake);
            report.Check("a click goes to the next mistake",
                Wait(20, () => Math.Abs(Player.SongMs - wanted) < 100),
                TimeText.ExactClock(Player.SongMs));
        }

        private void CheckHandles()
        {
            ClipRange clip = Studio.Clip;
            Drag(StartLabel, new PointF(StartLabel.X + 100, StartLabel.Y));
            Drag(EndLabel, new PointF(EndLabel.X - 150, EndLabel.Y));
            Save("9b clip");
            report.Check("both handles cut the video", clip.StartMs > 0
                && clip.EndMs < clip.LengthMs, clip.Text);
            Click(WholeMap);
            report.Check("use whole map undoes it", clip.IsWhole, clip.Text);
            Drag(StartLabel, new PointF(StartLabel.X + 100, StartLabel.Y));
        }

        private void CheckZoom()
        {
            page!.Wheel(mouse.Spot(WaveMiddle), 8, true);
            Wait(0.5, () => false);
            Save("9c zoomed");
            Click(WaveMiddle);
            Wait(1.5, () => false);
            report.Check("a click on the waveform jumps there",
                Math.Abs(Player.SongMs - (Studio.Clip.LengthMs / 2)) < 30_000,
                TimeText.ExactClock(Player.SongMs));
        }

        private bool WaitApplied(SlowPart part)
        {
            return Wait(60, () => Player.Applied.Contains(part)
                && Player.Applying.Count == 0);
        }

        private string LooksPath => game.Files.DataFile(LookBook.FileName);

        private Studio Studio => PageMouse.Hidden<Studio>(page!, "studio");

        private PreviewPlayer Player => Studio.Player;

        private void Open()
        {
            queue = new RenderQueue(game.Files, game.Settings);
            Task<RenderTools> tools = Task.Run(() => RenderTools.Find(game.Files.Folder));
            LookShelf shelf = StartingChoices.Shelf(
                game.Settings, game.Files, game.Score.Replay.Mode,
                FakeBoard.For(game.Score.Replay));
            page = new RenderScreen(game.Files, game.Settings, queue, tools,
                game.Score, StartingChoices.From(game.Settings,
                    game.Files.UsualExports, shelf.Game),
                shelf, screen.Size, () => { });
        }

        private void Click(PointF place)
        {
            mouse.Click(page!, place);
        }

        private void Drag(PointF from, PointF to)
        {
            mouse.Drag(page!, from, to);
        }

        private bool Wait(double seconds, Func<bool> isDone)
        {
            return mouse.Wait(seconds, page!.Draw, isDone);
        }

        private void Save(string name)
        {
            mouse.Save(name, page!.Draw);
        }
    }
}
