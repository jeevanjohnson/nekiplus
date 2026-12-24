using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Rendering;

// How neki reads its built-in pictures and keeps them ready to draw.
public sealed class LogoParts
{
    private const string PictureFolder = "neki.Textures.";
    private const string LogoName = "menu-neki";
    private const string BitmapType = "System.Drawing.Bitmap";

    public required MethodDef ReadPicture { get; init; }
    public required MethodDef LoadPicture { get; init; }
    public required MethodDef TakePicture { get; init; }
    public required MethodDef PictureWidth { get; init; }
    public required MethodDef PictureHeight { get; init; }

    public static LogoParts Find(ModuleDefMD module)
    {
        MethodDef load = ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(module).SelectMany(LogoLoads).Distinct(),
            "logo picture load");
        TypeDef picture = load.ReturnType.ToTypeDefOrRef().ResolveTypeDefThrow();

        MethodDef take = ModuleSearch.Single(
            picture.Methods.Where(method => !method.IsStatic
                && method.ReturnType.ElementType == ElementType.Void
                && method.MethodSig.Params.Count == 1
                && method.MethodSig.Params[0].FullName == BitmapType),
            "picture replacement");
        MethodDef[] sides = SidesReadBy(take);

        return new LogoParts
        {
            ReadPicture = ModuleSearch.Single(
                ModuleSearch.MethodsWithBodies(module).Where(method => method.IsStatic
                    && method.ReturnType.FullName == BitmapType
                    && method.MethodSig.Params.Count == 1
                    && method.MethodSig.Params[0].ElementType == ElementType.String
                    && ModuleSearch.LoadsString(method, PictureFolder)),
                "built-in picture read"),
            LoadPicture = load,
            TakePicture = take,
            PictureWidth = sides[0],
            PictureHeight = sides[1],
        };
    }

    // The width is compared with the new picture first, then the height.
    private static MethodDef[] SidesReadBy(MethodDef take)
    {
        MethodDef[] sides = take.Body.Instructions
            .Select(instruction => instruction.Operand)
            .OfType<MethodDef>()
            .Where(method => method.DeclaringType == take.DeclaringType
                && method.ReturnType.ElementType == ElementType.I4
                && method.MethodSig.Params.Count == 0)
            .Distinct()
            .ToArray();
        return sides.Length == 2
            ? sides
            : throw new PatchException("The picture's width and height were not found.");
    }

    private static IEnumerable<MethodDef> LogoLoads(MethodDef method)
    {
        IList<Instruction> body = method.Body.Instructions;
        return Enumerable.Range(0, body.Count)
            .Where(index => body[index].OpCode == OpCodes.Ldstr && (string)body[index].Operand == LogoName)
            .Select(index => body.Skip(index)
                .FirstMatch(instruction => instruction.OpCode == OpCodes.Call))
            .Select(call => ((IMethod)call.Operand).ResolveMethodDefThrow());
    }
}
