using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Rendering;

public sealed class RenderParts
{
    private const string FrameTimeUniform = "g_Time";
    private const string IpcRegister = "RegisterWellKnownServiceType";
    private const string LauncherFlag = "--launcher";
    private const string SplashText = "starting...";
    private const string DimSetting = "DimLevel";
    private const string NoReplayNotice = "This score has no replay data saved!";
    private const string WindowName = "NewGLControl";
    private const string ReplayBanner = "REPLAY MODE - Watching ";
    public const string MouseCursor = "System.Windows.Forms.Cursor";
    private const string JudgementList = "System.Collections.Generic.List`1<System.Int32[]>";
    private const string KeysPart = "Key overlay";
    private const string PopupNotice = "Notification: ";
    private const string VolumeAnchor = "volume-background-gradient";
    private const string AudioReady = "BASS Initialised (wasapi: {0} latency: {1} minbuff: {2})";
    private const string PpCounterThread = "pp counter difficulty";
    private const string AudioSetup = "Setting bass variables...";

    public required TypeDef Game { get; init; }
    public required MethodDef Draw { get; init; }
    public required MethodDef EndOfFrame { get; init; }
    public required MethodDef FrameLimit { get; init; }
    public required TypeDef Track { get; init; }
    public required FieldDef TrackRate { get; init; }
    public required FieldDef TrackLength { get; init; }
    public required MethodDef TrackToggle { get; init; }
    public required MethodDef TrackChannel { get; init; }
    public required MethodDef DrawsLess { get; init; }
    public required TypeDef Window { get; init; }
    public required MethodDef GameWindow { get; init; }
    public required MethodDef FrontCheck { get; init; }
    public required MethodDef MouseReader { get; init; }
    public required MethodDef IpcStart { get; init; }
    public required MethodDef LauncherWanted { get; init; }
    public required MethodDef FindsTwin { get; init; }
    public required MethodDef Splash { get; init; }
    public required MethodDef ComesForward { get; init; }
    public required FieldDef Dim { get; init; }
    public required MethodDef AudioSetupMethod { get; init; }
    public required MethodDef RunAudioAction { get; init; }
    public required MethodDef PlayChannel { get; init; }
    public required MethodDef PauseChannel { get; init; }
    public required MethodDef StopChannel { get; init; }
    public required FieldDef BaseFramebuffer { get; init; }
    public required MethodDef WatchReplay { get; init; }
    public required MethodDef SeekReplay { get; init; }
    public required MethodDef PauseReplay { get; init; }
    public required MethodDef EndsPlay { get; init; }
    public required FieldDef Judgements { get; init; }
    public required IReadOnlyList<MethodDef> ReplayOverlayDraws { get; init; }
    public required MethodDef KeysDraw { get; init; }
    public required MethodDef ScoreboardBuild { get; init; }
    public required MethodDef ScoreboardHint { get; init; }
    public required IReadOnlyList<MethodDef> Popups { get; init; }
    public required MethodDef VolumeDialsDraw { get; init; }
    public required FieldDef Mode { get; init; }
    public required FieldDef Screen { get; init; }
    public required FieldDef Player { get; init; }
    public required FieldDef PlayerScore { get; init; }
    public required FieldDef AudioTime { get; init; }
    public required FieldDef CurrentTrack { get; init; }
    public required FieldDef ExpectsSpeakerDelay { get; init; }
    public required IReadOnlyList<FieldDef> HitCounts { get; init; }
    public required TypeDef PpCounter { get; init; }

    public static RenderParts Find(ModuleDefMD module)
    {
        TypeDef scoreType = ModuleSearch.Single(
            module.GetTypes().Where(type =>
                type.Properties.Any(property => property.Name == "ReplayFileName")),
            "score type");
        MethodDef draw = Single(module, method =>
            method.Name == "Draw" && ModuleSearch.LoadsString(method, FrameTimeUniform), "frame draw");
        TypeDef game = draw.DeclaringType;
        MethodDef endOfFrame = ModuleSearch.Single(
            WithBodies(game).Where(method => Calls(method, "System.Threading.Thread", "Sleep")
                && Calls(method, null, "GetElapsedMilliseconds")),
            "frame clock");
        MethodDef limit = CalledIn(endOfFrame)
            .Only(method => method.DeclaringType == game
                && method.ReturnType.ElementType == ElementType.R8
                && method.Parameters.Count == 0);

        MethodDef trackSetup = Single(module, method =>
            method.IsConstructor && Calls(method, null, "BASS_FX_TempoCreate"), "track setup");
        TypeDef track = trackSetup.DeclaringType;
        MethodDef audioSetup = Single(module, method =>
            ModuleSearch.LoadsString(method, AudioSetup), "audio setup");
        TypeDef audio = audioSetup.DeclaringType;
        TypeDef channels = Single(module, method =>
            method.Name == "Play" && method.IsStatic && Calls(method, null, "BASS_ChannelPlay"),
            "channel play").DeclaringType;

        TypeDef player = Single(module, method =>
            ModuleSearch.LoadsString(method, "Replay rewind mismatch at "), "player").DeclaringType;
        (FieldDef mode, FieldDef clock) = FindGameState(game, audio);

        MethodDef scoreboardBuild = ModuleSearch.Single(
            WithBodies(player).Where(method => Calls(method, null, "GetScoreboardPosition")),
            "scoreboard build");

        MethodDef mouseReader = Single(module, method =>
            method.IsStatic
            && method.MethodSig.Params.Count == 0
            && Calls(method, MouseCursor, "get_Position")
            && Calls(method, null, "PointToClient"), "mouse reader");

        return new RenderParts
        {
            Game = game,
            Draw = draw,
            EndOfFrame = endOfFrame,
            FrameLimit = limit,
            Track = track,
            TrackRate = FieldReadBy(track, "GetPlaybackRate"),
            TrackLength = FindTrackLength(trackSetup),
            TrackToggle = ModuleSearch.Single(
                track.Methods.Where(method => !method.IsVirtual
                    && method.HasBody
                    && method.ReturnType.ElementType == ElementType.Boolean
                    && Calls(method, null, "IsPlaying")),
                "track toggle"),
            TrackChannel = CalledIn(track.Methods.Only(method => method.Name == "GetPosition"))
                .FirstMatch(method => method.MethodSig.HasThis
                    && method.ReturnType.ElementType == ElementType.I4),
            DrawsLess = CalledIn(draw)
                .Only(method => method.DeclaringType == game
                    && method.IsStatic
                    && method.MethodSig.Params.Count == 0
                    && method.ReturnType.ElementType == ElementType.Boolean),
            Window = Single(module, method =>
                ModuleSearch.LoadsString(method, WindowName), "window").DeclaringType,
            GameWindow = CalledIn(mouseReader)
                .Only(method => method.ReturnType.ElementType == ElementType.Class),
            FrontCheck = Single(module, method =>
                method.ReturnType.ElementType == ElementType.Boolean
                && Calls(method, null, "GetForegroundWindow"), "window in front check"),
            MouseReader = mouseReader,
            IpcStart = Single(module, method => Calls(method, null, IpcRegister), "ipc start"),
            Splash = Single(module, method =>
                ModuleSearch.LoadsString(method, SplashText), "splash window"),
            ComesForward = ModuleSearch.Single(
                game.Methods.Where(method => Calls(method, null, "SetForegroundWindow")),
                "window to front"),
            Dim = FindDim(module),
            LauncherWanted = Single(module, method =>
                ModuleSearch.LoadsString(method, LauncherFlag)
                && method.ReturnType.ElementType == ElementType.Boolean, "launcher check"),
            FindsTwin = Single(module, method =>
                method.IsStatic
                && method.ReturnType.ElementType == ElementType.Boolean
                && method.MethodSig.Params.Count == 0
                && Calls(method, null, "GetProcessesByName")
                && Calls(method, null, "get_ProcessName"), "running twin check"),
            AudioSetupMethod = audioSetup,
            RunAudioAction = ModuleSearch.Single(
                WithBodies(audio).Where(method => method.IsStatic
                    && method.MethodSig.Params.Count == 1
                    && method.MethodSig.Params[0].FullName == "System.Action"
                    && method.ReturnType.ElementType == ElementType.Void),
                "audio action runner"),
            PlayChannel = channels.Methods.Only(method => method.Name == "Play"),
            PauseChannel = channels.Methods.Only(method => method.Name == "Pause"),
            StopChannel = ModuleSearch.Single(
                WithBodies(channels).Where(method => Calls(method, null, "BASS_ChannelStop")),
                "channel stop"),
            BaseFramebuffer = FindBaseFramebuffer(module),
            WatchReplay = Single(module, method =>
                ModuleSearch.LoadsString(method, NoReplayNotice), "watch replay"),
            SeekReplay = ModuleSearch.Single(
                WithBodies(player).Where(method => method.MethodSig.Params.Count == 1
                    && method.MethodSig.Params[0].ElementType == ElementType.I4
                    && Calls(method, null, "get_CanControlReplay")
                    && Calls(method, null, "get_ReplaySeekFloor")),
                "replay seek"),
            PauseReplay = ModuleSearch.Single(
                WithBodies(player).Where(method => method.MethodSig.Params.Count == 0
                    && Calls(method, null, "get_CanControlReplay")
                    && Calls(method, null, "StopHitSounds")),
                "replay pause"),
            EndsPlay = ModuleSearch.Single(
                WithBodies(player).Where(method =>
                    Calls(method, null, "ValidateCompletionObjectCounts")),
                "end of play"),
            Judgements = ModuleSearch.Single(
                player.Fields.Where(field => !field.IsStatic
                    && field.FieldType.FullName == JudgementList),
                "replay judgements"),
            ReplayOverlayDraws = FindReplayOverlayDraws(module),
            KeysDraw = FindKeysDraw(player),
            ScoreboardBuild = scoreboardBuild,
            ScoreboardHint = FindScoreboardHint(scoreboardBuild),
            Popups = FindPopups(module),
            VolumeDialsDraw = Single(module, method =>
                    ModuleSearch.LoadsString(method, VolumeAnchor), "volume dials")
                .DeclaringType.Methods.Only(method => method.Name == "Draw"),
            Mode = mode,
            Screen = ModuleSearch.Single(
                game.Fields.Where(field => field.IsStatic
                    && field.FieldType.FullName == player.BaseType.FullName),
                "current screen"),
            Player = ModuleSearch.Single(
                player.Fields.Where(field => field.IsStatic
                    && field.FieldType.FullName == player.FullName),
                "current player"),
            PlayerScore = ModuleSearch.Single(
                player.Fields.Where(field => field.IsStatic && !field.IsPrivate
                    && field.FieldType.FullName == scoreType.FullName),
                "player score"),
            AudioTime = clock,
            CurrentTrack = ModuleSearch.Single(
                audio.Fields.Where(field => field.IsStatic
                    && field.FieldType.FullName == track.BaseType.FullName),
                "current track"),
            ExpectsSpeakerDelay = FindSpeakerDelayFlag(module),
            HitCounts = FindHitCounts(scoreType),
            PpCounter = Single(module, method =>
                ModuleSearch.LoadsString(method, PpCounterThread), "pp counter").DeclaringType,
        };
    }

    public static bool Calls(MethodDef method, string? type, string name)
    {
        return method.HasBody && method.Body.Instructions
            .Select(instruction => instruction.Operand)
            .OfType<IMethod>()
            .Where(called => called.IsMethod)
            .Any(called => called.Name == name
                && (type == null || called.DeclaringType.FullName == type));
    }

    private static IEnumerable<MethodDef> WithBodies(TypeDef type)
    {
        return type.Methods.Where(method => method.HasBody);
    }

    private static IEnumerable<MethodDef> CalledIn(MethodDef method)
    {
        return method.Body.Instructions
            .Select(instruction => instruction.Operand)
            .OfType<MethodDef>();
    }

    private static MethodDef Single(ModuleDefMD module, Func<MethodDef, bool> shape, string description)
    {
        return ModuleSearch.Single(ModuleSearch.MethodsWithBodies(module).Where(shape), description);
    }

    private static FieldDef FieldReadBy(TypeDef type, string getter)
    {
        MethodDef method = type.Methods.Only(candidate => candidate.Name == getter);
        return (FieldDef)method.Body.Instructions
            .Only(instruction => instruction.OpCode == OpCodes.Ldfld).Operand;
    }

    private static FieldDef FindSpeakerDelayFlag(ModuleDefMD module)
    {
        MethodDef setup = Single(module, method =>
            ModuleSearch.LoadsString(method, AudioReady), "audio ready notice");
        return setup.Body.Instructions
            .TakeWhile(instruction => instruction.Operand as string != AudioReady)
            .Where(instruction => instruction.OpCode == OpCodes.Stsfld)
            .Select(instruction => (FieldDef)instruction.Operand)
            .Last(field => field.FieldType.ElementType == ElementType.Boolean);
    }

    // The length is the only number the setup stores on the track's base type.
    private static FieldDef FindTrackLength(MethodDef trackSetup)
    {
        return trackSetup.Body.Instructions
            .Where(instruction => instruction.OpCode == OpCodes.Stfld)
            .Select(instruction => ((IField)instruction.Operand).ResolveFieldDefThrow())
            .Only(field => field.DeclaringType != trackSetup.DeclaringType
                && field.FieldType.ElementType == ElementType.R8);
    }

    private static FieldDef FindBaseFramebuffer(ModuleDefMD module)
    {
        MethodDef end = Single(module, method =>
            method.Name == "End" && Calls(method, null, "CopyTexImage2D"), "render target end");
        return end.Body.Instructions
            .Where(instruction => instruction.OpCode == OpCodes.Stsfld)
            .Select(instruction => (FieldDef)instruction.Operand)
            .Only(field => field.FieldType.ElementType == ElementType.I4);
    }

    private static IReadOnlyList<MethodDef> FindReplayOverlayDraws(ModuleDefMD module)
    {
        TypeDef overlay = Single(module, method =>
            ModuleSearch.LoadsString(method, ReplayBanner), "replay overlay").DeclaringType;
        MethodDef draw = overlay.Methods.Only(method => method.Name == "Draw");
        MethodDef drawLayer = ModuleSearch.FirstOf(CalledIn(draw), "replay overlay layer");
        List<MethodDef> draws = WithBodies(overlay)
            .Where(method => CalledIn(method).Contains(drawLayer))
            .ToList();
        return draws.Count == 2
            ? draws
            : throw new PatchException("The replay overlay's draw methods were not found.");
    }

    // The player makes the keys right before it names them "Key overlay" for the HUD editor.
    private static MethodDef FindKeysDraw(TypeDef player)
    {
        IList<Instruction> body = WithBodies(player)
            .FirstMatch(method => ModuleSearch.LoadsString(method, KeysPart))
            .Body.Instructions;
        Instruction create = body
            .TakeWhile(instruction => instruction.Operand as string != KeysPart)
            .Last(instruction => instruction.OpCode == OpCodes.Newobj);
        return ((IMethod)create.Operand).ResolveMethodDefThrow()
            .DeclaringType.Methods.Only(method => method.Name == "Draw");
    }

    // The hint "Hit <Tab> to toggle scoreboard!" is the only text the new board is given.
    private static MethodDef FindScoreboardHint(MethodDef build)
    {
        TypeDef board = CalledIn(build).Only(method => method.Name == "SortAndLayout").DeclaringType;
        return ModuleSearch.Single(
            CalledIn(build).Distinct().Where(method => method.DeclaringType == board
                && method.MethodSig.Params.Count == 1
                && method.MethodSig.Params[0].ElementType == ElementType.String),
            "scoreboard hint");
    }

    private static IReadOnlyList<MethodDef> FindPopups(ModuleDefMD module)
    {
        List<MethodDef> popups = ModuleSearch.MethodsWithBodies(module)
            .Where(method => ModuleSearch.LoadsString(method, PopupNotice))
            .ToList();
        return popups.Count == 2 && popups.All(method => method.ReturnType.ElementType == ElementType.Void)
            ? popups
            : throw new PatchException("neki's two popups were not found.");
    }

    // One small method turns a clock kind into a time, reading the song time and the game time.
    private static (FieldDef Mode, FieldDef AudioTime) FindGameState(TypeDef game, TypeDef audio)
    {
        MethodDef clockPicker = ModuleSearch.Single(
            WithBodies(game).Where(method => method.IsStatic
                && method.ReturnType.ElementType == ElementType.I4
                && method.MethodSig.Params.Count == 1
                && method.MethodSig.Params[0].IsValueType
                && method.Body.Instructions.Any(instruction => LoadsFrom(instruction, audio))),
            "clock picker");
        FieldDef audioTime = (FieldDef)clockPicker.Body.Instructions
            .Only(instruction => LoadsFrom(instruction, audio)).Operand;

        MethodDef lastMode = ModuleSearch.Single(
            WithBodies(game).Where(method => method.IsStatic
                && method.MethodSig.Params.Count == 0
                && IsModeType(method.ReturnType)
                && method.Body.Instructions.Count(instruction =>
                    instruction.OpCode == OpCodes.Ldsfld) >= 3),
            "last mode");
        FieldDef mode = lastMode.Body.Instructions
            .Where(instruction => instruction.OpCode == OpCodes.Ldsfld)
            .Select(instruction => (FieldDef)instruction.Operand)
            .ElementAt(1);
        return (mode, audioTime);
    }

    private static bool LoadsFrom(Instruction instruction, TypeDef type)
    {
        return instruction.OpCode == OpCodes.Ldsfld
            && instruction.Operand is FieldDef field
            && field.DeclaringType == type;
    }

    private static bool IsModeType(TypeSig type)
    {
        TypeDef? definition = type.ToTypeDefOrRef()?.ResolveTypeDef();
        return definition != null && definition.IsEnum
            && definition.Fields.Any(field => field.Name == "SelectPlay");
    }

    // A replay's header starts its numbers with 300s, 100s, 50s, gekis, katus and misses, in that order.
    private static IReadOnlyList<FieldDef> FindHitCounts(TypeDef scoreType)
    {
        MethodDef readHeader = ModuleSearch.Single(
            WithBodies(scoreType).Where(method => method.MethodSig.Params.Count == 1
                && Calls(method, null, "ReadUInt16")
                && Calls(method, null, "ReadBoolean")),
            "replay header reader");
        return readHeader.Body.Instructions
            .Where(instruction => instruction.OpCode == OpCodes.Stfld)
            .Select(instruction => (FieldDef)instruction.Operand)
            .Where(field => field.FieldType.ElementType == ElementType.U2)
            .Take(6)
            .ToList();
    }

    // neki copies the dim setting once, into the number the map is drawn with.
    private static FieldDef FindDim(ModuleDefMD module)
    {
        IList<Instruction> setup = Single(module, method =>
            method.IsStatic && ModuleSearch.LoadsString(method, DimSetting)
            && ModuleSearch.LoadsString(method, "ShowInterface"), "dim setting").Body.Instructions;
        object setting = setup
            .SkipWhile(instruction => instruction.Operand as string != DimSetting)
            .FirstMatch(instruction => instruction.OpCode == OpCodes.Stsfld)
            .Operand;
        IEnumerable<FieldDef> copies = module.GetTypes()
            .Select(type => type.FindStaticConstructor())
            .Where(start => start?.HasBody == true)
            .Select(start => start.Body.Instructions
                .SkipWhile(instruction => instruction.Operand != setting)
                .FirstOrDefault(instruction => instruction.OpCode == OpCodes.Stsfld)?.Operand)
            .OfType<FieldDef>();
        return ModuleSearch.Single(copies, "dim");
    }
}
