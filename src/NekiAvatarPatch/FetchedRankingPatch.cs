using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// neki reuses a map's online scores when they were fetched for the ranking now picked.
// Friend boards and profiles are tagged apart, so moving between maps never shows a Global list as a Friend one,
// or one profile's list to another.
public static class FetchedRankingPatch
{
    public static void Apply(
        Weaver weaver,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        NekiHelpers helpers,
        NekiSetting rankingByPp,
        NekiSetting rankingFriends)
    {
        TypeDef map = leaderboard.CurrentMap.MethodSig.RetType.ToTypeDefOrRef().ResolveTypeDefThrow();
        IList<Instruction> refresh = songSelect.Refresh.Body.Instructions;
        WovenMethod refreshCode = weaver.Into(songSelect.Refresh);
        Instruction compared = FindComparedRanking(refresh, songSelect, map);
        IField fetchedRanking = (IField)refreshCode.Previous(refreshCode.Previous(compared)).Operand;

        refreshCode.After(compared, Jumps.SkipNewCode, Tag(runtime, helpers, rankingByPp, rankingFriends));
        foreach (MethodDef method in map.Methods.Where(method => method.HasBody))
        {
            IList<Instruction> body = method.Body.Instructions;
            List<Instruction> stores = body
                .Where(instruction => instruction.OpCode == OpCodes.Stfld && instruction.Operand == fetchedRanking)
                .Where(instruction => body[body.IndexOf(instruction) - 1].IsLdarg())
                .ToList();
            foreach (Instruction store in stores)
            {
                weaver.Into(method).Before(
                    store, Jumps.SkipNewCode, Tag(runtime, helpers, rankingByPp, rankingFriends));
            }
        }
    }

    private static Instruction[] Tag(
        RuntimeCalls runtime,
        NekiHelpers helpers,
        NekiSetting rankingByPp,
        NekiSetting rankingFriends)
    {
        return new[]
        {
            Instruction.Create(OpCodes.Ldsfld, rankingByPp.Field),
            Instruction.Create(OpCodes.Call, rankingByPp.Read),
            Instruction.Create(OpCodes.Ldsfld, rankingFriends.Field),
            Instruction.Create(OpCodes.Call, rankingFriends.Read),
            Instruction.Create(OpCodes.Call, runtime.FetchedAs),
            Instruction.Create(OpCodes.Call, helpers.Profile),
            Instruction.Create(OpCodes.Call, runtime.ProfileTag),
        };
    }

    // map.fetchedRanking == ranking setting: the read of the setting, right before the compare.
    private static Instruction FindComparedRanking(IList<Instruction> refresh, SongSelectParts songSelect, TypeDef map)
    {
        IEnumerable<Instruction> matches = Enumerable.Range(2, refresh.Count - 3)
            .Where(index => refresh[index].Operand is IMethod read
                && read.FullName == songSelect.RankingSettingGet.FullName)
            .Where(index => refresh[index - 1].Operand is IField setting
                && setting.FullName == songSelect.RankingSetting.FullName)
            .Where(index => refresh[index - 2].OpCode == OpCodes.Ldfld
                && ((IField)refresh[index - 2].Operand).DeclaringType.ResolveTypeDef() == map)
            .Where(index => refresh[index + 1].OpCode.Code is Code.Beq or Code.Beq_S or Code.Bne_Un or Code.Bne_Un_S)
            .Select(index => refresh[index]);
        return ModuleSearch.Single(matches, "fetched ranking compare");
    }
}
