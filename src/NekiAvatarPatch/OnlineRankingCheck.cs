using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

public static class OnlineRankingCheck
{
    private const string RankingEnumLocal = "Local";
    private const string RankingEnumLocalPerformance = "LocalPerformance";

    public static MethodDef Find(TypeDef leaderboardType)
    {
        IEnumerable<MethodDef> candidates = leaderboardType.Methods
            .Where(method => method.HasBody && !method.IsStatic)
            .Where(method => method.MethodSig.Params.Count == 0)
            .Where(method => method.ReturnType.ElementType == ElementType.Boolean)
            .Where(IsOnlineRankingCheck);
        return ModuleSearch.Single(candidates, "online ranking check");
    }

    private static bool IsOnlineRankingCheck(MethodDef method)
    {
        IList<Instruction> body = method.Body.Instructions;
        TypeDef? rankingEnum = body
            .Where(instruction => instruction.OpCode == OpCodes.Ldsfld)
            .Select(instruction => RankingEnumOf(instruction.Operand as IField))
            .FirstOrDefault(found => found != null);
        if (rankingEnum == null)
        {
            return false;
        }
        int localPerformance = LiteralValue(rankingEnum, RankingEnumLocalPerformance);
        return body.Any(instruction => instruction.IsLdcI4()
            && instruction.GetLdcI4Value() == localPerformance);
    }

    private static TypeDef? RankingEnumOf(IField? field)
    {
        if (field?.FieldSig?.Type is not GenericInstSig setting || setting.GenericArguments.Count != 1)
        {
            return null;
        }
        TypeDef? argument = setting.GenericArguments[0].ToTypeDefOrRef().ResolveTypeDef();
        bool isRankingEnum = argument != null && argument.IsEnum
            && HasLiteral(argument, RankingEnumLocal)
            && HasLiteral(argument, RankingEnumLocalPerformance);
        return isRankingEnum ? argument : null;
    }

    private static bool HasLiteral(TypeDef enumType, string name)
    {
        return enumType.Fields.Any(field => field.IsLiteral && field.Name == name);
    }

    private static int LiteralValue(TypeDef enumType, string name)
    {
        FieldDef literal = enumType.Fields.First(field => field.IsLiteral && field.Name == name);
        return Convert.ToInt32(literal.Constant.Value);
    }
}
