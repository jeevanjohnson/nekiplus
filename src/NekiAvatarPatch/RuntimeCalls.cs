using dnlib.DotNet;

namespace NekiAvatarPatch;

public sealed class RuntimeCalls
{
    public RuntimeCalls(Weaver weaver)
    {
        FetchedAs = weaver.Runtime("RankingChoice", "FetchedAs");
        ProfileTag = weaver.Runtime("ProfileBoards", "Tag");
        PpOrderArrange = weaver.Runtime("PpOrder", "Arrange");
        NoteUnderRows = weaver.Runtime("LeaderboardNote", "UnderRows");
        NoteWhenEmpty = weaver.Runtime("LeaderboardNote", "WhenEmpty");
        RowScoreLine = weaver.Runtime("RowText", "ScoreLine");
        RowSideText = weaver.Runtime("RowText", "SideText");
        SectionsWithLast = weaver.Runtime("Sections", "WithLast");
        WithLogoButton = weaver.Runtime("Rendering.Ui.ClientHost", "WithLogoButton");
        PoolClear = weaver.Runtime("PersonalBestPool", "Clear");
        PoolAdd = weaver.Runtime("PersonalBestPool", "Add");
        PoolOf = weaver.Runtime("PersonalBestPool", "Of");
        PersonalBestShow = weaver.Runtime("PersonalBest", "Show");
        WantsLocalPp = weaver.Runtime("PersonalBest", "WantsLocalPp");
    }

    public IMethod FetchedAs { get; }
    public IMethod ProfileTag { get; }
    public IMethod PpOrderArrange { get; }
    public IMethod NoteUnderRows { get; }
    public IMethod NoteWhenEmpty { get; }
    public IMethod RowScoreLine { get; }
    public IMethod RowSideText { get; }
    public IMethod SectionsWithLast { get; }
    public IMethod WithLogoButton { get; }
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
