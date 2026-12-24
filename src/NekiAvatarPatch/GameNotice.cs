using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// neki's own short messages, like the one after a screenshot.
public static class GameNotice
{
    private const string ScreenshotNotice = "Saved screenshot to ";

    public static IMethod FindShow(ModuleDefMD module)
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
            .Where(IsShowShape);
        return calls.FirstOrDefault()
            ?? throw new PatchException("The notification method was not found.");
    }

    public static IMethod FindColour(IMethod show, string name)
    {
        TypeDef colour = show.MethodSig.Params[1].ToTypeDefOrRef().ResolveTypeDefThrow();
        IEnumerable<MethodDef> getters = colour.Methods
            .Where(method => method.IsStatic && method.Name == name)
            .Where(method => method.MethodSig.Params.Count == 0);
        return ModuleSearch.Single(getters, "notification color");
    }

    private static bool IsLoadOf(Instruction instruction, string text)
    {
        return instruction.OpCode == OpCodes.Ldstr && (string)instruction.Operand == text;
    }

    private static bool IsShowShape(IMethod method)
    {
        IList<TypeSig> parameters = method.MethodSig.Params;
        return !method.MethodSig.HasThis
            && method.MethodSig.RetType.ElementType == ElementType.Void
            && parameters.Count == 4
            && parameters[0].ElementType == ElementType.String
            && parameters[1].IsValueType
            && parameters[2].ElementType == ElementType.I4;
    }
}
