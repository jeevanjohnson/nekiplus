using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// Lets the runtime read and copy neki's own score objects without knowing their obfuscated names.
public static class NekiScorePatch
{
    private const string InterfaceName = "INekiScore";
    private const string ModeName = "CatchTheBeat";
    private const string PpLookupNotice = "Online ranking for beatmap ";

    public static FieldDef FindPpByScoreId(ModuleDefMD module)
    {
        IEnumerable<FieldDef> candidates = module.GetTypes()
            .Where(type => type.Methods.Any(LogsOnlineRanking))
            .SelectMany(type => type.Fields)
            .Where(field => field.IsStatic && IsPpLookup(field.FieldType));
        return ModuleSearch.Single(candidates, "online pp per score id");
    }

    public static void Apply(
        Weaver weaver,
        LeaderboardParts leaderboard,
        RowParts row,
        PersonalBestParts best,
        FieldDef ppByScoreId)
    {
        ModuleDefMD module = weaver.Module;
        TypeDef score = leaderboard.ScoreType;
        TypeDef contract = weaver.RuntimeType(InterfaceName);
        ITypeDefOrRef importedContract = module.Import(contract);
        score.Interfaces.Add(new InterfaceImplUser(importedContract));

        IField onlineId = FindOnlineId(module, ppByScoreId, score);
        AddGetter(weaver, score, "get_OnlineId", module.CorLibTypes.Int64, LoadField(onlineId));
        AddGetter(weaver, score, "get_Points", module.CorLibTypes.Int64, ReadPoints(score));
        AddGetter(weaver, score, "get_Combo", module.CorLibTypes.Int32, LoadField(row.ComboOfScore));
        AddGetter(weaver, score, "get_Player", module.CorLibTypes.String, LoadField(best.PlayerOfScore));
        AddGetter(weaver, score, "get_PlayerId", module.CorLibTypes.Int64, ReadPlayerId(row));
        AddGetter(weaver, score, "get_Mode", module.CorLibTypes.Int32, LoadField(FindMode(score)));
        AddCopyAtRank(weaver, score, importedContract, leaderboard.RankOfScore);
    }

    private static bool LogsOnlineRanking(MethodDef method)
    {
        return method.HasBody && method.Body.Instructions.Any(instruction =>
            instruction.OpCode == OpCodes.Ldstr
            && ((string)instruction.Operand).StartsWith(PpLookupNotice, StringComparison.Ordinal));
    }

    private static bool IsPpLookup(TypeSig type)
    {
        return type is GenericInstSig map
            && map.GenericType.FullName == "System.Collections.Generic.Dictionary`2"
            && map.GenericArguments[0].ElementType == ElementType.I8
            && map.GenericArguments[1].ElementType == ElementType.R8;
    }

    // neki looks a score's pp up by reading its online id just before TryGetValue.
    private static IField FindOnlineId(ModuleDefMD module, FieldDef ppByScoreId, TypeDef score)
    {
        IEnumerable<IField> candidates = ModuleSearch.MethodsWithBodies(module)
            .Where(method => method.Body.Instructions.Any(instruction =>
                instruction.OpCode == OpCodes.Ldsfld && instruction.Operand == ppByScoreId))
            .SelectMany(method => OnlineIdReads(method.Body.Instructions, score))
            .GroupBy(field => field.FullName)
            .Select(group => group.First());
        return ModuleSearch.Single(candidates, "score online id");
    }

    private static FieldDef FindMode(TypeDef score)
    {
        IEnumerable<FieldDef> candidates = score.Fields
            .Where(field => !field.IsStatic)
            .Where(field => field.FieldType.ToTypeDefOrRef()?.ResolveTypeDef() is { IsEnum: true } type
                && type.Fields.Any(value => value.Name == ModeName));
        return ModuleSearch.Single(candidates, "score mode");
    }

    private static IEnumerable<IField> OnlineIdReads(IList<Instruction> body, TypeDef score)
    {
        for (int index = 0; index < body.Count; index++)
        {
            bool readsLong = body[index].OpCode == OpCodes.Ldfld
                && body[index].Operand is IField field
                && field.FieldSig.Type.ElementType == ElementType.I8
                && field.DeclaringType.ResolveTypeDef() == score;
            bool looksUp = body.Skip(index + 1).Take(4).Any(IsPpLookupCall);
            if (readsLong && looksUp)
            {
                yield return (IField)body[index].Operand;
            }
        }
    }

    private static bool IsPpLookupCall(Instruction instruction)
    {
        return instruction.Operand is IMethod method
            && method.Name == "TryGetValue"
            && IsPpLookup(method.DeclaringType.ToTypeSig());
    }

    private static void AddGetter(
        Weaver weaver, TypeDef score, string name, TypeSig returnType, IEnumerable<Instruction> body)
    {
        MethodDef getter = NewInterfaceMethod(name, MethodSig.CreateInstance(returnType));
        getter.Attributes |= MethodAttributes.SpecialName;
        weaver.Add(score, getter, body.Append(Instruction.Create(OpCodes.Ret)));
    }

    private static IList<Instruction> LoadField(IField field)
    {
        return new List<Instruction>
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, field),
        };
    }

    private static IList<Instruction> ReadPlayerId(RowParts row)
    {
        Instruction known = Instruction.Create(OpCodes.Ldfld, row.IdOfUser);
        Instruction read = Instruction.Create(OpCodes.Conv_I8);
        return new List<Instruction>
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, row.UserOfScore),
            Instruction.Create(OpCodes.Dup),
            Instruction.Create(OpCodes.Brtrue, known),
            Instruction.Create(OpCodes.Pop),
            Instruction.Create(OpCodes.Ldc_I4_0),
            Instruction.Create(OpCodes.Br, read),
            known,
            read,
        };
    }

    private static IList<Instruction> ReadPoints(TypeDef score)
    {
        MethodDef getScore = ModuleSearch.Single(
            score.Methods.Where(method => method.Name == "GetScore" && method.MethodSig.Params.Count == 0),
            "GetScore");
        return new List<Instruction>
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Callvirt, getScore),
            Instruction.Create(OpCodes.Conv_I8),
        };
    }

    private static void AddCopyAtRank(Weaver weaver, TypeDef score, ITypeDefOrRef contract, IField rank)
    {
        MethodDef clone = ModuleSearch.Single(
            score.Methods.Where(method => method.Name == "Clone" && method.MethodSig.Params.Count == 0),
            "score Clone");
        MethodSig signature = MethodSig.CreateInstance(contract.ToTypeSig(), weaver.Module.CorLibTypes.Int32);
        MethodDef copy = NewInterfaceMethod("CopyAtRank", signature);
        copy.ParamDefs.Add(new ParamDefUser("rank", 1));
        weaver.Add(score, copy, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Callvirt, clone),
            Instruction.Create(OpCodes.Castclass, score),
            Instruction.Create(OpCodes.Dup),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Stfld, rank),
            Instruction.Create(OpCodes.Ret),
        });
    }

    private static MethodDef NewInterfaceMethod(string name, MethodSig signature)
    {
        MethodAttributes attributes = MethodAttributes.Public | MethodAttributes.Virtual
            | MethodAttributes.Final | MethodAttributes.NewSlot | MethodAttributes.HideBySig;
        return new MethodDefUser(name, signature, attributes);
    }
}
