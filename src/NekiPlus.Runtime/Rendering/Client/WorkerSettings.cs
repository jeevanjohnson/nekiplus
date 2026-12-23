using System;
using System.Collections.Generic;
using System.Globalization;
using NekiPlus.Runtime.Rendering.Jobs;

namespace NekiPlus.Runtime.Rendering.Client
{
    public static class WorkerSettings
    {
        public const string HudKey = "ShowInterface";
        public const string DimKey = "DimLevel";
        public const string OutputKey = "NekiPlusOutput";
        public const string MasterKey = "VolumeUniversal";
        public const string MusicKey = "VolumeMusic";
        public const string HitsoundKey = "VolumeHitSound";
        public const string EffectsKey = "VolumeEffect";

        private const string GammaKey = "GameplayGammaByAR";
        private const string On = "1";
        private const string Off = "0";
        private const string Loudest = "100";

        public static Dictionary<string, int> Live(RenderChoices choices)
        {
            return new Dictionary<string, int>
            {
                [MusicKey] = choices.MusicPercent,
                [HitsoundKey] = choices.HitsoundPercent,
                [EffectsKey] = choices.EffectsPercent,
                [DimKey] = choices.Look.DimPercent,
                [HudKey] = choices.Look.ShowHud ? 1 : 0,
            };
        }

        public static bool IsVolume(string key)
        {
            return key == MusicKey || key == HitsoundKey
                || key == EffectsKey;
        }

        // Both are percents; the speakers count to 10000.
        public static int OutputLevel(
            RenderChoices choices, int previewPercent)
        {
            return choices.MasterPercent * previewPercent;
        }

        public static Dictionary<string, string> For(
            RenderChoices choices, WorkerJob job)
        {
            bool isExport = job.Kind == JobKind.Export;
            Dictionary<string, string> values = Quiet();
            values["Width"] = Text(job.Width);
            values["Height"] = Text(job.Height);
            values["FrameSync"] = isExport ? "Unlimited" : "Custom";
            values["CustomFrameLimit"] = Text(StepPlan.LowestStepRate);
            foreach (KeyValuePair<string, int> pair in Live(choices))
            {
                values[pair.Key] = Text(pair.Value);
            }
            AddLook(values, choices.Look);
            AddBoard(values, choices);
            values["IgnoreBeatmapSamples"] = Flag(!choices.UsesMapSounds);
            // A preview changes its loudness itself, so its meter always
            // hears the video at full volume.
            values[MasterKey] = isExport
                ? Text(choices.MasterPercent) : Loudest;
            // The hidden window never has focus.
            values["VolumeInactive"] = Loudest;
            return values;
        }

        private static void AddLook(
            Dictionary<string, string> values, Look look)
        {
            const double fullPercent = 100.0;
            if (look.Skin.Length > 0)
            {
                values["Skin"] = look.Skin;
            }
            values["IgnoreBeatmapSkins"] = Flag(!look.UsesMapSkin);
            values["CursorSize"] = (look.CursorPercent / fullPercent)
                .ToString(CultureInfo.InvariantCulture);
            foreach (GameSwitch one in GameSwitches.All)
            {
                values[one.Key] = Flag(look.Switches.Contains(one.Key));
            }
            if (look.IgnoresGamma)
            {
                values[GammaKey] = string.Empty;
            }
            values["KeyOverlay"] = Flag(look.ShowKeys);
            values["ScoreboardVisible"] = Flag(look.ShowScoreboard);
            values["ShowStoryboard"] = Flag(look.ShowStoryboard);
            values["Video"] = Flag(look.ShowVideo);
        }

        // neki ranks by pp in its own way on each kind of leaderboard, and
        // only while it does not show score on them.
        private static void AddBoard(
            Dictionary<string, string> values, RenderChoices choices)
        {
            bool isOnline = choices.BoardRows.Count > 0;
            bool byPp = choices.Look.Board.ByPp;
            string local = byPp ? "LocalPerformance" : "Local";
            values["RankType"] = isOnline ? "Top" : local;
            values["NekiPlusRankingByPp"] = Flag(isOnline && byPp);
            values["NekiPlusRankingFriends"] = Off;
            values["NekiPlusShowScoreOnPpBoards"] = Flag(!byPp);
        }

        private static Dictionary<string, string> Quiet()
        {
            return new Dictionary<string, string>
            {
                ["LowLatencyAudio"] = Off,
                ["CompatibilityContext"] = Off,
                ["Fullscreen"] = Off,
                ["Letterboxing"] = Off,
                ["DiscordBotEnabled"] = Off,
                ["DiscordRichPresence"] = Off,
                ["DiscordRichPresenceMode"] = "Off",
                ["OsuApiEnabled"] = Off,
                ["CheckBeatmapUpdates"] = Off,
                ["DetectPerformanceIssues"] = Off,
                ["FpsCounter"] = Off,
                ["PopupDuringGameplay"] = Off,
                ["MouseDisableButtons"] = Off,
                ["SavePassword"] = Off,
                ["Offset"] = Off,
            };
        }

        private static string Flag(bool value)
        {
            return value ? On : Off;
        }

        private static string Text(int number)
        {
            return number.ToString(CultureInfo.InvariantCulture);
        }
    }
}
