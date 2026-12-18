using dnlib.DotNet;

namespace NekiAvatarPatch;

public sealed class RuntimeCalls
{
    private RuntimeCalls(ModuleDefMD module, ModuleDefMD runtime)
    {
        PpTwin = GameRuntime.Method(module, runtime, "RankingChoice", "PpTwin");
        IsPp = GameRuntime.Method(module, runtime, "RankingChoice", "IsPp");
        Base = GameRuntime.Method(module, runtime, "RankingChoice", "Base");
        Shown = GameRuntime.Method(module, runtime, "RankingChoice", "Shown");
        GivesPp = GameRuntime.Method(module, runtime, "MapStatus", "GivesPp");
        PpOrderApplies = GameRuntime.Method(module, runtime, "PpOrder", "Applies");
        PpOrderArrange = GameRuntime.Method(module, runtime, "PpOrder", "Arrange");
        PpOrderNote = GameRuntime.Method(module, runtime, "PpOrder", "Note");
        RowScoreLine = GameRuntime.Method(module, runtime, "RowText", "ScoreLine");
        RowSideText = GameRuntime.Method(module, runtime, "RowText", "SideText");
        SectionsWithLast = GameRuntime.Method(module, runtime, "Sections", "WithLast");
    }

    public IMethod PpTwin { get; }
    public IMethod IsPp { get; }
    public IMethod Base { get; }
    public IMethod Shown { get; }
    public IMethod GivesPp { get; }
    public IMethod PpOrderApplies { get; }
    public IMethod PpOrderArrange { get; }
    public IMethod PpOrderNote { get; }
    public IMethod RowScoreLine { get; }
    public IMethod RowSideText { get; }
    public IMethod SectionsWithLast { get; }

    public static RuntimeCalls Import(ModuleDefMD module, ModuleDefMD runtime)
    {
        return new RuntimeCalls(module, runtime);
    }

    public static IMethod ForType(IMethod genericMethod, TypeDef typeArgument)
    {
        GenericInstMethodSig instance = new GenericInstMethodSig(typeArgument.ToTypeSig());
        return new MethodSpecUser((IMethodDefOrRef)genericMethod, instance);
    }
}
