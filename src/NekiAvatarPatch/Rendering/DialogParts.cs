using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Rendering;

public sealed class DialogParts
{
    private const string DrawName = "DrawDialog";
    private const string SetTextName = "SetText";
    private const string PlaceMove = "Movement";
    private const int FullSpriteParameters = 9;

    public required FieldDef Shown { get; init; }
    public required FieldDef Layer { get; init; }
    public required MethodDef LayerSprites { get; init; }
    public required FieldDef LayerHasArea { get; init; }
    public required FieldDef LayerCentres { get; init; }
    public required FieldDef SpritePlace { get; init; }
    public required FieldDef SpriteStart { get; init; }
    public required FieldDef SpriteAnchor { get; init; }
    public required FieldDef SpriteMoves { get; init; }
    public required FieldDef TextBox { get; init; }
    public required FieldDef TextChanged { get; init; }
    public required FieldDef MoveKind { get; init; }
    public required FieldDef MoveFrom { get; init; }
    public required FieldDef MoveTo { get; init; }

    public static DialogParts Find(
        ModuleDefMD module, TypeDef game, TypeDef dialog, MethodDef anySprite)
    {
        MethodDef draw = dialog.Methods.Single(method => method.Name == DrawName);
        FieldDef dialogLayer = Fields(draw, OpCodes.Ldfld).First(field => !IsFlag(field));
        TypeDef layer = TypeOf(dialogLayer);
        MethodDef limitArea = FindLimitArea(layer);

        MethodDef sprite = ModuleSearch.Single(
            anySprite.DeclaringType.Methods.Where(method => method.IsInstanceConstructor
                && method.MethodSig.Params.Count == FullSpriteParameters),
            "full sprite maker");
        TypeSig anchor = sprite.MethodSig.Params[1];
        TypeSig vector = sprite.MethodSig.Params[4];
        List<FieldDef> places = Stored(sprite, vector);

        TypeDef move = FindMove(module);
        List<FieldDef> movePlaces = InOrder(move, vector);

        FieldDef textBox = FindTextBox(dialog, vector);
        MethodDef setText = textBox.DeclaringType.Methods
            .Single(method => method.Name == SetTextName);

        return new DialogParts
        {
            Shown = ModuleSearch.Single(
                game.Fields.Where(field => field.IsStatic && IsSame(field.FieldType, dialog)),
                "shown dialog"),
            Layer = dialogLayer,
            LayerSprites = ModuleSearch.Single(
                layer.Methods.Where(method => method.MethodSig.Params.Count == 0
                    && ListItem(method.ReturnType) == places[0].DeclaringType),
                "layer sprites"),
            LayerHasArea = Fields(limitArea, OpCodes.Stfld).First(IsFlag),
            LayerCentres = FindLayerCentres(layer),
            SpritePlace = places[0],
            SpriteStart = places[1],
            SpriteAnchor = Stored(sprite, anchor)[0],
            SpriteMoves = ModuleSearch.Single(
                places[0].DeclaringType.Fields.Where(field => ListItem(field.FieldType) == move),
                "sprite moves"),
            TextBox = textBox,
            TextChanged = Fields(setText, OpCodes.Stfld).First(IsFlag),
            MoveKind = move.Fields.Single(IsMoveKind),
            MoveFrom = movePlaces[0],
            MoveTo = movePlaces[1],
        };
    }

    private static MethodDef FindLimitArea(TypeDef layer)
    {
        const int flagsTurnedOn = 2;
        return ModuleSearch.Single(
            layer.Methods.Where(method => method.HasBody
                && method.MethodSig.Params.Count == 1
                && Fields(method, OpCodes.Stfld).Count(IsFlag) == flagsTurnedOn
                && Stored(method, method.MethodSig.Params[0]).Count == 1),
            "layer area limit");
    }

    // Its second flag says that the layer keeps itself in the middle.
    private static FieldDef FindLayerCentres(TypeDef layer)
    {
        MethodDef setWide = ModuleSearch.Single(
            layer.Methods.Where(method => method.HasBody
                && method.MethodSig.Params.Count == 2
                && method.MethodSig.Params[0].ElementType == ElementType.Boolean
                && method.MethodSig.Params[1].FullName == "System.Nullable`1<System.Boolean>"),
            "layer width choice");
        return Fields(setWide, OpCodes.Stfld).Where(IsFlag).ElementAt(1);
    }

    // The title is made with the box its words wrap in.
    private static FieldDef FindTextBox(TypeDef dialog, TypeSig vector)
    {
        const int placeAndBox = 2;
        MethodDef build = dialog.Methods.Single(method => method.IsInstanceConstructor);
        MethodDef title = build.Body.Instructions
            .Where(instruction => instruction.OpCode == OpCodes.Newobj)
            .Select(instruction => ((IMethod)instruction.Operand).ResolveMethodDef())
            .First(made => made?.MethodSig.Params.Count(parameter =>
                    parameter.FullName == vector.FullName) == placeAndBox
                && made.MethodSig.Params[0].ElementType == ElementType.String);
        return Stored(title, vector).First(field => field.DeclaringType == title.DeclaringType);
    }

    private static TypeDef FindMove(ModuleDefMD module)
    {
        return ModuleSearch.Single(
            module.GetTypes().Where(type => type.IsExplicitLayout && type.Fields.Any(IsMoveKind)),
            "sprite move");
    }

    private static bool IsMoveKind(FieldDef field)
    {
        return field.FieldType.ToTypeDefOrRef()?.ResolveTypeDef() is TypeDef { IsEnum: true } kind
            && kind.Fields.Any(choice => choice.Name == PlaceMove);
    }

    private static List<FieldDef> InOrder(TypeDef type, TypeSig wanted)
    {
        return type.Fields
            .Where(field => field.FieldType.FullName == wanted.FullName)
            .OrderBy(field => field.FieldOffset)
            .ToList();
    }

    private static List<FieldDef> Stored(MethodDef method, TypeSig wanted)
    {
        return Fields(method, OpCodes.Stfld)
            .Where(field => field.FieldType.FullName == wanted.FullName)
            .ToList();
    }

    private static IEnumerable<FieldDef> Fields(MethodDef method, OpCode code)
    {
        return method.Body.Instructions
            .Where(instruction => instruction.OpCode == code)
            .Select(instruction => ((IField)instruction.Operand).ResolveFieldDef())
            .Where(field => field != null);
    }

    private static bool IsFlag(FieldDef field)
    {
        return field.FieldType.ElementType == ElementType.Boolean;
    }

    private static bool IsSame(TypeSig signature, TypeDef type)
    {
        return signature.FullName == type.FullName;
    }

    private static TypeDef TypeOf(FieldDef field)
    {
        return field.FieldType.ToTypeDefOrRef().ResolveTypeDefThrow();
    }

    private static TypeDef? ListItem(TypeSig signature)
    {
        return signature is GenericInstSig { GenericArguments.Count: 1 } list
            && list.GenericType.FullName == "System.Collections.Generic.List`1"
            ? list.GenericArguments[0].ToTypeDefOrRef()?.ResolveTypeDef()
            : null;
    }
}
