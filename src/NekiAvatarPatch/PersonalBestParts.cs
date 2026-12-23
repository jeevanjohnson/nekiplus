using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// neki picks the personal best from the player's local scores by score, then the song select draws it under the rows.
public sealed class PersonalBestParts
{
    private const string BestName = "best";
    private const string LocalPpName = "Get";
    private const int LocalPerformance = 5;

    public required MethodDef PickBest { get; init; }
    public required Instruction ScorePassed { get; init; }
    public required Local PassedScore { get; init; }
    public required IField PlayerOfScore { get; init; }
    public required IField NekiBest { get; init; }
    public required IList<Instruction> BestDrawMapCalls { get; init; }
    public required IList<Instruction> BestDrawLoads { get; init; }
    public required IMethod LocalPp { get; init; }
    public required IMethod NewAction { get; init; }
    public required MethodDef LocalPpReady { get; init; }
    public required Instruction LocalPerformanceCheck { get; init; }

    public static PersonalBestParts Find(SongSelectParts songSelect, LeaderboardParts leaderboard, RowParts row)
    {
        TypeDef map = leaderboard.CurrentMap.MethodSig.RetType.ToTypeDefOrRef().ResolveTypeDefThrow();
        FieldDef best = FindBestField(map, leaderboard.ScoreType);
        MethodDef pick = FindPickBest(map, best);
        int passed = IndexOfScorePassed(pick.Body.Instructions, best);
        IList<Instruction> drawMapCalls = BestMapCallsBeforeDraw(songSelect.Refresh, leaderboard, row);
        IList<Instruction> drawLoads = NextOf(songSelect.Refresh.Body.Instructions, drawMapCalls);
        int localPpCall = IndexOfLocalPpCall(songSelect.SongSelect, out MethodDef caller);
        IList<Instruction> callerBody = caller.Body.Instructions;
        MethodDef ready = (MethodDef)callerBody[localPpCall - 2].Operand;

        return new PersonalBestParts
        {
            PickBest = pick,
            ScorePassed = pick.Body.Instructions[passed - 1],
            PassedScore = pick.Body.Instructions[passed + 2].GetLocal(pick.Body.Variables),
            PlayerOfScore = FindPlayerField(best.DeclaringType, leaderboard.ScoreType),
            NekiBest = (IField)drawLoads[0].Operand,
            BestDrawMapCalls = drawMapCalls,
            BestDrawLoads = drawLoads,
            LocalPp = (IMethod)callerBody[localPpCall].Operand,
            NewAction = (IMethod)callerBody[localPpCall - 1].Operand,
            LocalPpReady = ready,
            LocalPerformanceCheck = FindLocalPerformanceCheck(ready),
        };
    }

    private static FieldDef FindBestField(TypeDef map, TypeDef score)
    {
        IEnumerable<FieldDef> candidates = map.NestedTypes
            .SelectMany(nested => nested.Fields)
            .Where(field => field.Name == BestName)
            .Where(field => field.FieldType.ToTypeDefOrRef().ResolveTypeDef() == score);
        return ModuleSearch.Single(candidates, "personal best pick");
    }

    private static MethodDef FindPickBest(TypeDef map, FieldDef best)
    {
        IEnumerable<MethodDef> candidates = map.Methods
            .Where(method => method.HasBody)
            .Where(method => method.Body.Instructions.Any(instruction =>
                instruction.OpCode == OpCodes.Stfld && instruction.Operand == best));
        return ModuleSearch.Single(candidates, "personal best method");
    }

    // The first "best == null" check runs once a local score has passed every filter.
    private static int IndexOfScorePassed(IList<Instruction> body, FieldDef best)
    {
        int index = Enumerable.Range(1, body.Count - 4)
            .FirstMatch(index => body[index].OpCode == OpCodes.Ldfld
                && body[index].Operand == best
                && body[index + 1].OpCode.FlowControl == FlowControl.Cond_Branch);
        bool shapeKnown = body[index - 1].IsLdloc()
            && body[index + 2].IsLdloc()
            && body[index + 3].Operand is IMethod { Name.String: "GetScore" };
        return shapeKnown ? index : throw new PatchException("The personal best filter has an unknown shape.");
    }

    private static IField FindPlayerField(TypeDef bestHolder, TypeDef score)
    {
        IEnumerable<IField> candidates = bestHolder.Methods
            .Where(method => method.HasBody)
            .SelectMany(method => method.Body.Instructions)
            .Where(instruction => instruction.OpCode == OpCodes.Ldfld)
            .Select(instruction => (IField)instruction.Operand)
            .Where(field => field.FieldSig.Type.ElementType == ElementType.String)
            .Where(field => field.DeclaringType.ResolveTypeDef() == score)
            .GroupBy(field => field.FullName)
            .Select(group => group.First());
        return ModuleSearch.Single(candidates, "score player name");
    }

    // The personal best row is the one drawn into a list; the other rows pass null.
    private static IList<Instruction> BestMapCallsBeforeDraw(MethodDef refresh, LeaderboardParts leaderboard, RowParts row)
    {
        IList<Instruction> body = refresh.Body.Instructions;
        int draw = ModuleSearch.Single(
            Enumerable.Range(1, body.Count - 1)
                .Where(index => body[index].Operand == row.DrawRow)
                .Where(index => body[index - 1].OpCode == OpCodes.Ldfld),
            "personal best draw");
        List<Instruction> mapCalls = Enumerable.Range(draw - 20, 20)
            .Where(index => body[index].Operand == leaderboard.CurrentMap)
            .Where(index => body[index + 1].OpCode == OpCodes.Ldfld
                && body[index + 1].Operand is IField field
                && field.FieldSig.Type.ToTypeDefOrRef().ResolveTypeDef() == leaderboard.ScoreType)
            .Select(index => body[index])
            .ToList();
        List<Instruction> loads = NextOf(body, mapCalls);
        bool oneField = loads.Count > 0 && loads.All(load => load.Operand == loads[0].Operand);
        return oneField ? mapCalls : throw new PatchException("The personal best draw has an unknown shape.");
    }

    private static List<Instruction> NextOf(IList<Instruction> body, IList<Instruction> instructions)
    {
        return instructions.Select(instruction => body[body.IndexOf(instruction) + 1]).ToList();
    }

    private static int IndexOfLocalPpCall(TypeDef songSelect, out MethodDef caller)
    {
        List<(MethodDef Method, int Index)> calls = songSelect.Methods
            .Where(method => method.HasBody)
            .SelectMany(method => Enumerable.Range(2, Math.Max(0, method.Body.Instructions.Count - 2))
                .Where(index => IsLocalPpCall(method.Body.Instructions, index))
                .Select(index => (method, index)))
            .ToList();
        (MethodDef Method, int Index) call = ModuleSearch.Single(calls, "local pp calculation");
        caller = call.Method;
        return call.Index;
    }

    private static bool IsLocalPpCall(IList<Instruction> body, int index)
    {
        return body[index].OpCode == OpCodes.Call
            && body[index].Operand is IMethod { Name.String: LocalPpName } method
            && method.MethodSig.Params.Count == 3
            && method.MethodSig.RetType.FullName == "System.Nullable`1<System.Double>"
            && body[index - 1].OpCode == OpCodes.Newobj
            && body[index - 2].OpCode == OpCodes.Ldftn;
    }

    private static Instruction FindLocalPerformanceCheck(MethodDef ready)
    {
        IList<Instruction> body = ready.Body.Instructions;
        IEnumerable<Instruction> matches = body.Take(body.Count - 1)
            .Where(instruction => instruction.IsLdcI4() && instruction.GetLdcI4Value() == LocalPerformance)
            .Where(instruction => body[body.IndexOf(instruction) + 1].OpCode.Code is Code.Bne_Un or Code.Bne_Un_S);
        return ModuleSearch.Single(matches, "local pp refresh check");
    }
}
