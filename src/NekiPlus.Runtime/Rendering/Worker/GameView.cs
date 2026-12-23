using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NekiPlus.Runtime.Rendering.Audio;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering
{
    public sealed class GameView
    {
        private const string PlayMode = "Play";
        private const string ResultsMode = "Rank";
        private static readonly string[] HitCounts =
        {
            "hit300", "hit100", "hit50", "geki", "katu", "miss",
        };

        private const BindingFlags Hidden = BindingFlags.Instance
            | BindingFlags.NonPublic | BindingFlags.Public;

        private readonly GameMembers members;
        private readonly FieldInfo mode;
        private readonly FieldInfo audioTime;
        private readonly FieldInfo player;
        private readonly FieldInfo track;
        private readonly FieldInfo framebuffer;
        private readonly MethodInfo trackChannel;
        private readonly FieldInfo trackRate;
        private readonly FieldInfo trackLength;
        private readonly FieldInfo speakerDelay;
        private readonly FieldInfo playerScore;
        private readonly LiveSettings settings;
        private INekiScore? lastScore;

        public GameView(GameMembers members)
        {
            this.members = members;
            mode = members.Field("mode");
            audioTime = members.Field("audioTime");
            player = members.Field("player");
            track = members.Field("currentTrack");
            framebuffer = members.Field("baseFramebuffer");
            trackChannel = members.Method("trackChannel");
            trackRate = members.Field("trackRate");
            trackLength = members.Field("trackLength");
            playerScore = members.Field("playerScore");
            speakerDelay = members.Field("expectsSpeakerDelay");
            settings = new LiveSettings((IDictionary<string, object>)
                members.Field("settings").GetValue(null)!);
        }

        public string Mode => mode.GetValue(null)!.ToString()!;

        public bool IsPlaying => Mode == PlayMode
            && player.GetValue(null) != null;

        public bool ShowsResults => Mode == ResultsMode;

        public int SongTimeMs => (int)audioTime.GetValue(null)!;

        public object? Track => track.GetValue(null);

        public int BaseFramebuffer
        {
            get => (int)framebuffer.GetValue(null)!;
            set => framebuffer.SetValue(null, value);
        }

        // neki shows the map 15 ms ahead of the song on devices where it
        // expects slow speakers. A video has no such delay.
        private double SpeakerDelayMs =>
            (bool)speakerDelay.GetValue(null)! ? 15.0 : 0.0;

        public void Change(string setting, int value)
        {
            if (setting == WorkerSettings.HudKey)
            {
                settings.Set(setting, value != 0);
                return;
            }
            settings.Set(setting, (double)value);
            if (setting == WorkerSettings.DimKey)
            {
                members.Field("dim").SetValue(null, value);
            }
        }

        public void WatchReplay()
        {
            object screen = members.Field("screen").GetValue(null)!;
            members.Method("watchReplay").Invoke(screen, null);
        }

        public double SongLengthMs => Track is object current
            ? (double)trackLength.GetValue(current)! : 0;

        public SongPlace? Song()
        {
            object? current = Track;
            if (current == null || !trackRate.DeclaringType!
                .IsInstanceOfType(current))
            {
                return null;
            }
            const double fullRate = 100.0;
            double percent = (double)trackRate.GetValue(current)!;
            double rate = percent / fullRate;
            double position =
                VirtualTrack.Position(current, percent, SongLengthMs);
            return new SongPlace(
                current,
                (int)trackChannel.Invoke(current, null)!,
                position + (SpeakerDelayMs * rate),
                rate,
                VirtualTrack.IsPlaying(current));
        }

        // Outside an export the song plays on neki's own clock.
        public SongPlace? LiveSong()
        {
            SongPlace? song = Song();
            return song == null ? null : new SongPlace(
                song.Track, song.Channel, SongTimeMs, song.Rate,
                !IsReplayPaused);
        }

        public bool CanControlReplay =>
            (bool)PlayerProperty("CanControlReplay");

        public bool IsReplayPaused =>
            (bool)PlayerProperty("IsReplayViewerPaused");

        public int ReplayEndMs => (int)PlayerProperty("ReplayEndTime");

        public IReadOnlyList<int[]> Judgements =>
            (IReadOnlyList<int[]>)members.Field("judgements")
                .GetValue(player.GetValue(null))!;

        public void SeekReplay(int songMs)
        {
            members.Method("seekReplay").Invoke(
                player.GetValue(null), new object[] { songMs });
        }

        public void ToggleReplay()
        {
            members.Method("pauseReplay").Invoke(
                player.GetValue(null), null);
        }

        public bool IsWorkingOutPp =>
            Answer("countsPp") && !Answer("ppIsReady");

        public void RememberScore()
        {
            lastScore = playerScore.GetValue(null) as INekiScore
                ?? lastScore;
        }

        public string LastScore()
        {
            if (lastScore == null)
            {
                return string.Empty;
            }
            IEnumerable<object> hits = HitCounts.Select(
                name => members.Field(name).GetValue(lastScore)!);
            return lastScore.Points + " " + lastScore.Combo
                + " " + string.Join(" ", hits);
        }

        private bool Answer(string question)
        {
            return (bool)members.Method(question).Invoke(null, null)!;
        }

        private object PlayerProperty(string name)
        {
            return player.FieldType.GetProperty(name, Hidden)!
                .GetValue(player.GetValue(null))!;
        }

        public static byte[]? SongFile(object track)
        {
            FieldInfo? source = track.GetType().GetFields(Hidden)
                .FirstOrDefault(field =>
                    typeof(Stream).IsAssignableFrom(field.FieldType));
            if (source?.GetValue(track) is not Stream stream)
            {
                return null;
            }
            long before = stream.Position;
            stream.Position = 0;
            using MemoryStream copy = new MemoryStream();
            stream.CopyTo(copy);
            stream.Position = before;
            return copy.ToArray();
        }
    }
}
