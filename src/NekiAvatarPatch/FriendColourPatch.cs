using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// Turns neki's switched-off friend colour check into a real one.
public static class FriendColourPatch
{
    public static void Apply(
        ModuleDefMD module,
        ModuleDefMD runtime,
        SongSelectParts songSelect,
        RowParts row,
        NekiHelpers helpers,
        NekiSetting rankingFriends)
    {
        IMethod shows = GameRuntime.Method(module, runtime, "FriendColour", "Shows");
        IList<Instruction> body = row.DrawRow.Body.Instructions;
        RankingDropdownPatch.InsertBefore(body, row.FriendColourCheck, new[]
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
