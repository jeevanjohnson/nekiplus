using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// The personal best row shows only a name when it has no rank; the runtime can put an estimated place there.
public static class MapPlacePatch
{
    private const string RankText = "#{0:#,0} of {1:#,0}";

    public static void Apply(
        Weaver weaver,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        RowParts row,
        OnlineFetchParts fetch,
        NekiHelpers helpers,
        NekiSetting rankingByPp,
        NekiSetting rankingFriends)
    {
        WovenMethod drawRow = weaver.Into(row.DrawRow);
        Instruction rankText = drawRow.Place("personal best rank text", instruction =>
            instruction.OpCode == OpCodes.Ldstr && (string)instruction.Operand == RankText);
        IMethod label = RuntimeCalls.ForType(
            weaver.Runtime("Places.MapPlace", "Label"), leaderboard.ScoreType.ToTypeSig());
        drawRow.After(NameWithoutRank(drawRow, rankText), Jumps.SkipNewCode, new[]
        {
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, leaderboard.ShownScores),
            Instruction.Create(OpCodes.Call, leaderboard.CurrentMap),
            Instruction.Create(OpCodes.Ldfld, fetch.BeatmapIdOfMap),
            Instruction.Create(OpCodes.Call, leaderboard.CurrentMap),
            Instruction.Create(OpCodes.Ldfld, TotalOfMap(drawRow, rankText)),
            Instruction.Create(OpCodes.Ldsfld, songSelect.RankingSetting),
            Instruction.Create(OpCodes.Callvirt, songSelect.RankingSettingGet),
            Instruction.Create(OpCodes.Ldsfld, rankingByPp.Field),
            Instruction.Create(OpCodes.Call, rankingByPp.Read),
            Instruction.Create(OpCodes.Ldsfld, rankingFriends.Field),
            Instruction.Create(OpCodes.Call, rankingFriends.Read),
            Instruction.Create(OpCodes.Call, helpers.Calls),
            Instruction.Create(OpCodes.Call, label),
        });
        HandOverName(weaver, drawRow, rankText);
    }

    // The place comes later, and then only this text has to change.
    private static void HandOverName(Weaver weaver, WovenMethod drawRow, Instruction rankText)
    {
        TextButtonParts text = TextButtonParts.Find(weaver.Module);
        IMethod nameDrawn = weaver.Runtime("Places.MapPlace", "NameDrawn");
        IMethod newRename = new MemberRefUser(
            weaver.Module,
            ".ctor",
            MethodSig.CreateInstance(
                weaver.Module.CorLibTypes.Void,
                weaver.Module.CorLibTypes.Object,
                weaver.Module.CorLibTypes.IntPtr),
            nameDrawn.MethodSig.Params[0].ToTypeDefOrRef());
        Instruction nameMade = drawRow.Code
            .SkipWhile(instruction => instruction != rankText)
            .FirstMatch(instruction => instruction.OpCode == OpCodes.Newobj
                && instruction.Operand == text.NewText
                && drawRow.Next(instruction).IsStloc());
        drawRow.After(nameMade, Jumps.SkipNewCode, new[]
        {
            Instruction.Create(OpCodes.Dup),
            Instruction.Create(OpCodes.Dup),
            Instruction.Create(OpCodes.Ldvirtftn, text.SetText),
            Instruction.Create(OpCodes.Newobj, newRename),
            Instruction.Create(OpCodes.Call, nameDrawn),
        });
    }

    // neki writes "rank > 0 ? <rank text> : score.player", so the name is where that check jumps to.
    private static Instruction NameWithoutRank(WovenMethod drawRow, Instruction rankText)
    {
        Instruction rankCheck = drawRow.Code
            .TakeWhile(instruction => instruction != rankText)
            .Where((instruction, index) => index >= 2
                && instruction.OpCode.Code is Code.Ble or Code.Ble_S
                && drawRow.Code[index - 1].IsLdcI4()
                && drawRow.Code[index - 2].IsLdarg())
            .Last();
        Instruction score = (Instruction)rankCheck.Operand;
        Instruction name = drawRow.Next(score);
        bool shapeKnown = score.OpCode == OpCodes.Ldarg_1
            && name.OpCode == OpCodes.Ldfld
            && ((IField)name.Operand).FieldSig.Type.ElementType == ElementType.String;
        return shapeKnown ? name : throw new PatchException("The personal best without a rank has an unknown shape.");
    }

    private static IField TotalOfMap(WovenMethod drawRow, Instruction rankText)
    {
        return (IField)drawRow.Code
            .SkipWhile(instruction => instruction != rankText)
            .FirstMatch(instruction => instruction.OpCode == OpCodes.Ldfld)
            .Operand;
    }
}
