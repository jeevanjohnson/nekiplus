using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Rendering;

public sealed class ClientParts
{
    private const string SettingsAnchor = "ProfileStatusRanked";
    private const string SettingsList =
        "System.Collections.Generic.Dictionary`2<System.String,System.Object>";
    private const string ScoreDialogAnchor = "Use these mods";
    private const string ExitAnchor = "Are you sure you want to exit neki?";
    private const string ImportAnchor = "neki.profile";
    private const string PictureAddress = "https://a.ppy.sh/{0}";
    private const int DialogButtonParameters = 6;
    private const double AlmostOver = 0.98f;

    public required FieldDef Settings { get; init; }
    public required MethodDef CurrentMap { get; init; }
    public required MethodDef MapPath { get; init; }
    public required MethodDef ScoreReplay { get; init; }
    public required MethodDef ScoreHasReplay { get; init; }
    public required MethodDef ScoreDialog { get; init; }
    public required TypeDef Score { get; init; }
    public required TypeDef Dialog { get; init; }
    public required MethodDef DialogButton { get; init; }
    public required MethodDef OpenDialog { get; init; }
    public required TypeDef Colour { get; init; }
    public required MethodDef SetMode { get; init; }
    public required MethodDef ExitQuestion { get; init; }
    public required MethodDef DataFile { get; init; }
    public required MethodDef ImportFiles { get; init; }
    public required MethodDef MouseInWindow { get; init; }
    public required MethodDef CursorPlace { get; init; }
    public required MethodDef KeyReader { get; init; }
    public required MethodDef PlayMapSong { get; init; }
    public required MethodDef CursorChoice { get; init; }
    public required MethodDef ProfilePicture { get; init; }

    public static ClientParts Find(ModuleDefMD module, RenderParts parts)
    {
        MethodDef settingsSetup = Loading(module, SettingsAnchor);
        MethodDef scoreDialog = Loading(module, ScoreDialogAnchor);
        TypeDef score = scoreDialog.MethodSig.Params[0].ToTypeDefOrRef().ResolveTypeDefThrow();
        TypeDef dialog = scoreDialog.DeclaringType.BaseType.ResolveTypeDefThrow();
        MethodDef dialogButton = ModuleSearch.Single(
            dialog.Methods.Where(method => method.MethodSig.Params.Count == DialogButtonParameters),
            "dialog button");
        MethodDef currentMap = FindCurrentMap(scoreDialog.DeclaringType);
        TypeDef paths = ModuleSearch.Single(
            module.GetTypes().Where(type =>
                type.Properties.Any(property => property.Name == "HasOwnDataDirectory")),
            "file paths");
        MethodDef mouseInWindow = ModuleSearch.Single(
            parts.MouseReader.DeclaringType.Methods.Where(method => method.HasBody
                && method.IsStatic
                && method.MethodSig.Params.Count == 0
                && method.ReturnType.ElementType == ElementType.Boolean
                && RenderParts.Calls(method, null, "Contains")),
            "mouse inside window");

        return new ClientParts
        {
            Settings = ModuleSearch.Single(
                settingsSetup.DeclaringType.Fields.Where(field => field.IsStatic
                    && field.FieldType.FullName == SettingsList),
                "settings list"),
            CurrentMap = currentMap,
            MapPath = ModuleSearch.Single(
                TextGetters(currentMap.ReturnType.ToTypeDefOrRef().ResolveTypeDefThrow())
                    .Where(method => CountCalls(method, "Combine") == 2),
                "map path"),
            ScoreReplay = ModuleSearch.Single(
                TextGetters(score).Where(method =>
                    RenderParts.Calls(method, null, "get_ReplayFileName")
                    && !RenderParts.Calls(method, null, "Replace")
                    && !RenderParts.Calls(method, null, "Combine")),
                "score replay path"),
            ScoreHasReplay = ModuleSearch.Single(
                score.Methods.Where(method =>
                    method.ReturnType.ElementType == ElementType.Boolean
                    && method.MethodSig.Params.Count == 0
                    && RenderParts.Calls(method, null, "get_ReplayFileName")),
                "score replay check"),
            ScoreDialog = scoreDialog,
            Score = score,
            Dialog = dialog,
            DialogButton = dialogButton,
            OpenDialog = ModuleSearch.Single(
                parts.Game.Methods.Where(method => method.IsStatic && !method.IsPrivate
                    && method.ReturnType.ElementType == ElementType.Void
                    && method.MethodSig.Params.Count == 1
                    && method.MethodSig.Params[0].FullName == dialog.FullName),
                "dialog open"),
            Colour = dialogButton.MethodSig.Params[1].ToTypeDefOrRef().ResolveTypeDefThrow(),
            SetMode = ModuleSearch.Single(
                parts.Game.Methods.Where(method => method.IsStatic
                    && method.ReturnType.ElementType == ElementType.Void
                    && method.MethodSig.Params.Count == 2
                    && method.MethodSig.Params[0].FullName == parts.Mode.FieldType.FullName
                    && method.MethodSig.Params[1].ElementType == ElementType.Boolean),
                "mode change"),
            ExitQuestion = Loading(module, ExitAnchor),
            DataFile = ModuleSearch.Single(
                paths.Methods.Where(method => method.IsPublic
                    && RenderParts.Calls(method, null, "get_BaseDirectory")),
                "data file path"),
            ImportFiles = ModuleSearch.Single(
                paths.Methods.Where(method => method.HasBody
                    && method.ReturnType.ElementType == ElementType.Void
                    && ModuleSearch.LoadsString(method, ImportAnchor)),
                "file import"),
            MouseInWindow = mouseInWindow,
            CursorPlace = mouseInWindow.Body.Instructions
                .Select(instruction => instruction.Operand)
                .OfType<MethodDef>()
                .Only(method => method.DeclaringType == mouseInWindow.DeclaringType),
            KeyReader = ModuleSearch.Single(
                ModuleSearch.MethodsWithBodies(module)
                    .Where(method => RenderParts.Calls(method, null, "GetKeyboardState")),
                "key reader"),
            PlayMapSong = ModuleSearch.Single(
                ModuleSearch.MethodsWithBodies(module).Where(IsPlayMapSong),
                "map song start"),
            CursorChoice = ModuleSearch.Single(
                mouseInWindow.DeclaringType.Methods.Where(method => method.HasBody
                    && method.MethodSig.Params.Count == 0
                    && RenderParts.Calls(method, RenderParts.MouseCursor, "Show")
                    && RenderParts.Calls(method, RenderParts.MouseCursor, "Hide")),
                "cursor choice"),
            ProfilePicture = ModuleSearch.Single(
                ModuleSearch.MethodsWithBodies(module).Where(method => method.IsStatic
                    && method.ReturnType.FullName == "System.Byte[]"
                    && method.MethodSig.Params.Count == 1
                    && method.MethodSig.Params[0].ElementType == ElementType.I8
                    && ModuleSearch.LoadsString(method, PictureAddress)),
                "profile picture download"),
        };
    }

    private static bool IsPlayMapSong(MethodDef method)
    {
        return method.IsStatic
            && method.ReturnType.ElementType == ElementType.Boolean
            && method.Body.Instructions.Any(instruction =>
                instruction.Operand is double number && number == AlmostOver);
    }

    // Deleting a score starts with the map it belongs to, which is the current one.
    private static MethodDef FindCurrentMap(TypeDef scoreDialog)
    {
        MethodDef delete = ModuleSearch.Single(
            scoreDialog.Methods.Where(method => method.HasBody
                && !method.IsConstructor
                && method.MethodSig.Params.Count == 2
                && method.MethodSig.Params[1].FullName == "System.EventArgs"
                && FirstCalled(method) is MethodDef first
                && first.IsStatic
                && first.MethodSig.Params.Count == 0
                && first.ReturnType.ToTypeDefOrRef()?.ResolveTypeDef() is TypeDef made
                && TextGetters(made).Any(getter => CountCalls(getter, "Combine") > 0)),
            "score delete");
        return FirstCalled(delete)!;
    }

    private static MethodDef? FirstCalled(MethodDef method)
    {
        return method.Body.Instructions
            .Select(instruction => instruction.Operand)
            .OfType<MethodDef>()
            .FirstOrDefault();
    }

    private static IEnumerable<MethodDef> TextGetters(TypeDef type)
    {
        return type.Methods.Where(method => method.HasBody
            && !method.IsStatic
            && method.MethodSig.Params.Count == 0
            && method.ReturnType.ElementType == ElementType.String);
    }

    private static int CountCalls(MethodDef method, string name)
    {
        return method.Body.Instructions.Count(instruction =>
            instruction.Operand is IMethod called && called.IsMethod && called.Name == name);
    }

    private static MethodDef Loading(ModuleDefMD module, string text)
    {
        return ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(module)
                .Where(method => ModuleSearch.LoadsString(method, text)),
            $"method with '{text}'");
    }
}
