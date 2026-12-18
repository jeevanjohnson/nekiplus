using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// Adds a "nekiplus settings" section under the Maintenance tab's General section.
public static class OptionsPatch
{
    public const string SectionTitle = "nekiplus settings";
    public const string ShowScoreLabel = "Show score on pp leaderboards and in-game";
    public const string ShowScoreHint =
        "Off: pp leaderboards show the pp where the score would be, and the in-game leaderboard ranks by live pp.";
    public const string SectionMethodName = "NekiPlusAddSettingsSection";

    private const string LastMaintenanceButton = "Migrate collections to stable";
    private const string KnownCheckboxLabel = "Check for beatmap updates";

    public static void Apply(ModuleDefMD module, RuntimeCalls runtime, NekiSetting showScore)
    {
        MethodDef build = ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(module)
                .Where(method => ModuleSearch.LoadsString(method, LastMaintenanceButton)),
            "options build");
        IList<Instruction> body = build.Body.Instructions;
        int lastButton = IndexOfString(body, LastMaintenanceButton);
        int[] setChildren = Enumerable.Range(lastButton, body.Count - lastButton)
            .Where(index => body[index].Operand is IMethod method && method.Name == "SetChildren")
            .Take(2)
            .ToArray();
        if (setChildren.Length != 2)
        {
            throw new PatchException("The Maintenance tab's sections were not found.");
        }
        IMethod setChildrenMethod = (IMethod)body[setChildren[1]].Operand;
        IMethod checkbox = (IMethod)body[IndexOfString(body, KnownCheckboxLabel) + 4].Operand;
        IMethod section = FindSectionConstructor(body, lastButton);

        MethodDef addSection = AddSectionMethod(module, runtime, build.DeclaringType, setChildrenMethod, section, checkbox, showScore);
        body.Insert(setChildren[1], Instruction.Create(OpCodes.Call, addSection));
        build.Body.SimplifyBranches();
        build.Body.OptimizeBranches();
    }

    private static int IndexOfString(IList<Instruction> body, string text)
    {
        return Enumerable.Range(0, body.Count)
            .First(index => body[index].OpCode == OpCodes.Ldstr && (string)body[index].Operand == text);
    }

    private static IMethod FindSectionConstructor(IList<Instruction> body, int lastButton)
    {
        IMethod localized = Enumerable.Range(0, lastButton)
            .Reverse()
            .Select(index => body[index])
            .Where(instruction => instruction.OpCode == OpCodes.Newobj)
            .Select(instruction => (IMethod)instruction.Operand)
            .First(method => method.MethodSig.Params.Count == 2
                && method.MethodSig.Params[1] is GenericInstSig);
        TypeDef sectionType = localized.DeclaringType.ResolveTypeDefThrow();
        return ModuleSearch.Single(
            sectionType.Methods.Where(method => method.IsConstructor
                && method.MethodSig.Params.Count == 2
                && method.MethodSig.Params[0].ElementType == ElementType.String),
            "section constructor");
    }

    private static MethodDef AddSectionMethod(
        ModuleDefMD module,
        RuntimeCalls runtime,
        TypeDef options,
        IMethod setChildren,
        IMethod section,
        IMethod checkbox,
        NekiSetting showScore)
    {
        TypeSig item = ((GenericInstSig)setChildren.MethodSig.Params[0]).GenericArguments[0];
        TypeSig items = setChildren.MethodSig.Params[0];
        MethodSig signature = MethodSig.CreateStatic(items, items);
        MethodDef add = new MethodDefUser(SectionMethodName, signature,
            MethodAttributes.Private | MethodAttributes.Static | MethodAttributes.HideBySig)
        {
            Body = new CilBody { InitLocals = true },
        };
        add.ParamDefs.Add(new ParamDefUser("sections", 1));
        Local created = new Local(section.DeclaringType.ToTypeSig());
        add.Body.Variables.Add(created);
        IMethod withLast = new MethodSpecUser(
            (IMethodDefOrRef)runtime.SectionsWithLast,
            new GenericInstMethodSig(item));

        Instruction[] instructions =
        {
            Instruction.Create(OpCodes.Ldstr, SectionTitle),
            Instruction.Create(OpCodes.Ldnull),
            Instruction.Create(OpCodes.Newobj, section),
            Instruction.Create(OpCodes.Stloc, created),
            Instruction.Create(OpCodes.Ldloc, created),
            Instruction.Create(OpCodes.Ldc_I4_1),
            Instruction.Create(OpCodes.Newarr, item.ToTypeDefOrRef()),
            Instruction.Create(OpCodes.Dup),
            Instruction.Create(OpCodes.Ldc_I4_0),
            Instruction.Create(OpCodes.Ldstr, ShowScoreLabel),
            Instruction.Create(OpCodes.Ldstr, ShowScoreHint),
            Instruction.Create(OpCodes.Ldsfld, showScore.Field),
            Instruction.Create(OpCodes.Ldnull),
            Instruction.Create(OpCodes.Newobj, checkbox),
            Instruction.Create(OpCodes.Stelem_Ref),
            Instruction.Create(OpCodes.Callvirt, setChildren),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldloc, created),
            Instruction.Create(OpCodes.Call, withLast),
            Instruction.Create(OpCodes.Ret),
        };
        foreach (Instruction instruction in instructions)
        {
            add.Body.Instructions.Add(instruction);
        }
        options.Methods.Add(add);
        return add;
    }
}
