using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Rendering;

// How neki makes a tab in its options, and what a setting in it is made of.
public sealed class OptionsParts
{
    public const string LastMaintenanceButton = "Migrate collections to stable";

    private const string TextBoxAnchor = "Client ID";
    private const string BitmapType = "System.Drawing.Bitmap";
    private const string WordList = "System.Collections.Generic.List`1<System.String>";
    private const int SpriteParameters = 5;

    public required MethodDef Build { get; init; }
    public required MethodDef AddItem { get; init; }
    public required TypeDef Tab { get; init; }
    public required FieldDef TabTitle { get; init; }
    public required TypeDef TextBox { get; init; }
    public required TypeDef Item { get; init; }
    public required FieldDef Words { get; init; }
    public required MethodDef SetSize { get; init; }
    public required FieldDef Sprites { get; init; }
    public required MethodDef AddSprite { get; init; }
    public required MethodDef Sprite { get; init; }
    public required FieldDef SpriteScale { get; init; }
    public required FieldDef SpriteStretch { get; init; }
    public required FieldDef SpriteStays { get; init; }
    public required FieldDef SpriteBox { get; init; }
    public required MethodDef PictureFrom { get; init; }

    public static OptionsParts Find(ModuleDefMD module)
    {
        MethodDef build = Loading(module, LastMaintenanceButton);
        MethodDef sectionSetup = FindSectionSetup(build);
        TypeDef item = sectionSetup.DeclaringType.BaseType.ResolveTypeDefThrow();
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
        TypeDef tab = FindTab(build, item);
        TypeDef picture = sprite.MethodSig.Params[0].ToTypeDefOrRef().ResolveTypeDefThrow();

        return new OptionsParts
        {
            Build = build,
            AddItem = build.DeclaringType.Methods.Only(method => TakesOnly(method, item.FullName)
                && method.HasBody
                && method.Body.Instructions.Any(instruction => instruction.OpCode == OpCodes.Isinst
                    && ((ITypeDefOrRef)instruction.Operand).ResolveTypeDef() == tab)),
            Tab = tab,
            TabTitle = tab.Fields.Only(field => field.FieldType.ElementType == ElementType.String),
            TextBox = MadeWith(Loading(module, TextBoxAnchor), TextBoxAnchor),
            Item = item,
            Words = item.Fields.Only(field => field.FieldType.FullName == WordList),
            SetSize = item.Methods.Only(method => TakesOnly(method, vector)),
            Sprites = (FieldDef)body[spritesRead].Operand,
            AddSprite = ModuleSearch.FirstOf(
                body.Skip(spritesRead).Select(instruction => instruction.Operand).OfType<MethodDef>(),
                "option sprite add"),
            Sprite = sprite,
            SpriteScale = set.Only(field => field.FieldType.ElementType == ElementType.R4),
            SpriteStretch = set.Only(field => field.FieldType.FullName == vector),
            SpriteStays = set.Only(field => field.FieldType.ElementType == ElementType.Boolean
                && field.DeclaringType != sprite.DeclaringType),
            SpriteBox = sprite.DeclaringType.Fields.Only(field => IsBox(field.FieldType)),
            PictureFrom = picture.Methods.Only(method => method.IsStatic
                && method.ReturnType.FullName == picture.FullName
                && method.MethodSig.Params.Count == 2
                && method.MethodSig.Params[0].FullName == BitmapType),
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

    private static TypeDef FindTab(MethodDef build, TypeDef item)
    {
        return ModuleSearch.Single(
            build.Body.Instructions
                .Where(instruction => instruction.OpCode == OpCodes.Newobj)
                .Select(instruction => ((IMethod)instruction.Operand).ResolveMethodDef())
                .Where(made => made != null
                    && made.DeclaringType.BaseType?.ResolveTypeDef() == item
                    && made.MethodSig.Params.Count == 2
                    && made.MethodSig.Params.All(IsEnum))
                .Select(made => made!.DeclaringType)
                .Distinct(),
            "options tab");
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

    private static bool TakesOnly(MethodDef method, string parameter)
    {
        return method.ReturnType.ElementType == ElementType.Void
            && method.MethodSig.Params.Count == 1
            && method.MethodSig.Params[0].FullName == parameter;
    }

    private static bool IsEnum(TypeSig type)
    {
        return type.ToTypeDefOrRef()?.ResolveTypeDef()?.IsEnum == true;
    }

    private static bool IsBox(TypeSig type)
    {
        TypeDef? box = type.ToTypeDefOrRef()?.ResolveTypeDef();
        string[] edges = { "X", "Y", "Width", "Height" };
        return box != null && edges.All(edge =>
            box.FindField(edge)?.FieldType.ElementType == ElementType.R4);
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
