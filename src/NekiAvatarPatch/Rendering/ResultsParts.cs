using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Rendering;

public sealed class ResultsParts
{
    private const string RetryAnchor = "ranking-retry";
    private const string ButtonAnchor = "▼ Online Ranking ▼";
    private const string ModsMethod = "ShowMods";
    private const string WatchAnchor = "pause-replay";
    private const string DownloadAnchor = "Downloading replay data...";
    private const string FrameFormat = "{0}|{1}|{2}|{3},";
    private const string CompressMethod = "Compress";
    private const string NoticeType = "System.String";

    public required MethodDef Buttons { get; init; }
    public required MethodDef Mods { get; init; }
    public required FieldDef Layer { get; init; }
    public required FieldDef Score { get; init; }
    public required MethodDef SkinButton { get; init; }
    public required FieldDef WatchButton { get; init; }
    public required MethodDef WhenDownloaded { get; init; }
    public required MethodDef Download { get; init; }
    public required FieldDef ReplayData { get; init; }
    public required FieldDef ReplayFrames { get; init; }
    public required MethodDef FramesText { get; init; }
    public required MethodDef Compress { get; init; }
    public required MethodDef WriteReplay { get; init; }
    public required MethodDef Notice { get; init; }

    public static ResultsParts Find(ModuleDefMD module, TypeDef score)
    {
        MethodDef buttons = ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(module)
                .Where(method => ModuleSearch.LoadsString(method, RetryAnchor)),
            "results buttons");
        IList<Instruction> body = buttons.Body.Instructions;
        List<MethodDef> download = CalledIn(ModuleSearch.Single(
            buttons.DeclaringType.Methods.Where(method => method.HasBody
                && ModuleSearch.LoadsString(method, DownloadAnchor)),
            "replay download"));
        List<MethodDef> onScore = download.Where(called => called.DeclaringType == score).ToList();
        const int stepsToDownload = 2;
        if (onScore.Count != stepsToDownload)
        {
            throw new PatchException("The replay download has an unknown shape.");
        }
        MethodDef framesText = ModuleSearch.Single(
            score.Methods.Where(method => method.HasBody
                && ModuleSearch.LoadsString(method, FrameFormat)),
            "replay frames text");
        return new ResultsParts
        {
            Buttons = buttons,
            Mods = buttons.DeclaringType.Methods.Only(method => method.Name == ModsMethod),
            Layer = FindLayer(body, buttons.DeclaringType),
            Score = ModuleSearch.Single(
                buttons.DeclaringType.Fields.Where(field => !field.IsStatic
                    && field.FieldType.FullName == score.FullName),
                "results score"),
            SkinButton = body
                .SkipWhile(instruction => instruction.Operand as string != ButtonAnchor)
                .Where(instruction => instruction.OpCode == OpCodes.Newobj)
                .Select(instruction => instruction.Operand).OfType<MethodDef>()
                .Only(made => made.MethodSig.Params[0].ElementType == ElementType.String),
            WatchButton = body
                .SkipWhile(instruction => instruction.Operand as string != WatchAnchor)
                .Where(instruction => instruction.OpCode == OpCodes.Stfld)
                .Select(instruction => instruction.Operand).OfType<FieldDef>()
                .FirstMatch(field => field.DeclaringType == buttons.DeclaringType),
            WhenDownloaded = onScore[0],
            Download = onScore[1],
            ReplayData = ModuleSearch.Single(
                score.Fields.Where(field => !field.IsStatic
                    && field.FieldType.FullName == "System.Byte[]"),
                "replay data"),
            ReplayFrames = framesText.Body.Instructions
                .Where(instruction => instruction.OpCode == OpCodes.Ldfld)
                .Select(instruction => instruction.Operand).OfType<FieldDef>()
                .FirstMatch(field => field.DeclaringType == score),
            FramesText = framesText,
            Compress = FindCompress(module, framesText),
            WriteReplay = score.Methods.Only(method => method.Name == "WriteTo"),
            Notice = download.Only(called => called.IsStatic
                && called.MethodSig.Params.Count > 0
                && called.MethodSig.Params[0].FullName == NoticeType),
        };
    }

    private static MethodDef FindCompress(ModuleDefMD module, MethodDef framesText)
    {
        MethodDef save = ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(module)
                .Where(method => CalledIn(method).Contains(framesText)),
            "replay save");
        return ModuleSearch.Single(
            CalledIn(save).Where(called => called.Name == CompressMethod),
            "replay compression");
    }

    private static List<MethodDef> CalledIn(MethodDef method)
    {
        return method.Body.Instructions
            .Select(instruction => instruction.Operand).OfType<MethodDef>().ToList();
    }

    // The map's title is added first, to the same layer as the retry button.
    private static FieldDef FindLayer(IList<Instruction> body, TypeDef screen)
    {
        IEnumerable<FieldDef> read = body
            .Where(instruction => instruction.OpCode == OpCodes.Ldfld)
            .Select(instruction => instruction.Operand).OfType<FieldDef>()
            .Where(field => field.DeclaringType == screen);
        FieldDef first = ModuleSearch.FirstOf(read, "results layer");
        return first.FieldType.ToTypeDefOrRef().ResolveTypeDefThrow()
            .Methods.Any(method => method.Name == "Remove")
            ? first
            : throw new PatchException("The results layer was not found.");
    }
}
