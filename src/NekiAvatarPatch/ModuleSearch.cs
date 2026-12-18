using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

public static class ModuleSearch
{
    public static IEnumerable<MethodDef> MethodsWithBodies(ModuleDefMD module)
    {
        return module.GetTypes()
            .SelectMany(type => type.Methods)
            .Where(method => method.HasBody);
    }

    public static bool LoadsString(MethodDef method, string text)
    {
        return method.Body.Instructions.Any(instruction =>
            instruction.OpCode == OpCodes.Ldstr && (string)instruction.Operand == text);
    }

    public static bool IsStaticStringPredicate(MethodDef method)
    {
        return method.IsStatic
            && method.ReturnType.ElementType == ElementType.Boolean
            && method.MethodSig.Params.Count == 1
            && method.MethodSig.Params[0].ElementType == ElementType.String;
    }

    public static T Single<T>(IEnumerable<T> items, string description)
    {
        List<T> matches = items.ToList();
        if (matches.Count != 1)
        {
            throw new PatchException($"Expected one {description}, found {matches.Count}.");
        }
        return matches[0];
    }

    public static IMethod UriGetAbsoluteUri(ModuleDefMD module)
    {
        ITypeDefOrRef uriType = FindTypeRef(module, "System.Uri");
        MethodSig signature = MethodSig.CreateInstance(module.CorLibTypes.String);
        return new MemberRefUser(module, "get_AbsoluteUri", signature, uriType);
    }

    public static IMethod RegexIsMatch(ModuleDefMD module)
    {
        ITypeDefOrRef regexType = FindTypeRef(module, "System.Text.RegularExpressions.Regex");
        TypeSig text = module.CorLibTypes.String;
        MethodSig signature = MethodSig.CreateStatic(module.CorLibTypes.Boolean, text, text);
        return new MemberRefUser(module, "IsMatch", signature, regexType);
    }

    public static ITypeDefOrRef FindTypeRef(ModuleDefMD module, string fullName)
    {
        return module.GetTypeRefs().FirstOrDefault(typeRef => typeRef.FullName == fullName)
            ?? throw new PatchException($"Type reference '{fullName}' was not found.");
    }
}

public sealed class PatchException : Exception
{
    public PatchException(string message) : base(message)
    {
    }
}
