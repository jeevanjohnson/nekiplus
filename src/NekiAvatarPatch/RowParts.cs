using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// One leaderboard row: neki writes "Score: <score> (<combo>x)" and a side text that ends with the pp.
public sealed class RowParts
{
    private const int RowParameterCount = 6;

    public required MethodDef DrawRow { get; init; }
    public required Instruction ScoreLineMade { get; init; }
    public required Instruction SideTextMade { get; init; }
    public required IField ComboOfScore { get; init; }
    public required IField UserOfScore { get; init; }
    public required IField IdOfUser { get; init; }
    public required Instruction FriendColourCheck { get; init; }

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
        (IField user, IField id) = FindUserIdRead(body);
        return new RowParts
        {
            DrawRow = row,
            ScoreLineMade = body[scoreLine],
            SideTextMade = body[IndexOfSideText(body, leaderboard.ShownPp)],
            ComboOfScore = (IField)body[scoreLine - 2].Operand,
            UserOfScore = user,
            IdOfUser = id,
            FriendColourCheck = FindFriendColourCheck(body, songSelect.RankingSetting),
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
            .Only(index => body[index].OpCode == OpCodes.Ldfld && body[index].Operand == shownPp);
        IEnumerable<int> matches = Enumerable.Range(ppLookup, body.Count - ppLookup)
            .Where(index => IsCall(body[index], "Concat"))
            .Where(index => ((IMethod)body[index].Operand).MethodSig.Params[0] is SZArraySig)
            .Take(1);
        return ModuleSearch.Single(matches, "row side text");
    }

    // neki compares the row's user id with the signed-in user's: score.user.id == current.id.
    private static (IField User, IField Id) FindUserIdRead(IList<Instruction> body)
    {
        IEnumerable<(IField User, IField Id)> matches = Enumerable.Range(2, Math.Max(0, body.Count - 3))
            .Where(index => body[index - 2].OpCode == OpCodes.Ldarg_1)
            .Where(index => body[index - 1].OpCode == OpCodes.Ldfld && body[index].OpCode == OpCodes.Ldfld)
            .Where(index => body[index].Operand is IField { FieldSig.Type.ElementType: ElementType.I4 })
            .Where(index => body[index + 1].OpCode == OpCodes.Ldsfld
                && ((IField)body[index + 1].Operand).FieldSig.Type.FullName
                    == ((IField)body[index - 1].Operand).FieldSig.Type.FullName)
            .Select(index => ((IField)body[index - 1].Operand, (IField)body[index].Operand))
            .GroupBy(pair => pair.Item1.FullName + pair.Item2.FullName)
            .Select(group => group.First());
        return ModuleSearch.Single(matches, "row user id");
    }

    // osu!stable coloured friends' names on every ranking but Friends; neki left that check switched off.
    private static Instruction FindFriendColourCheck(IList<Instruction> body, IField rankingSetting)
    {
        const int Friends = 3;
        IEnumerable<Instruction> matches = Enumerable.Range(0, Math.Max(0, body.Count - 4))
            .Where(index => body[index].OpCode.Code is Code.Brfalse or Code.Brfalse_S)
            .Where(index => body[index + 1].OpCode == OpCodes.Ldsfld && body[index + 1].Operand == rankingSetting)
            .Where(index => body[index + 3].IsLdcI4() && body[index + 3].GetLdcI4Value() == Friends)
            .Where(index => body[index + 4].OpCode.Code is Code.Beq or Code.Beq_S)
            .Select(index => body[index]);
        return ModuleSearch.Single(matches, "friend colour check");
    }

    private static bool IsCall(Instruction instruction, string name)
    {
        return (instruction.OpCode == OpCodes.Call || instruction.OpCode == OpCodes.Callvirt)
            && instruction.Operand is IMethod method
            && method.Name == name;
    }
}
