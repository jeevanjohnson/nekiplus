using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

public static class LaunchNoticePatch
{
    public const string Message = "you've successfully launched nekiplus!";
    public const string MenuOpenSignal = "nekiplus-menu-open";
    public const string ShownFlagName = "NekiPlusLaunchNoticeShown";
    public const int DurationMs = 6000;

    private const string ScreenshotNotice = "Saved screenshot to ";
    private const string MenuSound = "bgm_welcome_circles";
    private const string ColorGetterName = "get_LightSkyBlue";

    public static void Apply(ModuleDefMD module, ModuleDefMD runtime)
    {
        IMethod showNotice = FindShowNotice(module);
        IMethod noticeColor = FindColorGetter(showNotice, ColorGetterName);
        IMethod sendSignal = GameRuntime.Method(module, runtime, "LaunchSignal", "Send");
        MethodDef menuStart = FindMenuStart(module);
        FieldDef shownFlag = AddShownFlag(module, menuStart.DeclaringType);

        IList<Instruction> body = menuStart.Body.Instructions;
        List<Instruction> notice =
            BuildNotice(showNotice, noticeColor, sendSignal, shownFlag, body[0]);
        for (int index = 0; index < notice.Count; index++)
        {
            body.Insert(index, notice[index]);
        }

        menuStart.Body.SimplifyBranches();
        menuStart.Body.OptimizeBranches();
    }

    public static MethodDef FindMenuStart(ModuleDefMD module)
    {
        IEnumerable<MethodDef> candidates = ModuleSearch.MethodsWithBodies(module)
            .Where(method => method.Name == "Initialize")
            .Where(method => ModuleSearch.LoadsString(method, MenuSound));
        return ModuleSearch.Single(candidates, "main menu start");
    }

    public static IMethod FindShowNotice(ModuleDefMD module)
    {
        MethodDef screenshot = ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(module)
                .Where(method => ModuleSearch.LoadsString(method, ScreenshotNotice)),
            "screenshot notice");

        IEnumerable<IMethod> calls = screenshot.Body.Instructions
            .SkipWhile(instruction => !IsLoadOf(instruction, ScreenshotNotice))
            .Where(instruction => instruction.OpCode == OpCodes.Call)
            .Select(instruction => instruction.Operand)
            .OfType<IMethod>()
            .Where(IsShowNoticeShape);
        return calls.FirstOrDefault()
            ?? throw new PatchException("The notification method was not found.");
    }

    private static bool IsLoadOf(Instruction instruction, string text)
    {
        return instruction.OpCode == OpCodes.Ldstr && (string)instruction.Operand == text;
    }

    private static bool IsShowNoticeShape(IMethod method)
    {
        IList<TypeSig> parameters = method.MethodSig.Params;
        return !method.MethodSig.HasThis
            && method.MethodSig.RetType.ElementType == ElementType.Void
            && parameters.Count == 4
            && parameters[0].ElementType == ElementType.String
            && parameters[1].IsValueType
            && parameters[2].ElementType == ElementType.I4;
    }

    public static IMethod FindColorGetter(IMethod showNotice, string name)
    {
        TypeDef colorType = showNotice.MethodSig.Params[1].ToTypeDefOrRef().ResolveTypeDefThrow();
        IEnumerable<MethodDef> getters = colorType.Methods
            .Where(method => method.IsStatic && method.Name == name)
            .Where(method => method.MethodSig.Params.Count == 0);
        return ModuleSearch.Single(getters, "notification color");
    }

    private static FieldDef AddShownFlag(ModuleDefMD module, TypeDef owner)
    {
        FieldAttributes attributes = FieldAttributes.Private | FieldAttributes.Static;
        FieldSig signature = new FieldSig(module.CorLibTypes.Boolean);
        FieldDef flag = new FieldDefUser(ShownFlagName, signature, attributes);
        owner.Fields.Add(flag);
        return flag;
    }

    // The menu starts again every time the player returns to it, so the flag keeps this to one notice per launch.
    private static List<Instruction> BuildNotice(
        IMethod showNotice,
        IMethod noticeColor,
        IMethod sendSignal,
        FieldDef shownFlag,
        Instruction originalStart)
    {
        return new List<Instruction>
        {
            Instruction.Create(OpCodes.Ldsfld, shownFlag),
            Instruction.Create(OpCodes.Brtrue, originalStart),
            Instruction.Create(OpCodes.Ldc_I4_1),
            Instruction.Create(OpCodes.Stsfld, shownFlag),
            Instruction.Create(OpCodes.Ldstr, Message),
            Instruction.Create(OpCodes.Call, noticeColor),
            Instruction.Create(OpCodes.Ldc_I4, DurationMs),
            Instruction.Create(OpCodes.Ldnull),
            Instruction.Create(OpCodes.Call, showNotice),
            Instruction.Create(OpCodes.Ldstr, MenuOpenSignal),
            Instruction.Create(OpCodes.Call, sendSignal),
        };
    }
}
