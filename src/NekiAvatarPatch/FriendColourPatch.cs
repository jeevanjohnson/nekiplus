using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// Turns neki's switched-off friend colour check into a real one.
public static class FriendColourPatch
{
    public static void Apply(
        Weaver weaver,
        SongSelectParts songSelect,
        RowParts row,
        NekiHelpers helpers,
        NekiSetting rankingFriends)
    {
        IMethod shows = weaver.Runtime("FriendColour", "Shows");
        weaver.Into(row.DrawRow).Before(row.FriendColourCheck, Jumps.SkipNewCode, new[]
        {
            Instruction.Create(OpCodes.Pop),
            Instruction.Create(OpCodes.Ldsfld, rankingFriends.Field),
            Instruction.Create(OpCodes.Call, rankingFriends.Read),
            Instruction.Create(OpCodes.Ldsfld, songSelect.RankingSetting),
            Instruction.Create(OpCodes.Callvirt, songSelect.RankingSettingGet),
            Instruction.Create(OpCodes.Call, helpers.ProfileStore),
            Instruction.Create(OpCodes.Call, helpers.Profile),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Call, shows),
        });
    }
}
