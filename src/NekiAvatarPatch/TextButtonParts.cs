using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// How neki makes a text that can be pressed, read from its dropdown menu,
// which is a rounded box of text.
public sealed class TextButtonParts
{
    private const string OpenSound = "select-expand";
    private const string SetTextName = "SetText";
    private const string Handler = "System.EventHandler";
    private const int BoxedTextParameters = 8;
    private const int ColourPlace = 6;
    private const int VectorPlace = 2;

    public required MethodDef NewText { get; init; }
    public required MethodDef SetText { get; init; }
    public required MethodDef SetInk { get; init; }
    public required MethodDef SetFill { get; init; }
    public required MethodDef SetEdge { get; init; }
    public required FieldDef Corners { get; init; }
    public required FieldDef Alignment { get; init; }
    public required FieldDef Padding { get; init; }
    public required FieldDef Clickable { get; init; }
    public required FieldDef ClicksOnRelease { get; init; }
    public required MethodDef WhenEntered { get; init; }
    public required MethodDef WhenLeft { get; init; }
    public required MethodDef WhenClicked { get; init; }

    public static TextButtonParts Find(ModuleDefMD module)
    {
        MethodDef menu = FindMenu(module);
        MethodDef newText = Operands<IMethod>(menu, OpCodes.Newobj)
            .Select(made => made.ResolveMethodDef())
            .FirstMatch(made => made?.MethodSig.Params.Count == BoxedTextParameters)!;
        TypeDef text = newText.DeclaringType;
        MethodDef[] handlers = Called(menu, Handler);
        const int enterLeaveAndClick = 3;
        if (handlers.Length != enterLeaveAndClick)
        {
            throw new PatchException("The dropdown menu has an unknown shape.");
        }
        string colour = newText.MethodSig.Params[ColourPlace].FullName;
        MethodDef ink = Called(newText, colour).Only(method => method.DeclaringType == text);
        MethodDef fill = Called(menu, colour).Only(method => method.DeclaringType == text);
        FieldDef[] shape = Operands<FieldDef>(menu, OpCodes.Stfld)
            .Where(field => field.DeclaringType == text).ToArray();
        FieldDef alignment = shape.Only(field => IsEnum(field));
        FieldDef clickable = Operands<FieldDef>(menu, OpCodes.Stfld).Only(field =>
            field.DeclaringType != menu.DeclaringType
            && field.FieldType.ElementType == ElementType.Boolean);
        FieldDef box = Operands<FieldDef>(newText, OpCodes.Stfld).Only(field =>
            field.DeclaringType == text && IsVector(field, newText));
        return new TextButtonParts
        {
            NewText = newText,
            SetText = text.Methods.Only(method => method.Name == SetTextName),
            SetInk = ink,
            SetFill = fill,
            SetEdge = text.Methods.Only(method => TakesOnly(method, colour)
                && method != ink && method != fill),
            Corners = shape.Only(field => field != alignment),
            Alignment = alignment,
            Padding = text.Fields.Only(field => field != box && IsVector(field, newText)),
            Clickable = clickable,
            ClicksOnRelease = FindClicksOnRelease(clickable.DeclaringType),
            WhenEntered = handlers[0],
            WhenLeft = handlers[1],
            WhenClicked = handlers[2],
        };
    }

    // Other menus play the same sound, but only the dropdown makes boxed text.
    private static MethodDef FindMenu(ModuleDefMD module)
    {
        return ModuleSearch.Single(
            module.GetTypes()
                .Where(type => type.Methods.Any(method => method.HasBody
                    && ModuleSearch.LoadsString(method, OpenSound)))
                .SelectMany(type => type.Methods)
                .Where(method => method.IsInstanceConstructor && method.HasBody
                    && Called(method, Handler).Length > 0
                    && Operands<IMethod>(method, OpCodes.Newobj).Any(made =>
                        made.MethodSig.Params.Count == BoxedTextParameters
                        && made.MethodSig.Params[0].ElementType == ElementType.String)
                    && method.MethodSig.Params.Any(parameter =>
                        parameter.ElementType == ElementType.R4)),
            "dropdown menu");
    }

    // A sprite's click is told whether the button was let go, and only
    // this field makes it wait for that.
    private static FieldDef FindClicksOnRelease(TypeDef sprite)
    {
        MethodDef click = sprite.Methods.Only(method => method.HasBody
            && method.ReturnType.ElementType == ElementType.Boolean
            && TakesOnly(method, "System.Boolean"));
        return Operands<FieldDef>(click, OpCodes.Ldfld)
            .Only(field => field.FieldType.ElementType == ElementType.Boolean);
    }

    private static MethodDef[] Called(MethodDef method, string parameter)
    {
        return Operands<IMethod>(method, OpCodes.Call, OpCodes.Callvirt)
            .Select(called => called.ResolveMethodDef())
            .Where(called => called != null && TakesOnly(called, parameter))
            .ToArray();
    }

    private static bool TakesOnly(MethodDef method, string parameter)
    {
        return !method.IsStatic && method.MethodSig.Params.Count == 1
            && method.MethodSig.Params[0].FullName == parameter;
    }

    private static IEnumerable<T> Operands<T>(MethodDef method, params OpCode[] codes)
    {
        return method.Body.Instructions
            .Where(instruction => codes.Contains(instruction.OpCode))
            .Select(instruction => instruction.Operand).OfType<T>();
    }

    private static bool IsVector(FieldDef field, MethodDef newText)
    {
        return !field.IsStatic
            && field.FieldType.FullName == newText.MethodSig.Params[VectorPlace].FullName;
    }

    private static bool IsEnum(FieldDef field)
    {
        return field.FieldType.ToTypeDefOrRef()?.ResolveTypeDef()?.IsEnum == true;
    }
}
