using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

public sealed class LeaderboardParts
{
    public const int RowHeight = 33;
    public const float ListWidth = 50f;

    private const int FirstStatusWithOnlineScores = 4;

    public required Instruction ScoresStored { get; init; }
    public required Instruction ListResized { get; init; }
    public required FieldDef ShownScores { get; init; }
    public required IField FetchedScores { get; init; }
    public required FieldDef ShownPp { get; init; }
    public required TypeDef ScoreType { get; init; }
    public required IField RankOfScore { get; init; }
    public required IMethod CurrentMap { get; init; }
    public required IField MapStatus { get; init; }
    public required FieldDef ScrollList { get; init; }
    public required IField ScrollContent { get; init; }
    public required IMethod AddToContent { get; init; }
    public required IMethod ResizeScroll { get; init; }
    public required IMethod NewVector { get; init; }
    public required IMethod NewColor { get; init; }
    public required IMethod NewText { get; init; }

    public static int? StoredOnlineScores(MethodDef method)
    {
        IList<Instruction> body = method.Body.Instructions;
        for (int index = 1; index < body.Count; index++)
        {
            bool storesList = body[index].OpCode == OpCodes.Stfld
                && body[index].Operand is IField stored
                && IsScoreList(stored.FieldSig.Type)
                && stored.DeclaringType != method.DeclaringType;
            bool fromSongSelect = body[index - 1].OpCode == OpCodes.Ldfld
                && body[index - 1].Operand is FieldDef loaded
                && loaded.DeclaringType == method.DeclaringType;
            if (storesList && fromSongSelect)
            {
                return index;
            }
        }
        return null;
    }

    public static LeaderboardParts Find(SongSelectParts songSelect)
    {
        MethodDef refresh = songSelect.Refresh;
        IList<Instruction> body = refresh.Body.Instructions;
        int stored = StoredOnlineScores(refresh)!.Value;
        FieldDef shownScores = (FieldDef)body[stored - 1].Operand;
        TypeDef scoreType = ScoreTypeOf(shownScores.FieldType);
        int resized = IndexOfListResize(body);
        FieldDef scroll = (FieldDef)body[IndexOfWidth(body, resized) - 1].Operand;
        IField content = FindScrollContent(songSelect.SongSelect, scroll);

        return new LeaderboardParts
        {
            ScoresStored = body[stored],
            ListResized = body[resized],
            ShownScores = shownScores,
            FetchedScores = (IField)body[stored].Operand,
            ShownPp = FindShownPp(songSelect.SongSelect, scoreType),
            ScoreType = scoreType,
            RankOfScore = FindRankField(body, scoreType),
            CurrentMap = (IMethod)body[stored - 3].Operand,
            MapStatus = FindMapStatus(body),
            ScrollList = scroll,
            ScrollContent = content,
            AddToContent = FindAddToContent(songSelect.SongSelect, content),
            ResizeScroll = (IMethod)body[resized].Operand,
            NewVector = (IMethod)body[resized - 1].Operand,
            NewColor = FindConstructor(songSelect.SongSelect, IsColorConstructor, "color constructor"),
            NewText = FindConstructor(songSelect.SongSelect, IsTextConstructor, "text constructor"),
        };
    }

    private static bool IsScoreList(TypeSig type)
    {
        return type is GenericInstSig list
            && list.GenericType.FullName == "System.Collections.Generic.List`1"
            && list.GenericArguments.Count == 1
            && list.GenericArguments[0].IsClassSig;
    }

    private static TypeDef ScoreTypeOf(TypeSig listType)
    {
        GenericInstSig list = (GenericInstSig)listType;
        return list.GenericArguments[0].ToTypeDefOrRef().ResolveTypeDefThrow();
    }

    private static int IndexOfListResize(IList<Instruction> body)
    {
        IEnumerable<int> matches = Enumerable.Range(1, body.Count - 1)
            .Where(index => body[index].OpCode == OpCodes.Callvirt)
            .Where(index => body[index].Operand is IMethod method
                && method.MethodSig.Params.Count == 1
                && method.MethodSig.RetType.ElementType == ElementType.Void)
            .Where(index => body[index - 1].OpCode == OpCodes.Newobj)
            .Where(index => IndexOfWidthOrNull(body, index) != null);
        return ModuleSearch.Single(matches, "leaderboard list resize");
    }

    private static int IndexOfWidth(IList<Instruction> body, int resized)
    {
        return IndexOfWidthOrNull(body, resized)
            ?? throw new PatchException("The leaderboard list width was not found.");
    }

    private static int? IndexOfWidthOrNull(IList<Instruction> body, int resized)
    {
        for (int index = resized - 1; index > Math.Max(0, resized - 9); index--)
        {
            bool isWidth = body[index].OpCode == OpCodes.Ldc_R4 && (float)body[index].Operand == ListWidth;
            bool fromField = body[index - 1].OpCode == OpCodes.Ldfld;
            if (isWidth && fromField)
            {
                return index;
            }
        }
        return null;
    }

    private static FieldDef FindShownPp(TypeDef songSelect, TypeDef scoreType)
    {
        IEnumerable<FieldDef> candidates = songSelect.Fields
            .Where(field => field.FieldType is GenericInstSig map
                && map.GenericType.FullName == "System.Collections.Generic.Dictionary`2"
                && map.GenericArguments[0].ToTypeDefOrRef().ResolveTypeDef() == scoreType
                && map.GenericArguments[1].ElementType == ElementType.R8);
        return ModuleSearch.Single(candidates, "shown pp per score");
    }

    private static IField FindRankField(IList<Instruction> body, TypeDef scoreType)
    {
        IEnumerable<IField> candidates = body
            .Where(instruction => instruction.OpCode == OpCodes.Stfld)
            .Select(instruction => instruction.Operand)
            .OfType<IField>()
            .Where(field => field.DeclaringType.ResolveTypeDef() == scoreType)
            .Where(field => field.FieldSig.Type.ElementType == ElementType.I4)
            .GroupBy(field => field.FullName)
            .Select(group => group.First());
        return ModuleSearch.Single(candidates, "score rank");
    }

    private static IField FindMapStatus(IList<Instruction> body)
    {
        IEnumerable<IField> candidates = Enumerable.Range(0, body.Count - 1)
            .Where(index => body[index].OpCode == OpCodes.Ldfld)
            .Where(index => body[index + 1].IsLdcI4()
                && body[index + 1].GetLdcI4Value() == FirstStatusWithOnlineScores)
            .Select(index => (IField)body[index].Operand)
            .Where(field => field.FieldSig.Type.IsValueType
                && field.FieldSig.Type.ToTypeDefOrRef().ResolveTypeDef()?.IsEnum == true)
            .GroupBy(field => field.FullName)
            .Select(group => group.First());
        return ModuleSearch.Single(candidates, "map status");
    }

    private static IField FindScrollContent(TypeDef songSelect, FieldDef scroll)
    {
        IEnumerable<IField> candidates = InstructionPairs(songSelect)
            .Where(pair => pair.First.OpCode == OpCodes.Ldfld && pair.First.Operand == scroll)
            .Where(pair => pair.Second.OpCode == OpCodes.Ldfld)
            .Select(pair => (IField)pair.Second.Operand)
            .GroupBy(field => field.FullName)
            .Select(group => group.First());
        return ModuleSearch.Single(candidates, "leaderboard scroll content");
    }

    private static IMethod FindAddToContent(TypeDef songSelect, IField content)
    {
        TypeDef contentType = content.FieldSig.Type.ToTypeDefOrRef().ResolveTypeDefThrow();
        IEnumerable<IMethod> candidates = songSelect.Methods
            .Where(method => method.HasBody)
            .SelectMany(method => CallsAfterLoading(method, content))
            .Where(method => method.DeclaringType.ResolveTypeDef() == contentType)
            .Where(method => method.MethodSig.Params.Count == 1
                && method.MethodSig.RetType.ElementType == ElementType.Void)
            .GroupBy(method => method.FullName)
            .Select(group => group.First());
        return ModuleSearch.Single(candidates, "leaderboard content add");
    }

    private static IEnumerable<IMethod> CallsAfterLoading(MethodDef method, IField field)
    {
        IList<Instruction> body = method.Body.Instructions;
        for (int index = 0; index < body.Count; index++)
        {
            if (body[index].OpCode != OpCodes.Ldfld || body[index].Operand != field)
            {
                continue;
            }
            Instruction? call = body.Skip(index + 1)
                .Take(6)
                .FirstOrDefault(instruction => instruction.OpCode == OpCodes.Callvirt);
            if (call?.Operand is IMethod called)
            {
                yield return called;
            }
        }
    }

    private static IEnumerable<(Instruction First, Instruction Second)> InstructionPairs(TypeDef type)
    {
        return type.Methods
            .Where(method => method.HasBody)
            .SelectMany(method => method.Body.Instructions.Zip(method.Body.Instructions.Skip(1)));
    }

    private static IMethod FindConstructor(TypeDef songSelect, Func<IMethod, bool> shape, string description)
    {
        IEnumerable<IMethod> candidates = songSelect.Methods
            .Where(method => method.HasBody)
            .SelectMany(method => method.Body.Instructions)
            .Where(instruction => instruction.OpCode == OpCodes.Newobj)
            .Select(instruction => (IMethod)instruction.Operand)
            .Where(shape)
            .GroupBy(method => method.FullName)
            .Select(group => group.First());
        return ModuleSearch.Single(candidates, description);
    }

    private static bool IsColorConstructor(IMethod constructor)
    {
        IList<TypeSig> parameters = constructor.MethodSig.Params;
        return constructor.DeclaringType.IsValueType
            && parameters.Count == 4
            && parameters.All(parameter => parameter.ElementType == ElementType.U1);
    }

    private static bool IsTextConstructor(IMethod constructor)
    {
        IList<TypeSig> parameters = constructor.MethodSig.Params;
        return parameters.Count == 8
            && parameters[0].ElementType == ElementType.String
            && parameters[1].ElementType == ElementType.R4
            && parameters[2].IsValueType
            && parameters[3].IsValueType
            && parameters[4].ElementType == ElementType.R4
            && parameters[5].ElementType == ElementType.Boolean
            && parameters[6].IsValueType
            && parameters[7].ElementType == ElementType.Boolean;
    }
}
