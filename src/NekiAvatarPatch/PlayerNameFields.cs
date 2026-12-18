using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

public sealed record PlayerNameFields(FieldDef ScoreNameField, MethodDef UserNameGetter)
{
    public static PlayerNameFields Find(ModuleDefMD module, FieldDef scoreUserField)
    {
        IEnumerable<(FieldDef ScoreName, MethodDef SetUserName)> handOffs = ModuleSearch
            .MethodsWithBodies(module)
            .SelectMany(method => FindNameHandOffs(method, scoreUserField));
        (FieldDef scoreName, MethodDef setUserName) =
            ModuleSearch.Single(handOffs.Distinct(), "score name hand-off to the user");

        FieldDef userName = FindStoredField(setUserName);
        return new PlayerNameFields(scoreName, FindGetter(setUserName.DeclaringType, userName));
    }

    private static IEnumerable<(FieldDef, MethodDef)> FindNameHandOffs(
        MethodDef method, FieldDef scoreUserField)
    {
        IList<Instruction> body = method.Body.Instructions;
        for (int index = 0; index + 4 < body.Count; index++)
        {
            bool loadsUser = body[index].OpCode == OpCodes.Ldarg_0
                && body[index + 1].OpCode == OpCodes.Ldfld
                && body[index + 1].Operand == scoreUserField;
            bool loadsName = body[index + 2].OpCode == OpCodes.Ldarg_0
                && body[index + 3].OpCode == OpCodes.Ldfld
                && body[index + 3].Operand is FieldDef name
                && name.DeclaringType == scoreUserField.DeclaringType
                && name.FieldType.ElementType == ElementType.String;
            bool setsUserName = body[index + 4].OpCode == OpCodes.Callvirt
                && body[index + 4].Operand is MethodDef setter
                && setter.MethodSig.Params.Count == 1
                && setter.MethodSig.Params[0].ElementType == ElementType.String;

            if (loadsUser && loadsName && setsUserName)
            {
                yield return ((FieldDef)body[index + 3].Operand, (MethodDef)body[index + 4].Operand);
            }
        }
    }

    private static FieldDef FindStoredField(MethodDef setUserName)
    {
        IList<Instruction> body = setUserName.Body.Instructions;
        bool storesArgument = body.Count >= 3
            && body[0].OpCode == OpCodes.Ldarg_0
            && body[1].OpCode == OpCodes.Ldarg_1
            && body[2].OpCode == OpCodes.Stfld;
        if (!storesArgument || body[2].Operand is not FieldDef stored)
        {
            throw new PatchException("The user name setter does not start by storing the name.");
        }
        return stored;
    }

    private static MethodDef FindGetter(TypeDef userType, FieldDef userName)
    {
        IEnumerable<MethodDef> getters = userType.Methods
            .Where(method => method.HasBody && !method.IsStatic && !method.IsPrivate)
            .Where(method => method.MethodSig.Params.Count == 0)
            .Where(method => ReturnsField(method.Body.Instructions, userName));
        return ModuleSearch.Single(getters, "public user name getter");
    }

    private static bool ReturnsField(IList<Instruction> body, FieldDef field)
    {
        return body.Count == 3
            && body[0].OpCode == OpCodes.Ldarg_0
            && body[1].OpCode == OpCodes.Ldfld
            && body[1].Operand == field
            && body[2].OpCode == OpCodes.Ret;
    }
}
