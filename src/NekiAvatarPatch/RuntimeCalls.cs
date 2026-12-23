using dnlib.DotNet;

namespace NekiAvatarPatch;

public sealed class RuntimeCalls
{
    public RuntimeCalls(Weaver weaver)
    {
        Pick = weaver.Runtime("RankingChoice", "Pick");
        IsPp = weaver.Runtime("RankingChoice", "IsPp");
        IsFriend = weaver.Runtime("RankingChoice", "IsFriend");
        OnlyResorts = weaver.Runtime("RankingChoice", "OnlyResorts");
        FetchedAs = weaver.Runtime("RankingChoice", "FetchedAs");
        ProfileTag = weaver.Runtime("ProfileBoards", "Tag");
        MenuVisible = weaver.Runtime("RankingMenu", "Visible");
        HasLeaderboard = weaver.Runtime("MapStatus", "HasLeaderboard");
        MenuOffline = weaver.Runtime("RankingMenu", "Offline");
        MenuScope = weaver.Runtime("RankingMenu", "Scope");
        MenuScopeOf = weaver.Runtime("RankingMenu", "ScopeOf");
        MenuSort = weaver.Runtime("RankingMenu", "Sort");
        MenuCombine = weaver.Runtime("RankingMenu", "Combine");
        MenuOffersPp = weaver.Runtime("RankingMenu", "OffersPp");
        MenuOffersMods = weaver.Runtime("RankingMenu", "OffersMods");
        MenuOffersPpMods = weaver.Runtime("RankingMenu", "OffersPpMods");
        Base = weaver.Runtime("RankingChoice", "Base");
        Shown = weaver.Runtime("RankingChoice", "Shown");
        GivesPp = weaver.Runtime("MapStatus", "GivesPp");
        PpOrderArrange = weaver.Runtime("PpOrder", "Arrange");
        NoteUnderRows = weaver.Runtime("LeaderboardNote", "UnderRows");
        NoteWhenEmpty = weaver.Runtime("LeaderboardNote", "WhenEmpty");
        RowScoreLine = weaver.Runtime("RowText", "ScoreLine");
        RowSideText = weaver.Runtime("RowText", "SideText");
        SectionsWithLast = weaver.Runtime("Sections", "WithLast");
        PoolClear = weaver.Runtime("PersonalBestPool", "Clear");
        PoolAdd = weaver.Runtime("PersonalBestPool", "Add");
        PoolOf = weaver.Runtime("PersonalBestPool", "Of");
        PersonalBestShow = weaver.Runtime("PersonalBest", "Show");
        WantsLocalPp = weaver.Runtime("PersonalBest", "WantsLocalPp");
    }

    public IMethod Pick { get; }
    public IMethod IsPp { get; }
    public IMethod IsFriend { get; }
    public IMethod OnlyResorts { get; }
    public IMethod FetchedAs { get; }
    public IMethod ProfileTag { get; }
    public IMethod MenuVisible { get; }
    public IMethod HasLeaderboard { get; }
    public IMethod MenuOffline { get; }
    public IMethod MenuScope { get; }
    public IMethod MenuScopeOf { get; }
    public IMethod MenuSort { get; }
    public IMethod MenuCombine { get; }
    public IMethod MenuOffersPp { get; }
    public IMethod MenuOffersMods { get; }
    public IMethod MenuOffersPpMods { get; }
    public IMethod Base { get; }
    public IMethod Shown { get; }
    public IMethod GivesPp { get; }
    public IMethod PpOrderArrange { get; }
    public IMethod NoteUnderRows { get; }
    public IMethod NoteWhenEmpty { get; }
    public IMethod RowScoreLine { get; }
    public IMethod RowSideText { get; }
    public IMethod SectionsWithLast { get; }
    public IMethod PoolClear { get; }
    public IMethod PoolAdd { get; }
    public IMethod PoolOf { get; }
    public IMethod PersonalBestShow { get; }
    public IMethod WantsLocalPp { get; }

    public static IMethod ForType(IMethod genericMethod, TypeSig typeArgument)
    {
        GenericInstMethodSig instance = new GenericInstMethodSig(typeArgument);
        return new MethodSpecUser((IMethodDefOrRef)genericMethod, instance);
    }
}
