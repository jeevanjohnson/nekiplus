using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// "Score Management", the dialog a right-click on a leaderboard row opens.
public sealed class ScoreDialogParts
{
    private const string DialogAnchor = "Use these mods";
    private const int ButtonParameterCount = 6;

    public required MethodDef Build { get; init; }
    public required MethodDef AddButton { get; init; }
    public required Instruction CloseButtonStart { get; init; }

    public static ScoreDialogParts Find(ModuleDefMD module, TypeDef score)
    {
        MethodDef build = ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(module)
                .Where(method => method.IsInstanceConstructor)
                .Where(method => ModuleSearch.LoadsString(method, DialogAnchor)),
            "score dialog");
        IList<TypeSig> parameters = build.MethodSig.Params;
        if (parameters.Count != 1 || parameters[0].ToTypeDefOrRef().ResolveTypeDef() != score)
        {
            throw new PatchException("The score dialog has an unknown shape.");
        }
        MethodDef addButton = ModuleSearch.Single(
            build.DeclaringType.BaseType.ResolveTypeDefThrow().Methods
                .Where(method => method.MethodSig.Params.Count == ButtonParameterCount),
            "dialog button");
        return new ScoreDialogParts
        {
            Build = build,
            AddButton = addButton,
            CloseButtonStart = FindCloseButtonStart(build.Body.Instructions, addButton),
        };
    }

    // Close is the last button, and the only one that is given no action.
    private static Instruction FindCloseButtonStart(IList<Instruction> body, MethodDef addButton)
    {
        int added = body.IndexOf(body.Last(instruction => instruction.Operand == addButton));
        int start = added;
        while (start > 0 && body[start].OpCode != OpCodes.Ldarg_0)
        {
            start--;
        }
        bool hasNoAction = body.Skip(start).Take(added - start)
            .Any(instruction => instruction.OpCode == OpCodes.Ldnull);
        return hasNoAction
            ? body[start]
            : throw new PatchException("The score dialog's close button was not found.");
    }
}
