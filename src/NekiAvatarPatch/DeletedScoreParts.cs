using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// Where neki deletes local scores: one score, all of a map's scores, or one play from the profile screen.
public sealed class DeletedScoreParts
{
    public required TypeDef ScoreStore { get; init; }
    public required MethodDef DeleteOne { get; init; }
    public required MethodDef DeleteAllOfMap { get; init; }
    public required MethodDef DeleteFromProfile { get; init; }
    public required MethodDef MapByHash { get; init; }

    public static DeletedScoreParts Find(LeaderboardParts leaderboard, PersonalBestParts best, TypeDef profiles)
    {
        TypeDef store = FindScoreStore(leaderboard, best);
        MethodDef deleteOne = FindDeleteOne(store);
        return new DeletedScoreParts
        {
            ScoreStore = store,
            DeleteOne = deleteOne,
            DeleteAllOfMap = FindDeleteAllOfMap(store),
            DeleteFromProfile = FindDeleteFromProfile(profiles, leaderboard.ScoreType, deleteOne),
            MapByHash = FindMapByHash(store, best.PickBest.DeclaringType),
        };
    }

    // The personal best is picked from the list the score store returns.
    private static TypeDef FindScoreStore(LeaderboardParts leaderboard, PersonalBestParts best)
    {
        string scoreList = leaderboard.ShownScores.FieldType.FullName;
        IEnumerable<TypeDef> candidates = CallsOf(best.PickBest)
            .Where(called => called.IsStatic && called.ReturnType.FullName == scoreList)
            .Select(called => called.DeclaringType)
            .Distinct();
        return ModuleSearch.Single(candidates, "local score store");
    }

    private static MethodDef FindDeleteOne(TypeDef store)
    {
        IEnumerable<MethodDef> candidates = StaticActions(store)
            .Where(method => Takes(method, ElementType.String, ElementType.String, ElementType.Boolean));
        return ModuleSearch.Single(candidates, "score delete");
    }

    private static MethodDef FindDeleteAllOfMap(TypeDef store)
    {
        IEnumerable<MethodDef> candidates = StaticActions(store)
            .Where(method => Takes(method, ElementType.String))
            .Where(RemovesFromDictionary);
        return ModuleSearch.Single(candidates, "map scores delete");
    }

    private static MethodDef FindDeleteFromProfile(TypeDef profiles, TypeDef scoreType, MethodDef deleteOne)
    {
        IEnumerable<MethodDef> candidates = StaticActions(profiles)
            .Where(method => method.MethodSig.Params.Count == 1)
            .Where(method => method.MethodSig.Params[0].ToTypeDefOrRef().ResolveTypeDef() == scoreType)
            .Where(method => CallsOf(method).Contains(deleteOne));
        return ModuleSearch.Single(candidates, "profile play delete");
    }

    private static MethodDef FindMapByHash(TypeDef store, TypeDef map)
    {
        IEnumerable<MethodDef> candidates = store.Methods
            .Where(method => method.HasBody)
            .SelectMany(CallsOf)
            .Where(called => called.IsStatic && Takes(called, ElementType.String))
            .Where(called => called.ReturnType.ToTypeDefOrRef().ResolveTypeDef() == map)
            .Distinct();
        return ModuleSearch.Single(candidates, "map by hash");
    }

    private static IEnumerable<MethodDef> StaticActions(TypeDef type)
    {
        return type.Methods
            .Where(method => method.HasBody && method.IsStatic)
            .Where(method => method.ReturnType.ElementType == ElementType.Void);
    }

    private static IEnumerable<MethodDef> CallsOf(MethodDef method)
    {
        return method.Body.Instructions
            .Where(instruction => instruction.OpCode == OpCodes.Call)
            .Select(instruction => instruction.Operand)
            .OfType<MethodDef>();
    }

    private static bool Takes(MethodDef method, params ElementType[] types)
    {
        return method.MethodSig.Params.Select(parameter => parameter.ElementType).SequenceEqual(types);
    }

    private static bool RemovesFromDictionary(MethodDef method)
    {
        return method.Body.Instructions.Any(instruction =>
            instruction.Operand is IMethod { Name.String: "Remove" } called
            && called.DeclaringType.FullName.StartsWith("System.Collections.Generic.Dictionary`2"));
    }
}
