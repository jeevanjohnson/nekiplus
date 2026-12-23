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
    private const string UsualSpeed = "Background";
    private const string UsualTab = "video";
    private const string UsualName = "{player} - {artist} - {title} [{diff}] ({mods})";
    private const string ScoreDialogAnchor = "Use these mods";

    public static void Apply(
        ModuleDefMD module, RenderParts parts, ClientParts client,
        ResultsParts results, RenderHooks hooks)
    {
        AddSettings(module);
        DrawOverGame(parts, hooks);
        TakeInput(client, hooks);
        AddScoreButton(client, hooks);
        AddResultsButton(results, hooks);
        AskBeforeExit(client, hooks);
        KeepMusicOff(client, hooks);
        ShowWindowsCursor(client, hooks);
        AddOptions(module, hooks);
        hooks.Skip(client.ImportFiles);
    }

    private static void AddSettings(ModuleDefMD module)
    {
        NekiSetting.AddText(module, SpeedKey, UsualSpeed);
        NekiSetting.AddText(module, NameKey, UsualName);
        NekiSetting.AddText(module, FolderKey, string.Empty);
        NekiSetting.AddText(module, TabKey, UsualTab);
        NekiSetting.AddText(module, VolumeKey, string.Empty);
        NekiSetting.Add(module, PauseKey, startsOn: true);
        NekiSetting.Add(module, ResultsKey, startsOn: true);
    }

    // neki draws its cursor right after this place, so the overlay stays under it.
    private static void DrawOverGame(RenderParts parts, RenderHooks hooks)
    {
        IList<Instruction> body = parts.Draw.Body.Instructions;
        Instruction cursorCheck = body
            .SkipWhile(instruction => instruction.Operand is not IMethod { Name.String: "DrawDialog" })
            .First(instruction => instruction.OpCode == OpCodes.Brtrue
                || instruction.OpCode == OpCodes.Brtrue_S);
        RankingDropdownPatch.InsertBeforeTarget(body, cursorCheck, new[]
        {
            Instruction.Create(OpCodes.Call, hooks.Method(Host, "Draw")),
        });
    }

    private static void TakeInput(ClientParts client, RenderHooks hooks)
    {
        hooks.PassReturnThrough(client.MouseInWindow, Host, "MouseInWindow");
        IList<Instruction> body = client.KeyReader.Body.Instructions;
        int call = body.IndexOf(body.Single(instruction =>
            instruction.Operand is IMethod called && called.Name == "GetKeyboardState"));
        Instruction keys = body[call - 1];
        Instruction after = body[call + 1];
        if (!keys.IsLdloc() || after.OpCode != OpCodes.Pop)
        {
            throw new PatchException("The keyboard read has an unknown shape.");
        }
        RankingDropdownPatch.InsertAfter(body, after, new[]
        {
            new Instruction(keys.OpCode, keys.Operand),
            Instruction.Create(OpCodes.Call, hooks.Method(Host, "FilterKeys")),
        });
    }

    // neki only adds its delete and export buttons to scores on this PC, so
    // this one goes after them, where online scores pass too.
    private static void AddScoreButton(ClientParts client, RenderHooks hooks)
    {
        IList<Instruction> body = client.ScoreDialog.Body.Instructions;
        Instruction text = body.Single(instruction =>
            instruction.Operand as string == ScoreDialogAnchor);
        Instruction nextButton = body[body.IndexOf(text) - 1];
        if (nextButton.OpCode != OpCodes.Ldarg_0)
        {
            throw new PatchException("The score dialog's buttons have an unknown shape.");
        }
        RankingDropdownPatch.InsertBeforeTarget(body, nextButton, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Call, hooks.Method(Host, "AddScoreButton")),
        });
    }

    private static void AddResultsButton(ResultsParts results, RenderHooks hooks)
    {
        IList<Instruction> body = results.Buttons.Body.Instructions;
        RankingDropdownPatch.InsertBeforeTarget(body, body[body.Count - 1], new[]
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
        IList<Instruction> body = client.CursorChoice.Body.Instructions;
        List<FieldDef> fields = body
            .Where(instruction => instruction.OpCode == OpCodes.Stsfld)
            .Select(instruction => (FieldDef)instruction.Operand)
            .Where(field => field.DeclaringType == client.CursorChoice.DeclaringType)
            .Distinct()
            .ToList();
        if (fields.Count != choices)
        {
            throw new PatchException("The cursor choice has an unknown shape.");
        }
        hooks.PassStoredThrough(body, fields[0], Host, "GameCursor");
        hooks.PassStoredThrough(body, fields[1], Host, "WindowsCursor");
    }

    private static void AddOptions(ModuleDefMD module, RenderHooks hooks)
    {
        MethodDef build = ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(module).Where(method =>
                method.Name != OptionsPatch.SectionMethodName
                && RenderParts.Calls(method, null, OptionsPatch.SectionMethodName)),
            "options build");
        IList<Instruction> body = build.Body.Instructions;
        Instruction addSection = body.Single(instruction =>
            instruction.Operand is IMethod called && called.Name == OptionsPatch.SectionMethodName);
        TypeSig item = ((GenericInstSig)((IMethod)addSection.Operand)
            .MethodSig.Params[0]).GenericArguments[0];
        IMethod withSection = new MethodSpecUser(
            (IMethodDefOrRef)hooks.Method(Host, "WithSection"), new GenericInstMethodSig(item));
        RankingDropdownPatch.InsertAfter(body, addSection, new[]
        {
            Instruction.Create(OpCodes.Call, withSection),
        });
    }
}
