using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Rendering;

public static class ClientPatch
{
    private const string Host = "Ui.ClientHost";
    private const string SpeedKey = "NekiPlusRenderSpeed";
    private const string PauseKey = "NekiPlusRenderPause";
    private const string NameKey = "NekiPlusRenderName";
    private const string FolderKey = "NekiPlusRenderFolder";
    private const string TabKey = "NekiPlusRenderTab";
    private const string VolumeKey = "NekiPlusRenderVolume";
    private const string ResultsKey = "NekiPlusRenderResults";
    private const string NoticePreviewKey = "NekiPlusNoticePreviews";
    private const string NoticeSoundKey = "NekiPlusNoticeSound";
    private const string UsualSpeed = "Background";
    private const string UsualTab = "video";
    private const string UsualName = "{player} - {artist} - {title} [{diff}] ({mods})";
    private const string ScoreDialogAnchor = "Use these mods";

    public static void Apply(
        Weaver weaver, RenderParts parts, ClientParts client,
        ResultsParts results, OptionsParts options, RenderHooks hooks)
    {
        AddSettings(weaver);
        DrawBehindWindow(weaver, parts, hooks);
        DrawOverGame(weaver, parts, hooks);
        TakeInput(weaver, client, hooks);
        AddScoreButton(weaver, client, hooks);
        AddResultsButton(weaver, results, hooks);
        AskBeforeExit(client, hooks);
        KeepMusicOff(client, hooks);
        ShowWindowsCursor(client, hooks);
        KeepCursorShown(weaver, client, hooks);
        AddOptionsTab(weaver, options, hooks);
        hooks.Skip(client.ImportFiles);
    }

    private static void AddSettings(Weaver weaver)
    {
        NekiSetting.AddText(weaver, SpeedKey, UsualSpeed);
        NekiSetting.AddText(weaver, NameKey, UsualName);
        NekiSetting.AddText(weaver, FolderKey, string.Empty);
        NekiSetting.AddText(weaver, TabKey, UsualTab);
        NekiSetting.AddText(weaver, VolumeKey, string.Empty);
        NekiSetting.Add(weaver, PauseKey, startsOn: true);
        NekiSetting.Add(weaver, ResultsKey, startsOn: true);
        NekiSetting.Add(weaver, NoticePreviewKey, startsOn: true);
        NekiSetting.Add(weaver, NoticeSoundKey, startsOn: true);
    }

    private static void DrawBehindWindow(Weaver weaver, RenderParts parts, RenderHooks hooks)
    {
        WovenMethod draw = weaver.Into(parts.Draw);
        Instruction window = draw.Previous(draw.Place("window draw", DrawsWindow));
        if (window.OpCode != OpCodes.Ldsfld)
        {
            throw new PatchException("The window draw has an unknown shape.");
        }
        draw.Before(window, Jumps.RunNewCode, new[]
        {
            Instruction.Create(OpCodes.Call, hooks.Method(Host, "DrawBehindWindow")),
        });
    }

    private static bool DrawsWindow(Instruction instruction)
    {
        return instruction.Operand is IMethod { Name.String: "DrawDialog" };
    }

    // neki draws its cursor right after this place, so the overlay stays under it.
    private static void DrawOverGame(Weaver weaver, RenderParts parts, RenderHooks hooks)
    {
        WovenMethod draw = weaver.Into(parts.Draw);
        Instruction cursorCheck = draw.Code
            .SkipWhile(instruction => !DrawsWindow(instruction))
            .Only(instruction => instruction.OpCode == OpCodes.Brtrue
                || instruction.OpCode == OpCodes.Brtrue_S);
        draw.Before(cursorCheck, Jumps.RunNewCode, new[]
        {
            Instruction.Create(OpCodes.Call, hooks.Method(Host, "Draw")),
        });
    }

    private static void TakeInput(Weaver weaver, ClientParts client, RenderHooks hooks)
    {
        hooks.PassReturnThrough(client.MouseInWindow, Host, "MouseInWindow");
        WovenMethod reader = weaver.Into(client.KeyReader);
        Instruction read = reader.Place("keyboard read", instruction =>
            instruction.Operand is IMethod called && called.Name == "GetKeyboardState");
        Instruction keys = reader.Previous(read);
        Instruction after = reader.Next(read);
        if (!keys.IsLdloc() || after.OpCode != OpCodes.Pop)
        {
            throw new PatchException("The keyboard read has an unknown shape.");
        }
        reader.After(after, Jumps.SkipNewCode, new[]
        {
            new Instruction(keys.OpCode, keys.Operand),
            Instruction.Create(OpCodes.Call, hooks.Method(Host, "FilterKeys")),
        });
    }

    // neki only adds its delete and export buttons to scores on this PC, so
    // this one goes after them, where online scores pass too.
    private static void AddScoreButton(Weaver weaver, ClientParts client, RenderHooks hooks)
    {
        WovenMethod dialog = weaver.Into(client.ScoreDialog);
        Instruction text = dialog.Place($"'{ScoreDialogAnchor}' button", instruction =>
            instruction.Operand as string == ScoreDialogAnchor);
        Instruction nextButton = dialog.Previous(text);
        if (nextButton.OpCode != OpCodes.Ldarg_0)
        {
            throw new PatchException("The score dialog's buttons have an unknown shape.");
        }
        dialog.Before(nextButton, Jumps.RunNewCode, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Call, hooks.Method(Host, "AddScoreButton")),
        });
    }

    private static void AddResultsButton(Weaver weaver, ResultsParts results, RenderHooks hooks)
    {
        WovenMethod buttons = weaver.Into(results.Buttons);
        buttons.Before(buttons.Last, Jumps.RunNewCode, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, results.Layer),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, results.Score),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, results.WatchButton),
            Instruction.Create(OpCodes.Call, hooks.Method(Host, "AddResultsButton")),
        });
    }

    private static void AskBeforeExit(ClientParts client, RenderHooks hooks)
    {
        hooks.ReturnEarly(client.SetMode, Host, "StaysOpen",
            Instruction.Create(OpCodes.Ldarg_0));
        hooks.ReturnEarly(client.ExitQuestion, Host, "AsksBeforeExit");
    }

    // Song select restarts stopped music on every frame, so pausing it is not enough.
    private static void KeepMusicOff(ClientParts client, RenderHooks hooks)
    {
        hooks.SkipWhile(Host, "KeepsMusicOff", client.PlayMapSong,
            Instruction.Create(OpCodes.Ldc_I4_0));
    }

    // neki first picks its own cursor, then Windows' one, then whether that one is visible.
    private static void ShowWindowsCursor(ClientParts client, RenderHooks hooks)
    {
        const int choices = 3;
        List<FieldDef> fields = client.CursorChoice.Body.Instructions
            .Where(instruction => instruction.OpCode == OpCodes.Stsfld)
            .Select(instruction => (FieldDef)instruction.Operand)
            .Where(field => field.DeclaringType == client.CursorChoice.DeclaringType)
            .Distinct()
            .ToList();
        if (fields.Count != choices)
        {
            throw new PatchException("The cursor choice has an unknown shape.");
        }
        hooks.PassStoredThrough(client.CursorChoice, fields[0], Host, "GameCursor");
        hooks.PassStoredThrough(client.CursorChoice, fields[1], Host, "WindowsCursor");
    }

    private static void KeepCursorShown(Weaver weaver, ClientParts client, RenderHooks hooks)
    {
        const int hidesAfter = 5000;
        WovenMethod choice = weaver.Into(client.CursorChoice);
        Instruction limit = choice.Place("cursor idle limit", instruction =>
            instruction.IsLdcI4() && instruction.GetLdcI4Value() == hidesAfter);
        choice.Before(limit, Jumps.RunNewCode, new[]
        {
            Instruction.Create(OpCodes.Call, hooks.Method(Host, "CursorIdleTime")),
        });
    }

    // Maintenance is neki's last tab, so ours goes right after it.
    private static void AddOptionsTab(Weaver weaver, OptionsParts options, RenderHooks hooks)
    {
        WovenMethod build = weaver.Into(options.Build);
        Instruction maintenanceAdded = build.Code
            .SkipWhile(instruction => instruction.Operand as string != OptionsParts.LastMaintenanceButton)
            .FirstMatch(instruction => instruction.Operand == options.AddItem);
        build.After(maintenanceAdded, Jumps.SkipNewCode, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, hooks.Method(Host, "AddOptionsTab")),
        });
    }
}
