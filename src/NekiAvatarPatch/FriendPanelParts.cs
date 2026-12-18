using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

public sealed record FriendPanelParts(
    TypeDef Screen,
    MethodDef Constructor,
    MethodDef Refresh,
    MethodDef FilterHint,
    FieldDef Filter,
    string[] Names)
{
    public static FriendPanelParts Find(ModuleDefMD module)
    {
        MethodDef constructor = ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(module).Where(method =>
                method.IsInstanceConstructor
                && ModuleSearch.LoadsString(method, "Import Bancho data")
                && ModuleSearch.LoadsString(method, "Most played")),
            "profile screen constructor");
        TypeDef screen = constructor.DeclaringType;
        MethodDef refresh = screen.Methods.Single(method =>
            method.HasBody && ModuleSearch.LoadsString(method,
                "back to top plays"));
        MethodDef hint = screen.Methods.Single(method =>
            method.HasBody && method.ReturnType.ElementType == ElementType.String
            && ModuleSearch.LoadsString(method,
                "Filter, e.g. name  plays>=20"));
        MethodDef show = screen.Methods.Single(method => method.Name == "Show");
        FieldDef filter = show.Body.Instructions
            .Where(instruction => instruction.OpCode == OpCodes.Stfld)
            .Select(instruction => (FieldDef)instruction.Operand)
            .Where(field => field.DeclaringType == screen)
            .Distinct().Single();
        IList<Instruction> body = constructor.Body.Instructions;
        List<FieldDef> textFields = body
            .Where(instruction => instruction.OpCode == OpCodes.Stfld)
            .Select(instruction => (FieldDef)instruction.Operand)
            .Where(field => field.FieldType.FullName ==
                FieldAfter(body, "Most played").FieldType.FullName)
            .ToList();
        TypeDef text = textFields[0].FieldType.ToTypeDefOrRef()
            .ResolveTypeDefThrow();
        MethodDef textConstructor = text.Methods.Single(method =>
            method.IsInstanceConstructor && method.MethodSig.Params.Count == 6);
        MethodDef addRow = screen.Methods.Single(method =>
            method.HasBody && !method.IsStatic
            && method.MethodSig.Params.Count == 1
            && method.Body.Instructions.Any(instruction =>
                instruction.Operand is IMethod called && called.Name == "Add")
            && method.Body.Instructions.Count < 16
            && method.MethodSig.Params[0].ElementType == ElementType.Class);
        IMethod click = body.Select(instruction => instruction.Operand)
            .OfType<IMethod>().First(method =>
                method.MethodSig?.HasThis == true && method.MethodSig.Params.Count == 1
                && method.MethodSig.Params[0].FullName == "System.EventHandler");
        IField clickable = (IField)body.SkipWhile(instruction =>
                instruction.OpCode != OpCodes.Stfld
                || instruction.Operand != textFields[1])
            .First(instruction => instruction.OpCode == OpCodes.Stfld
                && instruction.Operand is IField field
                && field.FieldSig.Type.ElementType == ElementType.Boolean)
            .Operand;
        FieldDef mostPlayed = hint.Body.Instructions
            .Select(instruction => instruction.Operand).OfType<FieldDef>()
            .First(field => field.FieldType.ElementType == ElementType.Boolean);
        List<FieldDef> stored = body.Where(instruction =>
                instruction.OpCode == OpCodes.Stfld)
            .Select(instruction => (FieldDef)instruction.Operand).ToList();
        FieldDef bin = stored.First(field =>
            field.FieldType.ElementType == ElementType.Boolean);
        FieldDef list = stored.First(field => field.FieldType.ElementType == ElementType.Class
            && field != bin
            && !field.FieldType.FullName.StartsWith("System.Collections"));
        string[] names = {
            text.FullName, textConstructor.MethodSig.Params[2].FullName,
            textConstructor.MethodSig.Params[5].FullName,
            addRow.Name, refresh.Name, filter.Name, textFields[0].Name,
            textFields[1].Name, FieldAfter(body, "Most played").Name,
            textFields[3].Name, textFields[4].Name,
            FieldAfter(body, "Import Bancho data").Name,
            list.Name, mostPlayed.Name, bin.Name,
            "AddSprite", click.Name, clickable.Name,
        };
        names = names.Concat(ExtraNames(screen, text, list,
            textConstructor)).ToArray();
        return new FriendPanelParts(screen, constructor, refresh,
            hint, filter, names);
    }

    private static string[] ExtraNames(
        TypeDef screen, TypeDef text, FieldDef list,
        MethodDef textConstructor)
    {
        List<TypeDef> parents = new();
        for (TypeDef? type = text; type != null;
            type = type.BaseType?.ResolveTypeDef()) parents.Add(type);
        FieldDef origin = parents.SelectMany(type => type.Fields)
            .Single(field => field.FieldType.ToTypeDefOrRef()
                ?.ResolveTypeDef()?.Fields.Any(value =>
                    value.Name == "TopRight") == true);
        TypeDef origins = origin.FieldType.ToTypeDefOrRef()
            .ResolveTypeDefThrow();
        FieldDef right = origins.Fields.Single(field => field.Name == "TopRight");
        TypeDef sprite = origin.DeclaringType;
        MethodDef spriteConstructor = sprite.Methods.Single(method =>
            method.IsInstanceConstructor && method.MethodSig.Params.Count == 9);
        IField position = spriteConstructor.Body.Instructions
            .Where(instruction => instruction.OpCode == OpCodes.Stfld)
            .Select(instruction => (IField)instruction.Operand)
            .First(field => field.FieldSig.Type.FullName ==
                textConstructor.MethodSig.Params[2].FullName);
        TypeDef scroll = list.FieldType.ToTypeDefOrRef().ResolveTypeDefThrow();
        MethodDef resize = scroll.Methods.Single(method =>
            method.HasBody && method.MethodSig.Params.Count == 1
            && method.MethodSig.Params[0].FullName == position.FieldSig.Type.FullName
            && method.Body.Instructions.Count < 12
            && method.Body.Instructions.Any(instruction =>
                instruction.OpCode == OpCodes.Stfld));
        MethodDef dispose = screen.Methods.Single(method => method.Name == "Dispose");
        FieldDef closed = dispose.Body.Instructions
            .Where(instruction => instruction.OpCode == OpCodes.Stfld)
            .Select(instruction => (FieldDef)instruction.Operand)
            .First(field => field.FieldType.ElementType == ElementType.Boolean);
        return new[] {
            origin.Name.String, Convert.ToString(right.Constant.Value)!,
            position.Name.String, resize.Name.String, closed.Name.String,
        };
    }

    private static FieldDef FieldAfter(IList<Instruction> body, string text)
    {
        return (FieldDef)body.SkipWhile(instruction =>
                instruction.OpCode != OpCodes.Ldstr
                || (string)instruction.Operand != text)
            .First(instruction => instruction.OpCode == OpCodes.Stfld).Operand;
    }
}
