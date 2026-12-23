using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Rendering;

public static class RenderPatch
{
    public static void Apply(ModuleDefMD module, ModuleDefMD runtime)
    {
        RenderParts parts = RenderParts.Find(module);
        RenderHooks hooks = new RenderHooks(module, runtime);

        StepTheClock(parts, hooks);
        FollowTheClockWithTheSong(parts, hooks);
        CatchSounds(parts, hooks);
        KeepToItself(module, parts, hooks);
        CatchFrames(parts, hooks);
        ClientParts client = ClientParts.Find(module, parts);
        OptionsParts options = OptionsParts.Find(module, client.Colour);
        ResultsParts results = ResultsParts.Find(module, client.Score);
        DialogParts dialogs = DialogParts.Find(module, parts.Game, client.Dialog, options.Sprite);
        ClientPatch.Apply(module, parts, client, results, hooks);
        hooks.When("get_HidesMods", results.Mods);
        BoardParts board = BoardParts.Find(module, parts, client);
        hooks.RunFirst(board.Load, "ScoreboardFill", "Fill",
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, board.Map));
        GameMemberList.Embed(module, parts, client, options, results, dialogs, board);

        foreach (TypeDef type in new[]
        {
            parts.Game, parts.Track, parts.AudioSetupMethod.DeclaringType,
            parts.PlayChannel.DeclaringType, parts.IpcStart.DeclaringType,
            parts.LauncherWanted.DeclaringType, parts.FindsTwin.DeclaringType,
            parts.ReplayOverlayDraws[0].DeclaringType,
            parts.ScoreboardBuild.DeclaringType, parts.ScoreboardHint.DeclaringType,
            parts.Popups[0].DeclaringType, parts.VolumeDialsDraw.DeclaringType,
            parts.KeysDraw.DeclaringType,
            client.MouseInWindow.DeclaringType, client.KeyReader.DeclaringType,
            client.ScoreDialog.DeclaringType, client.ImportFiles.DeclaringType,
            client.Settings.DeclaringType, results.Buttons.DeclaringType,
        })
        {
            RankingsPatch.FixBranchSizes(type);
        }
    }

    private static void StepTheClock(RenderParts parts, RenderHooks hooks)
    {
        IList<Instruction> body = parts.EndOfFrame.Body.Instructions;
        hooks.PassResultThrough(body, "GetElapsedMilliseconds", "RenderClock", "Tick");
        hooks.PassResultThrough(body, parts.FrameLimit.Name, "RenderClock", "FrameLimit");
    }

    private static void FollowTheClockWithTheSong(RenderParts parts, RenderHooks hooks)
    {
        Instruction[] rate =
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, parts.TrackRate),
        };
        hooks.Replace(TrackMethod(parts, "GetPosition"), "VirtualTrack", "Position",
            rate[0], rate[0], rate[1],
            Instruction.Create(OpCodes.Ldarg_0), Instruction.Create(OpCodes.Ldfld, parts.TrackLength));
        hooks.Replace(TrackMethod(parts, "IsPlaying"), "VirtualTrack", "IsPlaying", rate[0]);
        hooks.Replace(TrackMethod(parts, "Play"), "VirtualTrack", "Play",
            rate[0], rate[0], rate[1], Instruction.Create(OpCodes.Ldarg_1));
        hooks.Replace(TrackMethod(parts, "Pause"), "VirtualTrack", "Pause", rate[0], rate[0], rate[1]);
        hooks.Replace(parts.TrackToggle, "VirtualTrack", "Toggle", rate[0], rate[0], rate[1]);
        hooks.Replace(TrackMethod(parts, "Seek"), "VirtualTrack", "Seek",
            rate[0], Instruction.Create(OpCodes.Ldarg_1));
        hooks.RunFirst(TrackMethod(parts, "SetPlaybackRate"), "VirtualTrack", "RateChanges",
            rate[0], rate[0], rate[1]);
    }

    private static MethodDef TrackMethod(RenderParts parts, string name)
    {
        return parts.Track.Methods.Single(method => method.Name == name);
    }

    private static void CatchSounds(RenderParts parts, RenderHooks hooks)
    {
        hooks.ReturnEarly(parts.RunAudioAction, "RenderMode", "RunsActionsInline",
            Instruction.Create(OpCodes.Ldarg_0));
        hooks.RunFirst(parts.PlayChannel, "SoundLog", "Played",
            Instruction.Create(OpCodes.Ldarg_0));
        hooks.RunFirst(parts.PauseChannel, "SoundLog", "Stopped",
            Instruction.Create(OpCodes.Ldarg_0));
        hooks.RunFirst(parts.StopChannel, "SoundLog", "Stopped",
            Instruction.Create(OpCodes.Ldarg_0));
        hooks.PassFirstArgumentThrough(parts.AudioSetupMethod, "BASS_Init", "RenderMode", "AudioDevice");
    }

    private static void KeepToItself(ModuleDefMD module, RenderParts parts, RenderHooks hooks)
    {
        hooks.Skip(parts.IpcStart, Instruction.Create(OpCodes.Ldc_I4_1));
        hooks.Skip(parts.LauncherWanted, Instruction.Create(OpCodes.Ldc_I4_0));
        hooks.Skip(parts.Splash);
        hooks.Skip(parts.ComesForward);
        hooks.Skip(parts.FindsTwin, Instruction.Create(OpCodes.Ldc_I4_0));
        hooks.HideWindow(module, parts.Window);
        hooks.PassResultThrough(
            parts.MouseReader.Body.Instructions, "get_Position", "RenderMode", "MousePosition");
        IEnumerable<MethodDef> notices = parts.ReplayOverlayDraws
            .Concat(parts.Popups)
            .Append(parts.ScoreboardHint)
            .Append(parts.VolumeDialsDraw);
        foreach (MethodDef notice in notices)
        {
            hooks.Skip(notice);
        }
        // Replays always show both, whatever the settings say.
        hooks.When("get_HidesScoreboard", parts.ScoreboardBuild);
        hooks.When("get_HidesKeys", parts.KeysDraw);
        hooks.When("get_StaysInPlay", parts.EndsPlay);
    }

    private static void CatchFrames(RenderParts parts, RenderHooks hooks)
    {
        IList<Instruction> body = parts.Draw.Body.Instructions;
        Instruction present = body.Single(instruction =>
            instruction.Operand is IMethod called && called.Name == "PresentFrame");
        Instruction window = body[body.IndexOf(present) - 1];
        Instruction self = body[body.IndexOf(present) - 2];
        if (self.OpCode != OpCodes.Ldarg_0 || window.OpCode != OpCodes.Call)
        {
            throw new PatchException("The frame present call has an unknown shape.");
        }
        RankingDropdownPatch.InsertBeforeTarget(body, self, new[]
        {
            Instruction.Create(OpCodes.Call, hooks.Method("RenderHost", "FrameDrawn")),
        });
        RankingDropdownPatch.InsertBeforeTarget(body, FirstInsideTry(parts.Draw), new[]
        {
            Instruction.Create(OpCodes.Call, hooks.Method("RenderHost", "FrameStarts")),
        });
        SkipFrames(parts, hooks);
        hooks.Skip(parts.DrawsLess, Instruction.Create(OpCodes.Ldc_I4_0));
    }

    // The song clock only moves when neki's frame counter does, so a skipped frame still counts.
    private static void SkipFrames(RenderParts parts, RenderHooks hooks)
    {
        IList<Instruction> body = parts.Draw.Body.Instructions;
        Instruction start = body[0];
        List<Instruction> skip = new List<Instruction>
        {
            Instruction.Create(OpCodes.Call, hooks.Method("RenderHost", "SkipsFrame")),
            Instruction.Create(OpCodes.Brfalse, start),
        };
        skip.AddRange(CountFrame(parts.Draw));
        RankingDropdownPatch.InsertBefore(body, start, skip);
    }

    private static IEnumerable<Instruction> CountFrame(MethodDef draw)
    {
        const int length = 6;
        Instruction[] end = draw.Body.Instructions.TakeLast(length).ToArray();
        OpCode[] shape =
        {
            OpCodes.Ldsfld, OpCodes.Ldc_I4_1, OpCodes.Conv_I8, OpCodes.Add, OpCodes.Stsfld, OpCodes.Ret,
        };
        if (!end.Select(instruction => instruction.OpCode).SequenceEqual(shape))
        {
            throw new PatchException("The frame counter at the end of the frame draw was not found.");
        }
        return end.Select(instruction => new Instruction(instruction.OpCode, instruction.Operand));
    }

    private static Instruction FirstInsideTry(MethodDef method)
    {
        return method.Body.ExceptionHandlers[0].TryStart;
    }
}
