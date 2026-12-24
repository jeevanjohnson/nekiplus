using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Rendering;

// Where neki saves the picture a player picks, and where it loads a picture file to draw it.
public sealed class ProfilePictureParts
{
    private const string PickedWords = "Profile picture set for ";
    private const string PickedFile = "get_FileName";
    private const string FileStreamType = "System.IO.FileStream";
    private const string BigPictureMark = "@2x";

    public required MethodDef Pick { get; init; }
    public required Instruction PickIsSaved { get; init; }
    public required Local PickedPath { get; init; }
    public required Local StillPath { get; init; }
    public required MethodDef LoadFile { get; init; }

    public static ProfilePictureParts Find(ModuleDefMD module, LogoParts pictures)
    {
        MethodDef pick = ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(module)
                .Where(method => ModuleSearch.LoadsString(method, PickedWords)),
            "profile picture pick");
        IList<Instruction> body = pick.Body.Instructions;
        string texture = pictures.LoadPicture.ReturnType.FullName;

        return new ProfilePictureParts
        {
            Pick = pick,
            PickIsSaved = body[IndexOfWords(body) - 1],
            PickedPath = StoredAfter(pick, call => call.Name == PickedFile),
            StillPath = StoredAfter(pick, call => call.DeclaringType == pick.DeclaringType),
            LoadFile = ModuleSearch.Single(
                ModuleSearch.MethodsWithBodies(module).Where(method => method.IsStatic
                    && method.ReturnType.FullName == texture
                    && method.MethodSig.Params.Count == 2
                    && method.MethodSig.Params[0].ElementType == ElementType.String
                    && ModuleSearch.LoadsString(method, BigPictureMark)
                    && OpensFile(method)),
                "picture file load"),
        };
    }

    // The reload of the shown picture stands right before the words.
    private static int IndexOfWords(IList<Instruction> body)
    {
        int index = body.IndexOf(body.Single(instruction => instruction.Operand is PickedWords));
        bool reloads = body[index - 1] is { OpCode.Code: Code.Call, Operand: MethodDef call }
            && call.MethodSig.Params.Count == 0;
        return reloads ? index : throw new PatchException("The reload after a pick was not found.");
    }

    private static Local StoredAfter(MethodDef method, Func<IMethod, bool> isWanted)
    {
        IList<Instruction> body = method.Body.Instructions;
        Instruction store = Enumerable.Range(0, body.Count - 1)
            .Where(index => body[index].Operand is IMethod { IsMethod: true } call && isWanted(call))
            .Select(index => body[index + 1])
            .FirstMatch(instruction => instruction.IsStloc());
        return store.GetLocal(method.Body.Variables);
    }

    private static bool OpensFile(MethodDef method)
    {
        return method.Body.Instructions.Any(instruction => instruction.OpCode == OpCodes.Newobj
            && instruction.Operand is IMethod made && made.DeclaringType.FullName == FileStreamType);
    }
}
