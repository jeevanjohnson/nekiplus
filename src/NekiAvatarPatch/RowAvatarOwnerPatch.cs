using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

public static class RowAvatarOwnerPatch
{
    public const string OwnerMethodName = "NekiAvatarOwner";
    private const int OwnerSearchWindow = 60;
    private const int IdCheckLength = 10;

    public static void Apply(Weaver weaver)
    {
        ModuleDefMD module = weaver.Module;
        RowAvatarSite site = FindRowAvatarSite(module);
        PlayerNameFields names = PlayerNameFields.Find(module, site.UserField);
        MethodDef isOnlineRanking = OnlineRankingCheck.Find(site.Method.DeclaringType);
        MethodDef ownerMethod = AddOwnerMethod(weaver, site, names);
        RewriteRowAvatarSite(weaver, site, ownerMethod, isOnlineRanking);
    }

    private static RowAvatarSite FindRowAvatarSite(ModuleDefMD module)
    {
        IEnumerable<RowAvatarSite> sites = ModuleSearch.MethodsWithBodies(module)
            .Select(TryReadSite)
            .Where(site => site != null)
            .Select(site => site!);
        return ModuleSearch.Single(sites, "leaderboard row avatar site");
    }

    private static RowAvatarSite? TryReadSite(MethodDef method)
    {
        IList<Instruction> body = method.Body.Instructions;
        for (int start = 0; start + IdCheckLength < body.Count; start++)
        {
            RowAvatarSite? site = TryReadSiteAt(method, body, start);
            if (site != null)
            {
                return site;
            }
        }
        return null;
    }

    private static RowAvatarSite? TryReadSiteAt(MethodDef method, IList<Instruction> body, int start)
    {
        if (!IsIdCheck(body, start, out FieldDef? userField, out FieldDef? idField))
        {
            return null;
        }
        int setAvatarIndex = FindSetAvatarCall(body, start, userField!);
        if (setAvatarIndex < 0)
        {
            return null;
        }
        Instruction listArgument = body[setAvatarIndex + 2];
        if (!listArgument.IsLdarg() || body[setAvatarIndex + 1].OpCode != OpCodes.Pop)
        {
            return null;
        }
        FieldDef? localUserField = FindLocalUserField(body, start, setAvatarIndex, userField!);
        if (localUserField == null)
        {
            return null;
        }
        return new RowAvatarSite(
            method,
            body.Skip(start).Take(IdCheckLength).ToArray(),
            FindUserLoads(body, start + IdCheckLength, setAvatarIndex, userField!),
            userField!,
            idField!,
            localUserField, listArgument.GetParameter(method.Parameters));
    }

    private static bool IsIdCheck(
        IList<Instruction> body, int start, out FieldDef? userField, out FieldDef? idField)
    {
        userField = body[start + 3].Operand as FieldDef;
        idField = body[start + 7].Operand as FieldDef;
        Instruction skipTarget = body[start + 1].Operand as Instruction ?? body[start];

        return body[start].OpCode == OpCodes.Ldarg_1
            && body[start + 1].OpCode.FlowControl == FlowControl.Cond_Branch
            && body[start + 2].OpCode == OpCodes.Ldarg_1
            && body[start + 3].OpCode == OpCodes.Ldfld && userField != null
            && body[start + 4].Operand == skipTarget
            && body[start + 5].OpCode == OpCodes.Ldarg_1
            && body[start + 6].Operand == userField
            && body[start + 7].OpCode == OpCodes.Ldfld && idField != null
            && idField.FieldType.ElementType == ElementType.I4
            && body[start + 8].OpCode == OpCodes.Ldc_I4_0
            && body[start + 9].Operand == skipTarget;
    }

    private static int FindSetAvatarCall(IList<Instruction> body, int start, FieldDef userField)
    {
        int end = Math.Min(body.Count - 3, start + OwnerSearchWindow);
        for (int index = start + IdCheckLength; index < end; index++)
        {
            if (body[index].OpCode != OpCodes.Callvirt || body[index].Operand is not MethodDef called)
            {
                continue;
            }
            bool isUserMethod = called.DeclaringType == userField.FieldType.ToTypeDefOrRef().ResolveTypeDef();
            bool takesSpriteAndSize = called.MethodSig.Params.Count == 2
                && called.MethodSig.Params[1].ElementType == ElementType.R4;
            if (isUserMethod && takesSpriteAndSize)
            {
                return index;
            }
        }
        return -1;
    }

    private static FieldDef? FindLocalUserField(
        IList<Instruction> body, int start, int end, FieldDef userField)
    {
        TypeDef? userType = userField.FieldType.ToTypeDefOrRef().ResolveTypeDef();
        for (int index = start; index < end; index++)
        {
            bool isStaticUser = body[index].OpCode == OpCodes.Ldsfld
                && body[index].Operand is FieldDef field
                && field.FieldType.ToTypeDefOrRef().ResolveTypeDef() == userType;
            if (isStaticUser)
            {
                return (FieldDef)body[index].Operand;
            }
        }
        return null;
    }

    private static MethodDef AddOwnerMethod(
        Weaver weaver, RowAvatarSite site, PlayerNameFields names)
    {
        ModuleDefMD module = weaver.Module;
        TypeSig userType = site.UserField.FieldType;
        TypeSig scoreType = site.UserField.DeclaringType.ToTypeSig();
        TypeSig flag = module.CorLibTypes.Boolean;
        MethodSig signature = MethodSig.CreateStatic(userType, scoreType, flag, flag);
        MethodAttributes attributes = MethodAttributes.Private | MethodAttributes.Static
            | MethodAttributes.HideBySig;

        MethodDefUser owner = new MethodDefUser(OwnerMethodName, signature, attributes);
        owner.Parameters[0].CreateParamDef();
        owner.Parameters[0].ParamDef!.Name = "score";
        owner.Parameters[1].CreateParamDef();
        owner.Parameters[1].ParamDef!.Name = "isPersonalBest";
        owner.Parameters[2].CreateParamDef();
        owner.Parameters[2].ParamDef!.Name = "isOnlineRanking";
        owner.Body = new CilBody { InitLocals = true };
        Local user = owner.Body.Variables.Add(new Local(userType, "user"));
        Local localUser = owner.Body.Variables.Add(new Local(userType, "localUser"));
        return weaver.Add(
            site.Method.DeclaringType, owner, OwnerCode(module, site, names, user, localUser));
    }

    private static IEnumerable<Instruction> OwnerCode(
        ModuleDefMD module, RowAvatarSite site, PlayerNameFields names, Local user, Local localUser)
    {
        Instruction returnNull = Instruction.Create(OpCodes.Ldnull);
        Instruction returnLocalUser = Instruction.Create(OpCodes.Ldloc, localUser);
        Instruction tryLocalUser = Instruction.Create(OpCodes.Ldarg_2);
        List<Instruction> code = new List<Instruction>();

        code.Add(Instruction.Create(OpCodes.Ldarg_0));
        code.Add(Instruction.Create(OpCodes.Brfalse, returnNull));

        code.Add(Instruction.Create(OpCodes.Ldarg_0));
        code.Add(Instruction.Create(OpCodes.Ldfld, site.UserField));
        code.Add(Instruction.Create(OpCodes.Stloc, user));
        code.Add(Instruction.Create(OpCodes.Ldloc, user));
        code.Add(Instruction.Create(OpCodes.Brfalse, tryLocalUser));
        code.Add(Instruction.Create(OpCodes.Ldloc, user));
        code.Add(Instruction.Create(OpCodes.Ldfld, site.IdField));
        code.Add(Instruction.Create(OpCodes.Ldc_I4_0));
        code.Add(Instruction.Create(OpCodes.Ble, tryLocalUser));
        code.Add(Instruction.Create(OpCodes.Ldloc, user));
        code.Add(Instruction.Create(OpCodes.Ret));

        code.Add(tryLocalUser);
        code.Add(Instruction.Create(OpCodes.Brfalse, returnNull));
        code.Add(Instruction.Create(OpCodes.Ldsfld, site.LocalUserField));
        code.Add(Instruction.Create(OpCodes.Stloc, localUser));
        code.Add(Instruction.Create(OpCodes.Ldloc, localUser));
        code.Add(Instruction.Create(OpCodes.Brfalse, returnNull));
        code.Add(Instruction.Create(OpCodes.Ldarg_1));
        code.Add(Instruction.Create(OpCodes.Brtrue, returnLocalUser));

        code.Add(Instruction.Create(OpCodes.Ldloc, localUser));
        code.Add(Instruction.Create(OpCodes.Callvirt, names.UserNameGetter));
        code.Add(Instruction.Create(OpCodes.Call, StringIsNullOrEmpty(module)));
        code.Add(Instruction.Create(OpCodes.Brtrue, returnNull));
        code.Add(Instruction.Create(OpCodes.Ldarg_0));
        code.Add(Instruction.Create(OpCodes.Ldfld, names.ScoreNameField));
        code.Add(Instruction.Create(OpCodes.Ldloc, localUser));
        code.Add(Instruction.Create(OpCodes.Callvirt, names.UserNameGetter));
        code.Add(Instruction.Create(OpCodes.Ldc_I4, (int)StringComparison.OrdinalIgnoreCase));
        code.Add(Instruction.Create(OpCodes.Call, StringEqualsWithComparison(module)));
        code.Add(Instruction.Create(OpCodes.Brfalse, returnNull));

        code.Add(returnLocalUser);
        code.Add(Instruction.Create(OpCodes.Ret));
        code.Add(returnNull);
        code.Add(Instruction.Create(OpCodes.Ret));

        return code;
    }

    private static IMethod StringIsNullOrEmpty(ModuleDefMD module)
    {
        CorLibTypeSig text = module.CorLibTypes.String;
        MethodSig signature = MethodSig.CreateStatic(module.CorLibTypes.Boolean, text);
        return new MemberRefUser(module, "IsNullOrEmpty", signature, text.TypeDefOrRef);
    }

    private static IMethod StringEqualsWithComparison(ModuleDefMD module)
    {
        CorLibTypeSig text = module.CorLibTypes.String;
        ITypeDefOrRef comparisonType = ModuleSearch.FindTypeRef(module, "System.StringComparison");
        TypeSig comparison = new ValueTypeSig(comparisonType);
        MethodSig signature = MethodSig.CreateStatic(
            module.CorLibTypes.Boolean, text, text, comparison);
        return new MemberRefUser(module, "Equals", signature, text.TypeDefOrRef);
    }

    private static void RewriteRowAvatarSite(
        Weaver weaver, RowAvatarSite site, MethodDef ownerMethod, MethodDef isOnlineRanking)
    {
        WovenMethod code = weaver.Into(site.Method);
        Local owner = code.AddLocal(site.UserField.FieldType, "avatarOwner");
        Instruction skipTarget = (Instruction)site.IdCheck[1].Operand;
        foreach (Instruction load in site.UserLoads)
        {
            Instruction readUser = code.Next(load);
            code.Rewrite(load, OpCodes.Ldloc, owner);
            code.Rewrite(readUser, OpCodes.Nop, null);
        }
        code.Replace(site.IdCheck, BuildOwnerCheck(site, ownerMethod, isOnlineRanking, owner, skipTarget));
    }

    private static List<Instruction> BuildOwnerCheck(
        RowAvatarSite site,
        MethodDef ownerMethod,
        MethodDef isOnlineRanking,
        Local owner,
        Instruction skipTarget)
    {
        return new List<Instruction>
        {
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Ldarg, site.PersonalBestList),
            Instruction.Create(OpCodes.Ldnull),
            Instruction.Create(OpCodes.Cgt_Un),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, isOnlineRanking),
            Instruction.Create(OpCodes.Call, ownerMethod),
            Instruction.Create(OpCodes.Stloc, owner),
            Instruction.Create(OpCodes.Ldloc, owner),
            Instruction.Create(OpCodes.Brfalse, skipTarget),
        };
    }

    private static IReadOnlyList<Instruction> FindUserLoads(
        IList<Instruction> body, int start, int end, FieldDef userField)
    {
        Instruction[] loads = Enumerable.Range(start, end - start)
            .Where(index => body[index].OpCode == OpCodes.Ldarg_1)
            .Where(index => body[index + 1].OpCode == OpCodes.Ldfld && body[index + 1].Operand == userField)
            .Select(index => body[index])
            .ToArray();
        return loads.Length == 2
            ? loads
            : throw new PatchException($"Expected 2 row user loads, found {loads.Length}.");
    }

    private sealed record RowAvatarSite(
        MethodDef Method,
        IReadOnlyList<Instruction> IdCheck,
        IReadOnlyList<Instruction> UserLoads,
        FieldDef UserField,
        FieldDef IdField,
        FieldDef LocalUserField,
        Parameter PersonalBestList);
}
