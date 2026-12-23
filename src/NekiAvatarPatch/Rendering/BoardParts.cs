using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Rendering;

// What fills the scoreboard beside a play: the map's scores, its best one and how a score is read.
public sealed class BoardParts
{
    private const string LoadName = "LoadScoreboard";

    public required MethodDef Load { get; init; }
    public required FieldDef Map { get; init; }
    public required FieldDef Scores { get; init; }
    public required FieldDef Best { get; init; }
    public required FieldDef Status { get; init; }
    public required IField OnlineId { get; init; }
    public required MethodDef ScoreFromLine { get; init; }
    public required TypeDef OnlineScores { get; init; }

    public static BoardParts Find(ModuleDefMD module, RenderParts parts, ClientParts client)
    {
        TypeDef map = client.CurrentMap.ReturnType.ToTypeDefOrRef().ResolveTypeDefThrow();
        MethodDef load = ModuleSearch.Single(
            parts.ScoreboardBuild.DeclaringType.Methods.Where(method => method.Name == LoadName),
            "scoreboard load");
        string score = client.Score.FullName;
        string scoreList = $"System.Collections.Generic.List`1<{score}>";
        MethodDef fetch = OnlineFetchParts.FindFetch(module);
        return new BoardParts
        {
            Load = load,
            Map = OneRead(load, field => field.DeclaringType == load.DeclaringType
                && field.FieldType.FullName == map.FullName, "scoreboard map"),
            Scores = OneRead(load, field => field.DeclaringType == map
                && field.FieldType.FullName == scoreList, "map scores"),
            Best = OneRead(parts.ScoreboardBuild, field => field.DeclaringType == map
                && field.FieldType.FullName == score, "map best score"),
            Status = OneRead(load, field => field.DeclaringType == map
                && field.FieldType.ToTypeDefOrRef()?.ResolveTypeDef()?.IsEnum == true, "map status"),
            OnlineId = OnlineFetchParts.FindBeatmapId(fetch),
            ScoreFromLine = ModuleSearch.Single(
                ModuleSearch.MethodsWithBodies(module).Where(method => method.IsStatic
                    && method.ReturnType.FullName == score
                    && method.MethodSig.Params.Count == 3
                    && method.MethodSig.Params[1].ElementType == ElementType.String
                    && method.MethodSig.Params[2].FullName == map.FullName),
                "score reader"),
            OnlineScores = fetch.DeclaringType,
        };
    }

    private static FieldDef OneRead(MethodDef method, Func<FieldDef, bool> isWanted, string description)
    {
        return ModuleSearch.Single(
            method.Body.Instructions
                .Where(instruction => instruction.OpCode == OpCodes.Ldfld)
                .Select(instruction => ((IField)instruction.Operand).ResolveFieldDef())
                .OfType<FieldDef>()
                .Where(isWanted)
                .Distinct(),
            description);
    }
}
