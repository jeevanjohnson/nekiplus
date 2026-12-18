using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// The scoreboard beside gameplay: the player screen builds it from the map's scores,
// and each row can switch to neki's own pp mode, which sorts and labels it by pp.
public sealed class ScoreboardParts
{
    private const string LoadName = "LoadScoreboard";
    private const string LayoutName = "SortAndLayout";
    private const string RankName = "SetBigNumber";
    private const string SetScoreName = "SetScore";
    private const string NullableDouble = "System.Nullable`1<System.Double>";

    public required MethodDef Load { get; init; }
    public required Instruction LocalPpStore { get; init; }
    public required IList<Instruction> CanWorkOutPp { get; init; }
    public required IField Map { get; init; }
    public required MethodDef Build { get; init; }
    public required Instruction Layout { get; init; }
    public required IField Board { get; init; }
    public required IField Rows { get; init; }
    public required IMethod LocalPp { get; init; }
    public required TypeDef Row { get; init; }
    public required IField ScoreOfRow { get; init; }
    public required IField Counted { get; init; }
    public required IMethod ShowPp { get; init; }
    public required IMethod SetScore { get; init; }
    public required IMethod SetRank { get; init; }

    public static ScoreboardParts Find(ModuleDefMD module, TypeDef score)
    {
        MethodDef load = FindLoad(module);
        IList<Instruction> loadBody = load.Body.Instructions;
        int store = IndexOfLocalPpStore(loadBody)!.Value;
        FieldDef localPpOn = (FieldDef)loadBody[store].Operand;
        MethodDef build = FindBuild(load.DeclaringType, localPpOn);
        Instruction layout = FindLayout(build);
        IField board = (IField)layout.Operand;
        TypeDef row = FindRow(board, out IField rows);
        MethodDef setRank = ModuleSearch.Single(row.Methods.Where(method => method.Name == RankName), "row rank");

        return new ScoreboardParts
        {
            Load = load,
            LocalPpStore = loadBody[store],
            CanWorkOutPp = Enumerable.Range(store - 4, 4).Select(index => loadBody[index]).ToList(),
            Map = (IField)loadBody[store - 3].Operand,
            Build = build,
            Layout = layout,
            Board = board,
            Rows = rows,
            LocalPp = FindLocalPp(build, score),
            Row = row,
            ScoreOfRow = FindScoreOfRow(row, score),
            Counted = FirstBoolRead(setRank),
            ShowPp = FindShowPp(row),
            SetScore = ModuleSearch.Single(row.Methods.Where(method => method.Name == SetScoreName), "row score"),
            SetRank = setRank,
        };
    }

    private static MethodDef FindLoad(ModuleDefMD module)
    {
        IEnumerable<MethodDef> candidates = ModuleSearch.MethodsWithBodies(module)
            .Where(method => method.Name == LoadName)
            .Where(method => IndexOfLocalPpStore(method.Body.Instructions) != null);
        return ModuleSearch.Single(candidates, "scoreboard load");
    }

    // On Local Ranking (pp), neki stores "pp can be worked out for this map" as the pp mode switch:
    // ldarg.0, ldarg.0, ldfld map, call mode, call bool check(map, mode), stfld switch.
    private static int? IndexOfLocalPpStore(IList<Instruction> body)
    {
        for (int index = 4; index < body.Count; index++)
        {
            bool storesBool = body[index].OpCode == OpCodes.Stfld
                && body[index].Operand is IField field
                && field.FieldSig.Type.ElementType == ElementType.Boolean;
            bool checksMap = body[index - 1].OpCode == OpCodes.Call
                && body[index - 1].Operand is IMethod check
                && check.MethodSig.Params.Count == 2
                && check.MethodSig.RetType.ElementType == ElementType.Boolean;
            bool readsMap = body[index - 4].OpCode == OpCodes.Ldarg_0
                && body[index - 3].OpCode == OpCodes.Ldfld
                && body[index - 2].OpCode == OpCodes.Call;
            if (storesBool && checksMap && readsMap)
            {
                return index;
            }
        }
        return null;
    }

    private static MethodDef FindBuild(TypeDef player, FieldDef localPpOn)
    {
        IEnumerable<MethodDef> candidates = player.Methods
            .Where(method => method.HasBody)
            .Where(method => method.Body.Instructions.Any(instruction =>
                instruction.OpCode == OpCodes.Ldfld && instruction.Operand == localPpOn))
            .Where(method => method.Body.Instructions.Any(IsLayoutCall));
        return ModuleSearch.Single(candidates, "scoreboard build");
    }

    // The build ends with "board.SortAndLayout(false)"; the added code goes right before the board is loaded for it.
    private static Instruction FindLayout(MethodDef build)
    {
        IList<Instruction> body = build.Body.Instructions;
        int call = body.IndexOf(body.Last(IsLayoutCall));
        Instruction boardLoad = body[call - 2];
        bool shapeKnown = boardLoad.OpCode == OpCodes.Ldsfld && body[call - 1].IsLdcI4();
        return shapeKnown ? boardLoad : throw new PatchException("The scoreboard layout call has an unknown shape.");
    }

    private static bool IsLayoutCall(Instruction instruction)
    {
        return instruction.OpCode == OpCodes.Callvirt
            && instruction.Operand is IMethod { Name.String: LayoutName };
    }

    private static TypeDef FindRow(IField board, out IField rows)
    {
        TypeDef boardType = board.FieldSig.Type.ToTypeDefOrRef().ResolveTypeDefThrow();
        FieldDef found = ModuleSearch.Single(
            boardType.Fields.Where(field => RowOfList(field.FieldType) != null),
            "scoreboard rows");
        rows = found;
        return RowOfList(found.FieldType)!;
    }

    private static TypeDef? RowOfList(TypeSig type)
    {
        if (type is not GenericInstSig list || list.GenericType.FullName != "System.Collections.Generic.List`1")
        {
            return null;
        }
        TypeDef? item = list.GenericArguments[0].ToTypeDefOrRef()?.ResolveTypeDef();
        return item?.Methods.Any(method => method.Name == RankName) == true ? item : null;
    }

    private static IMethod FindLocalPp(MethodDef build, TypeDef score)
    {
        IEnumerable<IMethod> candidates = build.Body.Instructions
            .Where(instruction => instruction.OpCode == OpCodes.Call)
            .Select(instruction => instruction.Operand)
            .OfType<IMethod>()
            .Where(method => method.DeclaringType.ResolveTypeDef() == build.DeclaringType)
            .Where(method => method.MethodSig.HasThis
                && method.MethodSig.Params.Count == 1
                && method.MethodSig.Params[0].ToTypeDefOrRef()?.ResolveTypeDef() == score
                && method.MethodSig.RetType.FullName == NullableDouble)
            .GroupBy(method => method.FullName)
            .Select(group => group.First());
        return ModuleSearch.Single(candidates, "scoreboard local pp");
    }

    private static IField FindScoreOfRow(TypeDef row, TypeDef score)
    {
        IEnumerable<FieldDef> candidates = row.Fields
            .Where(field => !field.IsStatic)
            .Where(field => field.FieldType.ToTypeDefOrRef()?.ResolveTypeDef() == score);
        return ModuleSearch.Single(candidates, "row score");
    }

    // SetBigNumber only writes the rank on counted rows; the personal best row is the uncounted one.
    private static IField FirstBoolRead(MethodDef setRank)
    {
        Instruction read = setRank.Body.Instructions.First(instruction =>
            instruction.OpCode == OpCodes.Ldfld
            && instruction.Operand is IField field
            && field.FieldSig.Type.ElementType == ElementType.Boolean);
        return (IField)read.Operand;
    }

    private static IMethod FindShowPp(TypeDef row)
    {
        IEnumerable<MethodDef> candidates = row.Methods
            .Where(method => !method.IsStatic && method.HasBody)
            .Where(method => method.MethodSig.Params.Count == 1
                && method.MethodSig.Params[0].FullName == NullableDouble
                && method.MethodSig.RetType.ElementType == ElementType.Void);
        return ModuleSearch.Single(candidates, "row pp mode");
    }
}
