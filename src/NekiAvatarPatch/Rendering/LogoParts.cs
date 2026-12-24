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

    public static LogoParts Find(ModuleDefMD module)
    {
        MethodDef load = ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(module).SelectMany(LogoLoads).Distinct(),
            "logo picture load");
        TypeDef picture = load.ReturnType.ToTypeDefOrRef().ResolveTypeDefThrow();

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
            TakePicture = ModuleSearch.Single(
                picture.Methods.Where(method => !method.IsStatic
                    && method.ReturnType.ElementType == ElementType.Void
                    && method.MethodSig.Params.Count == 1
                    && method.MethodSig.Params[0].FullName == BitmapType),
                "picture replacement"),
        };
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
