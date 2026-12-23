using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // The render screen opens with everything as it is in the game.
    public static class StartingChoices
    {
        private const int FullVolume = 100;
        private const double FullPercent = 100.0;

        public static RenderChoices From(
            LiveSettings live, string folder, Look look)
        {
            return new RenderChoices
            {
                Folder = folder,
                MusicPercent =
                    live.Number(WorkerSettings.MusicKey, FullVolume),
                HitsoundPercent =
                    live.Number(WorkerSettings.HitsoundKey, FullVolume),
                EffectsPercent =
                    live.Number(WorkerSettings.EffectsKey, FullVolume),
                UsesMapSounds = !live.Flag("IgnoreBeatmapSamples"),
                Look = look.Copy(),
            };
        }

        public static LookShelf Shelf(
            LiveSettings live, GameFiles files, int mode,
            BoardSource board)
        {
            string[] hud = HudOf(files, mode);
            return new LookShelf(LookOf(live, hud),
                SkinList.In(files.OsuFolder),
                HudParts.For(hud, mode).ToList(),
                new LookBook(files.DataFile(LookBook.FileName)), board);
        }

        public static string SaveFolder(GameControls game)
        {
            string chosen = game.Settings.Folder;
            return chosen.Length == 0
                ? game.Files.UsualExports : chosen;
        }

        private static Look LookOf(
            LiveSettings live, IReadOnlyList<string> hud)
        {
            string skin = live.Text("Skin");
            return new Look
            {
                Skin = skin.Length == 0 ? SkinList.Default : skin,
                UsesMapSkin = !live.Flag("IgnoreBeatmapSkins"),
                CursorPercent = CursorPercent(live.Text("CursorSize")),
                Switches = GameSwitches.All.Select(one => one.Key)
                    .Where(live.Flag).ToList(),
                ShowHud = live.Flag("ShowInterface"),
                ShowKeys = live.Flag("KeyOverlay"),
                ShowScoreboard = live.Flag("ScoreboardVisible"),
                Board = BoardOf(live),
                ShowStoryboard = live.Flag("ShowStoryboard"),
                ShowVideo = live.Flag("Video"),
                DimPercent = live.Number(WorkerSettings.DimKey, 0),
                ShowMods = HudFile.Shows(hud, HudFile.Mods),
                HudParts = HudParts.ShownIn(hud),
            };
        }

        private static BoardPick BoardOf(LiveSettings live)
        {
            string ranking = live.Text("RankType");
            bool isLocalPp = ranking == "LocalPerformance";
            bool isLocal = isLocalPp || ranking == "Local";
            bool isPp = isLocal
                ? isLocalPp : live.Flag("NekiPlusRankingByPp");
            BoardScope online = live.Flag("NekiPlusRankingFriends")
                ? BoardScope.Friends : BoardScope.Global;
            return new BoardPick
            {
                Scope = isLocal ? BoardScope.Local : online,
                ByPp = isPp && !live.Flag("NekiPlusShowScoreOnPpBoards"),
                SameMods = ranking == "SelectedMod",
            };
        }

        private static int CursorPercent(string size)
        {
            // Some of neki's numbers print with the PC's own comma.
            bool isNumber = double.TryParse(size.Replace(',', '.'),
                NumberStyles.Float, CultureInfo.InvariantCulture,
                out double share);
            return !isNumber ? Look.UsualCursor : ClipRange.Within(
                (int)Math.Round(share * FullPercent),
                Look.SmallestCursor, Look.BiggestCursor);
        }

        private static string[] HudOf(GameFiles files, int mode)
        {
            string own = files.DataFile(HudFile.Names[mode]);
            string path = File.Exists(own)
                ? own : files.DataFile(HudFile.UsualName);
            return File.Exists(path)
                ? File.ReadAllLines(path) : new string[0];
        }
    }
}
