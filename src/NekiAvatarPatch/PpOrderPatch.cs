using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

public static class PpOrderPatch
{
    public static Instruction Apply(
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        NekiSetting setting,
        FieldDef ppByScoreId)
    {
        IList<Instruction> refresh = songSelect.Refresh.Body.Instructions;
        Instruction stored = refresh[leaderboard.ScoresStored];
        List<Instruction> arrange = Arrange(runtime, songSelect, leaderboard, setting, ppByScoreId);
        RankingDropdownPatch.InsertAfter(refresh, stored, arrange);
        return arrange[arrange.Count - 1];
    }

    // The leaderboard draws from its shown list, so the pp order goes there and neki's own list keeps score order.
    private static List<Instruction> Arrange(
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        NekiSetting setting,
        FieldDef ppByScoreId)
    {
        IMethod arrange = RuntimeCalls.ForType(runtime.PpOrderArrange, leaderboard.ScoreType);
        List<Instruction> instructions = new List<Instruction>
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, leaderboard.ShownScores),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, leaderboard.ShownPp),
            Instruction.Create(OpCodes.Ldsfld, ppByScoreId),
        };
        instructions.AddRange(PpOrderInputs(songSelect, leaderboard, setting));
        instructions.Add(Instruction.Create(OpCodes.Call, arrange));
        instructions.Add(Instruction.Create(OpCodes.Stfld, leaderboard.ShownScores));
        return instructions;
    }

    public static List<Instruction> PpOrderInputs(
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        NekiSetting setting)
    {
        return new List<Instruction>
        {
            Instruction.Create(OpCodes.Ldsfld, setting.Field),
            Instruction.Create(OpCodes.Call, setting.Read),
            Instruction.Create(OpCodes.Ldsfld, songSelect.RankingSetting),
            Instruction.Create(OpCodes.Callvirt, songSelect.RankingSettingGet),
            Instruction.Create(OpCodes.Call, leaderboard.CurrentMap),
            Instruction.Create(OpCodes.Ldfld, leaderboard.MapStatus),
        };
    }
}
