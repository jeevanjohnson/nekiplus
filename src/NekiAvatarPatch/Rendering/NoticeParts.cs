using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Rendering;

// What the notifications need to know: where the player's card is, how faded the
// menu is, whether options are open, and how neki plays one of its own sounds.
public sealed class NoticeParts
{
    private const string CardAnchor = "Click to set your username";
    private const string OptionsAnchor = "Migrate collections to stable";
    private const string OfflineFlag = "FullyOffline";
    private const double MenuFadeStep = 0.08f;

    private static readonly ElementType[] PlaySampleShape =
    {
        ElementType.I4, ElementType.I4, ElementType.R4,
        ElementType.Boolean, ElementType.R4, ElementType.Boolean,
    };

    public required FieldDef PlayerCard { get; init; }
    public required FieldDef CardSprites { get; init; }
    public required FieldDef SpriteBox { get; init; }
    public required FieldDef MenuLayer { get; init; }
    public required FieldDef LayerLight { get; init; }
    public required FieldDef Options { get; init; }
    public required MethodDef OptionsAreOpen { get; init; }
    public required MethodDef PlaySample { get; init; }
    public required MethodDef IsFullyOffline { get; init; }

    public static NoticeParts Find(ModuleDefMD module, RenderParts parts, DialogParts dialogs)
    {
        TypeDef sprite = dialogs.SpriteAnchor.DeclaringType;
        TypeDef layer = dialogs.LayerHasArea.DeclaringType;
        TypeDef card = Loading(module, CardAnchor).DeclaringType;
        TypeDef options = Loading(module, OptionsAnchor).DeclaringType;
        List<FieldDef> fade = MenuFade(module);

        return new NoticeParts
        {
            PlayerCard = StaticOf(parts.Game, card, "player's own card"),
            CardSprites = ModuleSearch.Single(
                card.Fields.Where(field => field.FieldType.FullName
                    == $"System.Collections.Generic.List`1<{sprite.FullName}>"),
                "card sprites"),
            SpriteBox = ModuleSearch.Single(sprite.Fields.Where(IsBox), "sprite box"),
            MenuLayer = fade.FirstMatch(field =>
                field.IsStatic && field.FieldType.FullName == layer.FullName),
            LayerLight = fade.FirstMatch(field =>
                field.DeclaringType == layer && field.FieldType.ElementType == ElementType.R4),
            Options = StaticOf(parts.Game, options, "options"),
            OptionsAreOpen = CalledIn(options.Methods.Only(method => method.Name == "Update"))
                .FirstMatch(method => method.DeclaringType == options && IsFlagGetter(method)),
            PlaySample = ModuleSearch.Single(
                parts.AudioSetupMethod.DeclaringType.Methods.Where(method => method.IsStatic
                    && method.MethodSig.Params.Select(parameter => parameter.ElementType)
                        .SequenceEqual(PlaySampleShape)),
                "sample player"),
            IsFullyOffline = module.GetTypes()
                .SelectMany(type => type.Properties)
                .Only(property => property.Name == OfflineFlag)
                .GetMethod,
        };
    }

    // The menu fades away when the mouse rests, and its layer's light with it.
    private static List<FieldDef> MenuFade(ModuleDefMD module)
    {
        MethodDef fade = ModuleSearch.Single(
            MenuOpenPatch.FindMenuStart(module).DeclaringType.Methods.Where(method => method.HasBody
                && method.Body.Instructions.Any(instruction =>
                    instruction.Operand is double step && step == MenuFadeStep)),
            "menu fade");
        return fade.Body.Instructions
            .Select(instruction => instruction.Operand)
            .OfType<FieldDef>()
            .ToList();
    }

    private static bool IsBox(FieldDef field)
    {
        string[] sides = { "X", "Y", "Width", "Height" };
        TypeDef? type = field.FieldType.ToTypeDefOrRef()?.ResolveTypeDef();
        return type is { IsValueType: true }
            && sides.All(side => type.FindField(side)?.FieldType.ElementType == ElementType.R4);
    }

    private static bool IsFlagGetter(MethodDef method)
    {
        const int readAndReturn = 3;
        return method.HasBody
            && method.ReturnType.ElementType == ElementType.Boolean
            && method.MethodSig.Params.Count == 0
            && method.Body.Instructions.Count == readAndReturn;
    }

    private static FieldDef StaticOf(TypeDef holder, TypeDef wanted, string description)
    {
        return ModuleSearch.Single(
            holder.Fields.Where(field => field.IsStatic
                && field.FieldType.FullName == wanted.FullName),
            description);
    }

    private static IEnumerable<MethodDef> CalledIn(MethodDef method)
    {
        return method.Body.Instructions
            .Select(instruction => instruction.Operand)
            .OfType<MethodDef>();
    }

    private static MethodDef Loading(ModuleDefMD module, string text)
    {
        return ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(module)
                .Where(method => ModuleSearch.LoadsString(method, text)),
            $"method with '{text}'");
    }
}
