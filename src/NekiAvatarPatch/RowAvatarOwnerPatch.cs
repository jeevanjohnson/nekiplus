using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

public static class RowAvatarOwnerPatch
{
    public const string OwnerMethodName = "NekiAvatarOwner";
    private const int OwnerSearchWindow = 60;

    public static void Apply(ModuleDefMD module)
    {
        RowAvatarSite site = FindRowAvatarSite(module);
        PlayerNameFields names = PlayerNameFields.Find(module, site.UserField);
        MethodDef isOnlineRanking = OnlineRankingCheck.Find(site.Method.DeclaringType);
        MethodDef ownerMethod = AddOwnerMethod(module, site, names);
        RewriteRowAvatarSite(site, ownerMethod, isOnlineRanking);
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
        for (int start = 0; start + 10 < body.Count; start++)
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
            method, start, setAvatarIndex, userField!, idField!,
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
        for (int index = start + 10; index < end; index++)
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
        ModuleDefMD module, RowAvatarSite site, PlayerNameFields names)
    {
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
        owner.Body = BuildOwnerBody(module, site, names);

        site.Method.DeclaringType.Methods.Add(owner);
        return owner;
    }

    private static CilBody BuildOwnerBody(
        ModuleDefMD module, RowAvatarSite site, PlayerNameFields names)
    {
        CilBody body = new CilBody { InitLocals = true };
        Local user = body.Variables.Add(new Local(site.UserField.FieldType, "user"));
        Local localUser = body.Variables.Add(new Local(site.UserField.FieldType, "localUser"));

        Instruction returnNull = Instruction.Create(OpCodes.Ldnull);
        Instruction returnLocalUser = Instruction.Create(OpCodes.Ldloc, localUser);
        Instruction tryLocalUser = Instruction.Create(OpCodes.Ldarg_2);
        IList<Instruction> code = body.Instructions;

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

        body.SimplifyBranches();
        body.OptimizeBranches();
        return body;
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
        RowAvatarSite site, MethodDef ownerMethod, MethodDef isOnlineRanking)
    {
        CilBody body = site.Method.Body;
        IList<Instruction> code = body.Instructions;
        body.SimplifyBranches();

        Local owner = body.Variables.Add(new Local(site.UserField.FieldType, "avatarOwner"));
        Instruction skipTarget = (Instruction)code[site.StartIndex + 1].Operand;
        Instruction oldStart = code[site.StartIndex];

        ReplaceUserLoads(site, code, owner);
        List<Instruction> ownerCheck =
            BuildOwnerCheck(site, ownerMethod, isOnlineRanking, owner, skipTarget);
        RemoveIdCheck(body, site.StartIndex, oldStart, ownerCheck[0]);
        for (int offset = 0; offset < ownerCheck.Count; offset++)
        {
            code.Insert(site.StartIndex + offset, ownerCheck[offset]);
        }

        body.OptimizeBranches();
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

    private static void ReplaceUserLoads(RowAvatarSite site, IList<Instruction> code, Local owner)
    {
        int replaced = 0;
        for (int index = site.StartIndex + 10; index < site.SetAvatarIndex; index++)
        {
            bool loadsRowUser = code[index].OpCode == OpCodes.Ldarg_1
                && code[index + 1].OpCode == OpCodes.Ldfld
                && code[index + 1].Operand == site.UserField;
            if (loadsRowUser)
            {
                code[index].OpCode = OpCodes.Ldloc;
                code[index].Operand = owner;
                code[index + 1].OpCode = OpCodes.Nop;
                code[index + 1].Operand = null;
                replaced++;
            }
        }
        if (replaced != 2)
        {
            throw new PatchException($"Expected 2 row user loads, found {replaced}.");
        }
    }

    private static void RemoveIdCheck(CilBody body, int start, Instruction oldStart, Instruction newStart)
    {
        List<Instruction> removed = body.Instructions.Skip(start).Take(10).ToList();
        foreach (Instruction instruction in body.Instructions)
        {
            if (instruction.Operand == oldStart)
            {
                instruction.Operand = newStart;
            }
            else if (instruction.Operand is Instruction target && removed.Contains(target))
            {
                throw new PatchException("A branch jumps into the middle of the id check.");
            }
        }
        for (int count = 0; count < removed.Count; count++)
        {
            body.Instructions.RemoveAt(start);
        }
    }

    private sealed record RowAvatarSite(
        MethodDef Method,
        int StartIndex,
        int SetAvatarIndex,
        FieldDef UserField,
        FieldDef IdField,
        FieldDef LocalUserField,
        Parameter PersonalBestList);
}
