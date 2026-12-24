using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Rendering;

// The place where neki tells the player's card what a click does, and the
// windows about profiles that it leads to.
public sealed class ProfileCardParts
{
    private const string MultiplayerCheck = "get_InMultiplayer";
    private const int WindowCount = 4;

    public required MethodDef Setup { get; init; }
    public required Instruction ClickChoice { get; init; }
    public required MethodDef OpenLocalProfile { get; init; }
    public required MethodDef IsInMultiplayer { get; init; }
    public required IReadOnlyList<TypeDef> Windows { get; init; }

    public static ProfileCardParts Find(TypeDef game, FieldDef playerCard)
    {
        (MethodDef Setup, Instruction Choice) click = ModuleSearch.Single(
            game.Methods.Where(method => Uses(method, playerCard))
                .SelectMany(method => method.Body.Instructions
                    .Where(IsClickChoice)
                    .Select(choice => (method, choice))),
            "profile card click");
        MethodDef open = (MethodDef)click.Choice.Operand;
        return new ProfileCardParts
        {
            Setup = click.Setup,
            ClickChoice = click.Choice,
            OpenLocalProfile = open,
            IsInMultiplayer = (MethodDef)open.Body.Instructions[0].Operand,
            Windows = FindWindows(game, open),
        };
    }

    // The hotkeys that open these windows also close the ones that are open.
    private static IReadOnlyList<TypeDef> FindWindows(TypeDef game, MethodDef open)
    {
        MethodDef hotkey = ModuleSearch.Single(
            game.Methods.Where(method => method.HasBody
                && method.ReturnType.ElementType == ElementType.Boolean
                && method.Body.Instructions.Any(instruction => instruction.Operand == open)),
            "profile hotkey");
        List<TypeDef> windows = hotkey.Body.Instructions
            .Where(instruction => instruction.OpCode == OpCodes.Isinst)
            .Select(instruction => instruction.Operand)
            .OfType<TypeDef>()
            .Distinct()
            .ToList();
        return windows.Count == WindowCount
            ? windows
            : throw new PatchException("The profile windows have an unknown shape.");
    }

    private static bool Uses(MethodDef method, FieldDef field)
    {
        return method.HasBody
            && method.Body.Instructions.Any(instruction => instruction.Operand == field);
    }

    // The card does nothing in multiplayer, so its click asks for that first.
    private static bool IsClickChoice(Instruction instruction)
    {
        return instruction.OpCode == OpCodes.Ldftn
            && instruction.Operand is MethodDef { IsStatic: true, HasBody: true } click
            && click.MethodSig.Params.Count == 2
            && click.Body.Instructions[0].Operand is MethodDef check
            && check.Name == MultiplayerCheck;
    }
}
