using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// Two buttons in the score dialog that open the score's and the player's osu! page.
public static class ScoreLinksPatch
{
    public const string ShowProblemName = "NekiPlusShowLinkProblem";

    private const string ProblemColour = "get_OrangeRed";
    private const int ProblemMs = 5000;

    public static void Apply(ModuleDefMD module, ModuleDefMD runtime, TypeDef score)
    {
        ScoreDialogParts dialog = ScoreDialogParts.Find(module, score);
        IMethod showNotice = LaunchNoticePatch.FindShowNotice(module);
        MethodDef showProblem = AddShowProblem(module, dialog.Build.DeclaringType, showNotice);

        List<Instruction> buttons = new List<Instruction>();
        foreach (LinkButton button in new[]
        {
            new LinkButton("View score", "get_CornflowerBlue", "OfScore"),
            new LinkButton("View profile", "get_MediumPurple", "OfPlayer"),
        })
        {
            IMethod page = GameRuntime.Method(module, runtime, "ScorePages", button.Page);
            IMethod colour = LaunchNoticePatch.FindColorGetter(showNotice, button.Colour);
            IEnumerable<Instruction> action = NewAction(module, runtime, page, showProblem);
            buttons.AddRange(BuildButton(dialog, button.Text, colour, page, action));
        }
        RankingDropdownPatch.InsertBeforeTarget(
            dialog.Build.Body.Instructions, dialog.CloseButtonStart, buttons);
        RankingsPatch.FixBranchSizes(dialog.Build.DeclaringType);
    }

    private static List<Instruction> BuildButton(
        ScoreDialogParts dialog,
        string text,
        IMethod colour,
        IMethod page,
        IEnumerable<Instruction> action)
    {
        Instruction end = Instruction.Create(OpCodes.Nop);
        List<Instruction> button = new List<Instruction>
        {
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Call, page),
            Instruction.Create(OpCodes.Brfalse, end),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldstr, text),
            Instruction.Create(OpCodes.Call, colour),
        };
        button.AddRange(action);
        button.AddRange(SameOptionsAsNeki());
        button.Add(Instruction.Create(OpCodes.Call, dialog.AddButton));
        button.Add(Instruction.Create(OpCodes.Pop));
        button.Add(end);
        return button;
    }

    // neki's own buttons close the dialog, are not half as wide, and start at the left.
    private static IEnumerable<Instruction> SameOptionsAsNeki()
    {
        return new[]
        {
            Instruction.Create(OpCodes.Ldc_I4_1),
            Instruction.Create(OpCodes.Ldc_I4_0),
            Instruction.Create(OpCodes.Ldc_I4_1),
        };
    }

    private static IEnumerable<Instruction> NewAction(
        ModuleDefMD module, ModuleDefMD runtime, IMethod page, MethodDef showProblem)
    {
        IMethod whenPressed = GameRuntime.Method(module, runtime, "PageLink", "WhenPressed");
        ITypeDefOrRef textAction = whenPressed.MethodSig.Params[1].ToTypeDefOrRef();
        MethodSig constructor = MethodSig.CreateInstance(
            module.CorLibTypes.Void, module.CorLibTypes.Object, module.CorLibTypes.IntPtr);
        return new[]
        {
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Call, page),
            Instruction.Create(OpCodes.Ldnull),
            Instruction.Create(OpCodes.Ldftn, showProblem),
            Instruction.Create(OpCodes.Newobj, new MemberRefUser(module, ".ctor", constructor, textAction)),
            Instruction.Create(OpCodes.Call, whenPressed),
        };
    }

    private static MethodDef AddShowProblem(ModuleDefMD module, TypeDef home, IMethod showNotice)
    {
        MethodSig signature = MethodSig.CreateStatic(module.CorLibTypes.Void, module.CorLibTypes.String);
        MethodAttributes attributes = MethodAttributes.Private | MethodAttributes.Static
            | MethodAttributes.HideBySig;
        MethodDef show = new MethodDefUser(ShowProblemName, signature, attributes) { Body = new CilBody() };
        foreach (Instruction instruction in new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, LaunchNoticePatch.FindColorGetter(showNotice, ProblemColour)),
            Instruction.Create(OpCodes.Ldc_I4, ProblemMs),
            Instruction.Create(OpCodes.Ldnull),
            Instruction.Create(OpCodes.Call, showNotice),
            Instruction.Create(OpCodes.Ret),
        })
        {
            show.Body.Instructions.Add(instruction);
        }
        home.Methods.Add(show);
        return show;
    }

    private sealed record LinkButton(string Text, string Colour, string Page);
}
