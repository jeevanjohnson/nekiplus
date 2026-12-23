using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class GameControls
    {
        private const string PlayMode = "Play";
        private const string MenuMode = "Menu";
        private const string ExitMode = "Exit";
        private const string UnsavedReplay = "unsaved replay.osr";
        private const BindingFlags Any = BindingFlags.Instance
            | BindingFlags.Static | BindingFlags.NonPublic
            | BindingFlags.Public;

        private readonly FieldInfo mode;
        private readonly FieldInfo track;
        private readonly MethodInfo cursor;

        public GameControls(GameMembers members)
        {
            Members = members;
            mode = members.Field("mode");
            track = members.Field("currentTrack");
            cursor = members.Method("cursorPlace");
            Settings = new LiveSettings((IDictionary<string, object>)
                members.Field("settings").GetValue(null)!);
            Files = FindFiles();
        }

        public GameMembers Members { get; }

        public LiveSettings Settings { get; }

        public GameFiles Files { get; }

        public bool IsInGameplay =>
            mode.GetValue(null)!.ToString() == PlayMode;

        public bool ShowsMainMenu =>
            mode.GetValue(null)!.ToString() == MenuMode;

        public PointF Cursor
        {
            get
            {
                object place = cursor.Invoke(null, null)!;
                return new PointF(
                    Number(place, "X"), Number(place, "Y"));
            }
        }

        public bool PlaysMusic => track.GetValue(null) is object current
            && (bool)Call(current, "IsPlaying")!;

        public void PauseMusic()
        {
            Call(track.GetValue(null)!, "Pause");
        }

        public void PlayMusic()
        {
            if (track.GetValue(null) is object current)
            {
                Call(current, "Play", false);
            }
        }

        // The screen and the map that is picked on it.
        public (string Screen, object? Map) Place => (
            mode.GetValue(null)!.ToString()!,
            Members.Method("currentMap").Invoke(null, null));

        public ScoreMap? ReadScore(object score)
        {
            object? map = Members.Method("currentMap").Invoke(null, null);
            if (map == null)
            {
                return null;
            }
            string replay = HasReplay(score)
                ? (string)Members.Method("scoreReplay").Invoke(score, null)!
                : SaveReplayData(score);
            string file =
                (string)Members.Method("mapPath").Invoke(map, null)!;
            return ScoreMap.Read(Rooted(replay), Rooted(file));
        }

        public BoardSource Scoreboard(ReplayFile replay)
        {
            object map = Members.Method("currentMap").Invoke(null, null)!;
            int Fact(string name) => Convert.ToInt32(
                Members.Field(name).GetValue(map));
            BoardAccess access = new BoardAccess(GameCalls.Of(Members),
                FriendRanking.Shared.Twin(), Friends,
                Fact("mapOnlineId"), Fact("mapStatus"));
            return new BoardSource(access, replay);
        }

        public bool HasReplay(object score)
        {
            return (bool)Members.Method("scoreHasReplay")
                .Invoke(score, null)!;
        }

        // Only osu! knows for sure whether it kept an online score's replay.
        public bool MayHaveReplay(object score)
        {
            return HasReplay(score) || HasReplayData(score)
                || ((INekiScore)score).OnlineId > 0;
        }

        public bool HasReplayData(object score)
        {
            return Members.Field("replayData").GetValue(score)
                is byte[] data && data.Length > 0;
        }

        // neki packs a new play's frames only when its results are closed.
        public void PackNewReplay(object score)
        {
            bool hasFrames = Members.Field("replayFrames")
                .GetValue(score) is ICollection frames
                && frames.Count > 0;
            if (!hasFrames || HasReplay(score) || HasReplayData(score))
            {
                return;
            }
            string text = (string)Members.Method("framesText")
                .Invoke(score, null)!;
            object packed = Members.Method("compress").Invoke(
                null, new object[] { Encoding.ASCII.GetBytes(text) })!;
            Members.Field("replayData").SetValue(score, packed);
        }

        public void DownloadReplay(object score, Action<object> answer)
        {
            MethodInfo listen = Members.Method("whenDownloaded");
            Type listener = listen.GetParameters()[0].ParameterType;
            listen.Invoke(score, new object[]
            {
                Delegate.CreateDelegate(
                    listener, answer.Target, answer.Method),
            });
            Members.Method("download").Invoke(score, null);
        }

        public void Notify(string text)
        {
            const int shownMs = 3000;
            MethodInfo notice = Members.Method("notice");
            notice.Invoke(null, new[]
            {
                text, shownMs,
                Enum.ToObject(notice.GetParameters()[2].ParameterType, 0),
            });
        }

        public void AddButton(
            object dialog, string text, Color colour, Action press)
        {
            EventHandler pressed = (_, __) => press();
            Members.Method("dialogButton").Invoke(dialog, new object[]
            {
                text, Colour(colour), pressed, true, false, true,
            });
        }

        // Sits under neki's own Retry and Replay buttons and left of its
        // frame time. neki counts from the screen's right side to the
        // button's left side.
        public void AddResultsButton(
            object layer, string text, Color colour, Action press)
        {
            const float room = 48f;
            const float top = 452f;
            const float width = 118f;
            const float height = 22f;
            const float depth = 0.95f;
            EventHandler pressed = (_, __) => press();
            ConstructorInfo make = Members.Constructor("skinButton");
            Type vector = make.GetParameters()[1].ParameterType;
            object button = make.Invoke(new object?[]
            {
                text, Activator.CreateInstance(vector, width + room, top),
                Activator.CreateInstance(vector, width, height),
                depth, Colour(colour), pressed, true, true, null, true,
            });
            IEnumerable sprites = button.GetType().GetFields(Any)
                .Select(field => field.GetValue(button))
                .OfType<IList>().Single();
            foreach (object sprite in sprites)
            {
                Members.Method("addSprite")
                    .Invoke(layer, new[] { sprite });
            }
        }

        public object ShowDialog(string title)
        {
            object dialog = Activator.CreateInstance(
                Members.Type("dialog"), Any, null,
                new object[] { title, false }, null)!;
            Members.Method("openDialog")
                .Invoke(null, new[] { dialog });
            return dialog;
        }

        public bool IsExit(int wantedMode)
        {
            return Enum.ToObject(mode.FieldType, wantedMode)
                .ToString() == ExitMode;
        }

        public void Exit()
        {
            object exit = Enum.Parse(mode.FieldType, ExitMode);
            Members.Method("setMode")
                .Invoke(null, new[] { exit, (object)false });
        }

        public object Colour(Color colour)
        {
            return Activator.CreateInstance(Members.Type("colour"), Any,
                null, new object[] { colour.R, colour.G, colour.B },
                null)!;
        }

        // neki refuses web requests that are not its own.
        public ProfilePictures ProfilePictures()
        {
            return new ProfilePictures((Func<long, byte[]>)
                Members.Method("profilePicture").CreateDelegate(
                    typeof(Func<long, byte[]>)));
        }

        public FriendEditor FriendEditor()
        {
            string store = GameCalls.ProfileStore(Members);
            string profile = GameCalls.Profile(Members);
            NekiCalls calls = GameCalls.Of(Members);
            return new FriendEditor(FriendBook.Shared(store), profile,
                new FriendEditorCalls(
                    name => GameCalls.LookUpPlayer(Members, name),
                    () => GameCalls.ProfileNames(Members),
                    work => ThreadPool.QueueUserWorkItem(_ => work()),
                    calls.OnGameThread,
                    () => FriendRanking.RefreshShared(store, profile)));
        }

        public List<Friend> Friends()
        {
            return FriendBook.Shared(GameCalls.ProfileStore(Members))
                .Of(GameCalls.Profile(Members));
        }

        private GameFiles FindFiles()
        {
            MethodInfo dataFile = Members.Method("dataFile");
            Type paths = dataFile.DeclaringType!;
            string Folder(string name) =>
                (string)paths.GetProperty(name, Any)!.GetValue(null)!;
            return new GameFiles(
                Assembly.GetEntryAssembly()!.Location,
                Folder("InstallDirectory"), Folder("CacheDirectory"),
                name => (string)dataFile.Invoke(
                    null, new object[] { name })!);
        }

        // neki keeps a downloaded replay in memory only, and a new play's
        // replay until its results are closed.
        private string SaveReplayData(object score)
        {
            Directory.CreateDirectory(Files.WorkFolder);
            string path = Path.Combine(Files.WorkFolder, UnsavedReplay);
            MethodInfo write = Members.Method("writeReplay");
            Type writer = write.GetParameters()[0].ParameterType;
            using FileStream file = File.Create(path);
            using IDisposable to =
                (IDisposable)Activator.CreateInstance(writer, file)!;
            write.Invoke(score, new object[] { to });
            return path;
        }

        private string Rooted(string path)
        {
            return Path.Combine(Files.OsuFolder, path);
        }

        private static float Number(object place, string name)
        {
            return Convert.ToSingle(place.GetType()
                .GetField(name, Any)!.GetValue(place));
        }

        private static object? Call(
            object target, string name, params object[] arguments)
        {
            return target.GetType().GetMethods(Any)
                .First(method => method.Name == name
                    && method.GetParameters().Length == arguments.Length)
                .Invoke(target, arguments);
        }
    }
}
