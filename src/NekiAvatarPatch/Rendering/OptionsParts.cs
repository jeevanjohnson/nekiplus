using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Rendering;

public sealed class OptionsParts
{
    private const string LastMaintenanceButton = "Migrate collections to stable";
    private const string CheckboxAnchor = "Check for beatmap updates";
    private const string LabelAnchor = "Internet is turned off in the launcher.";
    private const string DropdownAnchor = "Frame rate outside gameplay";
    private const string TextBoxAnchor = "Client ID";
    private const int SpriteParameters = 5;

    public required TypeDef Button { get; init; }
    public required TypeDef Checkbox { get; init; }
    public required TypeDef Label { get; init; }
    public required TypeDef Dropdown { get; init; }
    public required TypeDef Row { get; init; }
    public required TypeDef TextBox { get; init; }
    public required TypeDef Section { get; init; }
    public required TypeDef Item { get; init; }
    public required MethodDef Size { get; init; }
    public required MethodDef SetSize { get; init; }
    public required FieldDef Sprites { get; init; }
    public required MethodDef AddSprite { get; init; }
    public required MethodDef Sprite { get; init; }
    public required FieldDef WhitePixel { get; init; }
    public required FieldDef SpriteScale { get; init; }
    public required FieldDef SpriteStretch { get; init; }
    public required FieldDef SpriteColour { get; init; }

    public static OptionsParts Find(ModuleDefMD module, TypeDef colour)
    {
        MethodDef build = Loading(module, LastMaintenanceButton);
        TypeDef dropdown = MadeWith(build, DropdownAnchor);
        TypeSig rows = dropdown.Methods
            .FirstMatch(method => method.IsInstanceConstructor).MethodSig.Params[1];
        MethodDef sectionSetup = FindSectionSetup(build);
        TypeDef section = sectionSetup.DeclaringType;
        TypeDef item = section.BaseType.ResolveTypeDefThrow();
        IList<Instruction> body = sectionSetup.Body.Instructions;
        int made = IndexOf(body, instruction => instruction.OpCode == OpCodes.Newobj
            && ((IMethod)instruction.Operand).MethodSig.Params.Count == SpriteParameters);
        MethodDef sprite = ((IMethod)body[made].Operand).ResolveMethodDefThrow();
        string vector = sprite.MethodSig.Params[SpriteParameters - 1].FullName;
        List<FieldDef> set = body.Skip(made)
            .Where(instruction => instruction.OpCode == OpCodes.Stfld)
            .Select(instruction => (FieldDef)instruction.Operand)
            .ToList();
        int spritesRead = IndexOf(body, instruction => instruction.OpCode == OpCodes.Ldfld
            && ((FieldDef)instruction.Operand).DeclaringType == item);

        return new OptionsParts
        {
            Button = MadeWith(build, LastMaintenanceButton),
            Checkbox = MadeWith(build, CheckboxAnchor),
            Label = MadeWith(build, LabelAnchor),
            Dropdown = dropdown,
            Row = ((GenericInstSig)rows).GenericArguments[0].ToTypeDefOrRef().ResolveTypeDefThrow(),
            TextBox = MadeWith(Loading(module, TextBoxAnchor), TextBoxAnchor),
            Section = section,
            Item = item,
            Size = ModuleSearch.Single(
                item.Methods.Where(method => method.MethodSig.Params.Count == 0
                    && method.ReturnType.FullName == vector),
                "option size"),
            SetSize = ModuleSearch.Single(
                item.Methods.Where(method => method.MethodSig.Params.Count == 1
                    && method.MethodSig.Params[0].FullName == vector),
                "option size setter"),
            Sprites = (FieldDef)body[spritesRead].Operand,
            AddSprite = ModuleSearch.FirstOf(
                body.Skip(spritesRead).Select(instruction => instruction.Operand).OfType<MethodDef>(),
                "option sprite add"),
            Sprite = sprite,
            WhitePixel = body.Take(made)
                .Where(instruction => instruction.OpCode == OpCodes.Ldsfld)
                .Select(instruction => (FieldDef)instruction.Operand)
                .Last(field => field.FieldType.FullName == sprite.MethodSig.Params[0].FullName),
            SpriteScale = set.Only(field => field.FieldType.ElementType == ElementType.R4),
            SpriteStretch = set.Only(field => field.FieldType.FullName == vector),
            SpriteColour = set.Only(field => field.FieldType.FullName == colour.FullName),
        };
    }

    private static MethodDef FindSectionSetup(MethodDef build)
    {
        IList<Instruction> body = build.Body.Instructions;
        int lastButton = IndexOfText(body, LastMaintenanceButton);
        TypeDef section = body.Take(lastButton).Reverse()
            .Where(instruction => instruction.OpCode == OpCodes.Newobj)
            .Select(instruction => (IMethod)instruction.Operand)
            .FirstMatch(method => method.MethodSig.Params.Count == 2
                && method.MethodSig.Params[1] is GenericInstSig)
            .DeclaringType.ResolveTypeDefThrow();
        return ModuleSearch.Single(
            section.Methods.Where(method => method.IsInstanceConstructor
                && method.MethodSig.Params.Count == 2
                && method.MethodSig.Params[0].ElementType == ElementType.String),
            "section setup");
    }

    private static TypeDef MadeWith(MethodDef method, string text)
    {
        return method.Body.Instructions
            .Skip(IndexOfText(method.Body.Instructions, text))
            .Where(instruction => instruction.OpCode == OpCodes.Newobj)
            .Select(instruction => (IMethod)instruction.Operand)
            .FirstMatch(made => made.MethodSig.Params.Count > 0
                && made.MethodSig.Params[0].ElementType == ElementType.String)
            .DeclaringType.ResolveTypeDefThrow();
    }

    private static MethodDef Loading(ModuleDefMD module, string text)
    {
        return ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(module)
                .Where(method => ModuleSearch.LoadsString(method, text)),
            $"method with '{text}'");
    }

    private static int IndexOfText(IList<Instruction> body, string text)
    {
        return IndexOf(body, instruction => instruction.OpCode == OpCodes.Ldstr
            && (string)instruction.Operand == text);
    }

    private static int IndexOf(IList<Instruction> body, Func<Instruction, bool> wanted)
    {
        return Enumerable.Range(0, body.Count).FirstMatch(index => wanted(body[index]));
    }
}
