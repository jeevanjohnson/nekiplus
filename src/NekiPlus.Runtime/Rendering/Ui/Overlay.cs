using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using NekiPlus.Runtime.Logo;
using NekiPlus.Runtime.Notices;
using NekiPlus.Runtime.Rendering.Client;
using NekiPlus.Runtime.Rendering.Gl;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class Overlay
    {
        private static readonly Size MapPictureSize = new Size(126, 81);

        private readonly GameControls game;
        private readonly RenderQueue queue;
        private readonly Badge badge;
        private readonly OptionsTab optionsTab;
        private readonly ProfileWindows profileWindows;
        private readonly NoticeDesk desk;
        private readonly NoticeNews news;
        private readonly MusicDimmer dimmer;
        private readonly SmallPictures<string> mapPictures;
        private readonly DialogFit dialogFit;
        private readonly FriendsButton friendsButton;
        private readonly ResultsButton resultsButton;
        private readonly ProfilePictures profilePictures;
        private Task<RenderTools>? tools;
        private Stage? stage;
        private IPage? page;
        private ScoreMap? wanted;
        private ReplayFetch? fetch;
        private Notice? fetchNotice;
        private PointF mouse;
        private bool stoppedMusic;
        private bool exits;

        public Overlay(GameControls game)
        {
            this.game = game;
            queue = new RenderQueue(game.Files, game.Settings);
            badge = new Badge(queue, OpenQueue);
            optionsTab = new OptionsTab(
                game, queue, OpenQueue, OpenLogoColours);
            profileWindows = new ProfileWindows(game.Members);
            desk = new NoticeDesk(
                game, profileWindows, OpenNotices, OpenQueue);
            news = new NoticeNews(
                game, queue, desk.List, OpenQueue, Restart);
            dimmer = new MusicDimmer(game.Members);
            mapPictures = new SmallPictures<string>(
                File.ReadAllBytes, MapPictureSize);
            dialogFit = new DialogFit(game.Members);
            friendsButton = new FriendsButton(game, OpenFriends);
            resultsButton = new ResultsButton(game.Members);
            profilePictures = game.ProfilePictures();
        }

        public bool IsOpen => page != null;

        public bool HoldsMouse => IsOpen
            || badge.IsOver(mouse) || desk.IsOver(mouse);

        public bool ShowsRenderScreen => page is RenderScreen;

        public OptionsTab OptionsTab => optionsTab;

        public FriendsButton FriendsButton => friendsButton;

        private bool IsCovered => page != null || wanted != null;

        // neki draws its window over this.
        public void DrawBehindWindow()
        {
            if (!IsCovered && desk.HasBorderBehindWindow)
            {
                using GlState state = new GlState();
                stage ??= new Stage();
                stage.Draw(state.Size, current =>
                    desk.DrawBehindWindow(current, news.Work));
            }
        }

        public void Draw()
        {
            bool isPlaying = game.IsInGameplay;
            queue.Update(isPlaying);
            FolderPicker.Update();
            optionsTab.Update();
            LogoHost.Update(game);
            dialogFit.Update();
            resultsButton.Update();
            FinishFetch();
            if (isPlaying)
            {
                Close();
                GifHost.Rest();
            }
            else
            {
                GifHost.Update(game);
                friendsButton.Update();
            }
            if (ShowsRenderScreen && game.PlaysMusic)
            {
                stoppedMusic = true;
                game.PauseMusic();
            }
            MoveMouse();
            bool isCovered = IsCovered;
            UpdateNotices(isCovered);
            badge.Update();
            bool hasNotices = desk.IsShown || desk.HasBorderBehindWindow;
            bool showsBadge = !isPlaying && !isCovered
                && !hasNotices && badge.IsWanted;
            if (!showsBadge)
            {
                badge.Hide(forgetsNews: isCovered || hasNotices);
            }
            if (showsBadge || desk.IsShown || isCovered)
            {
                DrawOver(showsBadge);
            }
        }

        public bool OpensProfileMenu()
        {
            if (game.IsInMultiplayer)
            {
                return false;
            }
            profileWindows.Menu = ProfileMenu.Open(
                game, words => desk.List.Add(words));
            return true;
        }

        public void OpenScore(object score)
        {
            ScoreMap? map = game.ReadScore(score);
            if (map == null)
            {
                return;
            }
            bool failed = tools?.Status == TaskStatus.RanToCompletion
                && tools.Result.Ffmpeg == null;
            if (tools == null || failed)
            {
                string folder = game.Files.Folder;
                tools = Task.Run(() => RenderTools.Find(folder));
            }
            Close();
            wanted = map;
        }

        public bool MouseDown()
        {
            if (page != null)
            {
                page.MouseDown(mouse);
                return true;
            }
            if (badge.IsOver(mouse))
            {
                badge.MouseDown(mouse);
                return true;
            }
            if (desk.IsOver(mouse))
            {
                desk.MouseDown(mouse);
                return true;
            }
            return false;
        }

        public bool RightDown()
        {
            if (page != null)
            {
                (page as ITakesRightClick)?.RightDown(mouse);
                return true;
            }
            bool isOverNotices = desk.IsOver(mouse);
            if (isOverNotices)
            {
                desk.RightDown(mouse);
            }
            return isOverNotices;
        }

        public void MouseUp()
        {
            page?.MouseUp();
        }

        public bool Wheel(int clicks, bool withControl)
        {
            page?.Wheel(mouse, clicks, withControl);
            return IsOpen;
        }

        public bool KeyDown(Keys key)
        {
            if (page == null)
            {
                return false;
            }
            page.KeyDown(key);
            return true;
        }

        public bool AsksBeforeExit()
        {
            if (exits || queue.Left == 0)
            {
                return false;
            }
            AskAboutRenders(beforeExit: () => { });
            return true;
        }

        public void AddResultsButton(
            object layer, object score, bool canWatch)
        {
            if (game.Settings.HasResultsButton && canWatch)
            {
                resultsButton.AddTo(layer, () => OpenOrFetch(score));
            }
        }

        public void OpenOrFetch(object score)
        {
            game.PackNewReplay(score);
            if (game.HasReplay(score) || game.HasReplayData(score))
            {
                OpenScore(score);
                return;
            }
            if (fetch?.Score != score)
            {
                ShowFetch(GameNotices.Downloading());
                fetch = new ReplayFetch(game, score);
                fetch.Start();
            }
        }

        private void FinishFetch()
        {
            if (fetch?.IsLeftBehind == true)
            {
                fetch = null;
                ForgetFetch();
            }
            if (fetch?.HasAnswer != true)
            {
                return;
            }
            object score = fetch.Score;
            fetch = null;
            ForgetFetch();
            if (game.HasReplayData(score))
            {
                OpenScore(score);
                return;
            }
            desk.List.Add(GameNotices.NoReplay());
        }

        private void ShowFetch(NoticeWords words)
        {
            ForgetFetch();
            fetchNotice = desk.List.Add(words);
        }

        private void ForgetFetch()
        {
            if (fetchNotice != null)
            {
                desk.List.Remove(fetchNotice);
                fetchNotice = null;
            }
        }

        private void UpdateNotices(bool isCovered)
        {
            NoticesPage? panel = page as NoticesPage;
            news.Update(seesVideos: page is QueueWindow);
            desk.Update(mouse, isCovered, panel != null);
            dimmer.Update(panel?.IsLeaving == false);
        }

        private void Restart(Action openLauncher)
        {
            if (queue.Left > 0)
            {
                AskAboutRenders(openLauncher);
                return;
            }
            Exit(() => { }, openLauncher);
        }

        private void AskAboutRenders(Action beforeExit)
        {
            Close();
            ExitQuestion.Ask(game, queue, OpenQueue,
                finishLater: () => Exit(queue.Stop, beforeExit),
                cancel: () => Exit(queue.CancelAll, beforeExit));
        }

        private void Exit(Action endRenders, Action beforeExit)
        {
            exits = true;
            endRenders();
            queue.WaitForCleanUp();
            beforeExit();
            game.Exit();
        }

        private void OpenQueue()
        {
            Close();
            page = new QueueWindow(queue, game.Settings, Close);
        }

        private void OpenNotices()
        {
            Close();
            page = new NoticesPage(
                desk.List, queue, mapPictures, OpenQueue, Close);
        }

        public void OpenFriends()
        {
            Close();
            page = new FriendsPage(
                game.FriendEditor(), profilePictures, Close);
        }

        private void OpenLogoColours()
        {
            if (LogoHost.Stored == null)
            {
                return;
            }
            Close();
            LogoColourEditor editor = new LogoColourEditor(
                game.Settings.Logo, LogoHost.Show,
                colours => game.Settings.Logo = colours);
            page = new LogoColoursPage(
                editor, LogoHost.Stored, Close);
        }

        private RenderScreen RenderPage(ScoreMap score, Size size)
        {
            LookShelf shelf = StartingChoices.Shelf(
                game.Settings, game.Files, score.Replay.Mode,
                game.Scoreboard(score.Replay));
            return new RenderScreen(game.Files, game.Settings, queue,
                tools!, score, StartingChoices.From(game.Settings,
                    StartingChoices.SaveFolder(game), shelf.Game),
                shelf, size, Close);
        }

        private void Close()
        {
            page?.Closed();
            page = null;
            wanted = null;
            if (stoppedMusic)
            {
                stoppedMusic = false;
                game.PlayMusic();
            }
        }

        private void MoveMouse()
        {
            PointF now = game.Cursor;
            if (now == mouse)
            {
                return;
            }
            mouse = now;
            if (page != null)
            {
                page.MouseMove(mouse);
            }
            else if (badge.IsShown)
            {
                badge.MouseMove(mouse);
            }
            else
            {
                desk.MouseMove(mouse);
            }
        }

        private void DrawOver(bool showsBadge)
        {
            using GlState state = new GlState();
            stage ??= new Stage();
            if (wanted != null)
            {
                page = RenderPage(wanted, state.Size);
                wanted = null;
            }
            stage.Draw(state.Size, current =>
            {
                if (showsBadge)
                {
                    badge.Draw(current);
                }
                if (desk.IsShown)
                {
                    desk.Draw(current, news.Work);
                }
                page?.Draw(current);
            });
        }
    }
}
