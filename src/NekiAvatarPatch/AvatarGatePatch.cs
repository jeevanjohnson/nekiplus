using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

public static class AvatarGatePatch
{
    // The anchors and the \z end make any port, login, query, fragment or redirect target fail the match.
    public const string AvatarUrlPattern = @"\Ahttps://a\.ppy\.sh/[0-9]{1,12}\z";

    public static void Apply(Weaver weaver)
    {
        ModuleDefMD module = weaver.Module;
        MethodDef ppyCheck = FindPpyHostCheckMethod(module);
        MethodDef gate = FindGate(module, ppyCheck);
        IList<Instruction> body = gate.Body.Instructions;
        Instruction loadUri = body[FindPpyHostCheck(body, ppyCheck)];
        weaver.Into(gate).Before(loadUri, Jumps.RunNewCode, BuildAvatarCheck(module, loadUri));
    }

    private static MethodDef FindPpyHostCheckMethod(ModuleDefMD module)
    {
        IEnumerable<MethodDef> candidates = ModuleSearch.MethodsWithBodies(module)
            .Where(ModuleSearch.IsStaticStringPredicate)
            .Where(method => ModuleSearch.LoadsString(method, "ppy.sh"))
            .Where(method => ModuleSearch.LoadsString(method, ".ppy.sh"));
        return ModuleSearch.Single(candidates, "ppy.sh host check");
    }

    public static MethodDef FindGate(ModuleDefMD module)
    {
        return FindGate(module, FindPpyHostCheckMethod(module));
    }

    public static MethodDef FindDownload(MethodDef gate)
    {
        IEnumerable<MethodDef> candidates = gate.DeclaringType.Methods
            .Where(method => method.IsStatic)
            .Where(method => method.ReturnType.FullName == "System.Net.HttpWebResponse")
            .Where(method => method.MethodSig.Params.Count == 3)
            .Where(method => method.MethodSig.Params[1].ElementType == ElementType.I4);
        return ModuleSearch.Single(candidates, "GET downloader");
    }

    private static MethodDef FindGate(ModuleDefMD module, MethodDef ppyCheck)
    {
        IEnumerable<MethodDef> candidates = ModuleSearch.MethodsWithBodies(module)
            .Where(ModuleSearch.IsStaticStringPredicate)
            .Where(method => CallsMethodNamed(method, "System.Uri", "TryCreate"))
            .Where(method => HasPpyHostCheck(method.Body.Instructions, ppyCheck));
        return ModuleSearch.Single(candidates, "download host gate");
    }

    private static bool HasPpyHostCheck(IList<Instruction> body, MethodDef ppyCheck)
    {
        return IndexOfPpyHostCheck(body, ppyCheck) >= 0;
    }

    private static int FindPpyHostCheck(IList<Instruction> body, MethodDef ppyCheck)
    {
        int index = IndexOfPpyHostCheck(body, ppyCheck);
        if (index < 0)
        {
            throw new PatchException("The ppy.sh host check was not found in the gate.");
        }
        return index;
    }

    private static int IndexOfPpyHostCheck(IList<Instruction> body, MethodDef ppyCheck)
    {
        for (int index = 0; index + 2 < body.Count; index++)
        {
            bool loadsLocal = body[index].IsLdloc();
            bool readsHost = IsCallTo(body[index + 1], "System.Uri", "get_Host");
            bool checksPpy = body[index + 2].Operand == ppyCheck;

            if (loadsLocal && readsHost && checksPpy)
            {
                return index;
            }
        }
        return -1;
    }

    private static bool CallsMethodNamed(MethodDef method, string typeName, string methodName)
    {
        return method.Body.Instructions.Any(instruction => IsCallTo(instruction, typeName, methodName));
    }

    private static bool IsCallTo(Instruction instruction, string typeName, string methodName)
    {
        bool isCall = instruction.OpCode == OpCodes.Call || instruction.OpCode == OpCodes.Callvirt;
        if (!isCall || instruction.Operand is not IMethod method)
        {
            return false;
        }
        return method.DeclaringType.FullName == typeName && method.Name == methodName;
    }

    private static List<Instruction> BuildAvatarCheck(ModuleDefMD module, Instruction loadUri)
    {
        IMethod getAbsoluteUri = ModuleSearch.UriGetAbsoluteUri(module);
        IMethod regexIsMatch = ModuleSearch.RegexIsMatch(module);

        return new List<Instruction>
        {
            new Instruction(loadUri.OpCode, loadUri.Operand),
            Instruction.Create(OpCodes.Callvirt, getAbsoluteUri),
            Instruction.Create(OpCodes.Ldstr, AvatarUrlPattern),
            Instruction.Create(OpCodes.Call, regexIsMatch),
            Instruction.Create(OpCodes.Brfalse, loadUri),
            Instruction.Create(OpCodes.Ldc_I4_1),
            Instruction.Create(OpCodes.Ret),
        };
    }
}
