using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// One leaderboard row: neki writes "Score: <score> (<combo>x)" and a side text that ends with the pp.
public sealed class RowParts
{
    private const int RowParameterCount = 6;

    public required MethodDef DrawRow { get; init; }
    public required int ScoreLineMade { get; init; }
    public required int SideTextMade { get; init; }
    public required IField ComboOfScore { get; init; }

    public static RowParts Find(SongSelectParts songSelect, LeaderboardParts leaderboard)
    {
        MethodDef row = ModuleSearch.Single(
            songSelect.SongSelect.Methods
                .Where(method => method.HasBody && !method.IsStatic)
                .Where(method => method.MethodSig.Params.Count == RowParameterCount)
                .Where(method => method.MethodSig.Params[0].ToTypeDefOrRef().ResolveTypeDef() == leaderboard.ScoreType),
            "leaderboard row");
        IList<Instruction> body = row.Body.Instructions;
        int scoreLine = IndexOfScoreLine(body);
        return new RowParts
        {
            DrawRow = row,
            ScoreLineMade = scoreLine,
            SideTextMade = IndexOfSideText(body, leaderboard.ShownPp),
            ComboOfScore = (IField)body[scoreLine - 2].Operand,
        };
    }

    private static int IndexOfScoreLine(IList<Instruction> body)
    {
        IEnumerable<int> matches = Enumerable.Range(5, Math.Max(0, body.Count - 5))
            .Where(index => IsCall(body[index], "Format"))
            .Where(index => IsCall(body[index - 5], "GetScore"))
            .Where(index => body[index - 2].OpCode == OpCodes.Ldfld);
        return ModuleSearch.Single(matches, "score line");
    }

    private static int IndexOfSideText(IList<Instruction> body, FieldDef shownPp)
    {
        int ppLookup = Enumerable.Range(0, body.Count)
            .First(index => body[index].OpCode == OpCodes.Ldfld && body[index].Operand == shownPp);
        IEnumerable<int> matches = Enumerable.Range(ppLookup, body.Count - ppLookup)
            .Where(index => IsCall(body[index], "Concat"))
            .Where(index => ((IMethod)body[index].Operand).MethodSig.Params[0] is SZArraySig)
            .Take(1);
        return ModuleSearch.Single(matches, "row side text");
    }

    private static bool IsCall(Instruction instruction, string name)
    {
        return (instruction.OpCode == OpCodes.Call || instruction.OpCode == OpCodes.Callvirt)
            && instruction.Operand is IMethod method
            && method.Name == name;
    }
}
