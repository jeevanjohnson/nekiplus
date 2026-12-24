using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// Where neki asks its server for a global rank, and where it saves the best rank of a profile.
public sealed class RankServerParts
{
    private const string ServerAddress = "https://scores.nekiak.com{0}/rank?pp={1}";
    private const string BestRankFile = "neki.peaks.json";

    public required MethodDef AskServer { get; init; }
    public required MethodDef Asker { get; init; }
    public required Instruction ServerCall { get; init; }
    public required MethodDef RankShown { get; init; }
    public required Instruction RankToSave { get; init; }
    public required IField PpOfProfile { get; init; }

    public static RankServerParts Find(ModuleDefMD module)
    {
        MethodDef askServer = ModuleSearch.MethodsWithBodies(module)
            .Only(method => ModuleSearch.LoadsString(method, ServerAddress));
        (MethodDef asker, Instruction serverCall) = ModuleSearch.Single(
            CallsTo(module, askServer), "rank server call");
        MethodDef saveBest = FindSaveBest(module);
        (MethodDef shown, Instruction rank) = ModuleSearch.Single(
            CallsTo(module, saveBest)
                .Select(call => (call.Method, Rank: FindRankArgument(call.Method)))
                .Where(call => call.Rank != null)
                .Select(call => (call.Method, call.Rank!)),
            "best rank save");
        return new RankServerParts
        {
            AskServer = askServer,
            Asker = asker,
            ServerCall = serverCall,
            RankShown = shown,
            RankToSave = rank,
            PpOfProfile = FindPp(shown),
        };
    }

    private static IEnumerable<(MethodDef Method, Instruction Call)> CallsTo(ModuleDefMD module, MethodDef target)
    {
        return ModuleSearch.MethodsWithBodies(module)
            .SelectMany(method => method.Body.Instructions
                .Where(instruction => instruction.OpCode == OpCodes.Call && instruction.Operand == target)
                .Select(instruction => (method, instruction)));
    }

    // Takes a profile, a rank and an accuracy.
    private static MethodDef FindSaveBest(ModuleDefMD module)
    {
        TypeDef home = ModuleSearch.MethodsWithBodies(module)
            .Where(method => method.IsStatic && method.MethodSig.Params.Count == 0)
            .Only(method => method.Name == "get_FilePath" && ModuleSearch.LoadsString(method, BestRankFile))
            .DeclaringType;
        return home.Methods.Only(method => method.IsStatic
            && method.ReturnType.ElementType == ElementType.Void
            && method.MethodSig.Params.Select(parameter => parameter.ElementType)
                .SequenceEqual(new[] { ElementType.String, ElementType.I4, ElementType.R8 }));
    }

    // The method that shows a new rank gets it as its second argument, and saves it right after the profile's name.
    private static Instruction? FindRankArgument(MethodDef method)
    {
        IList<Instruction> body = method.Body.Instructions;
        return Enumerable.Range(1, body.Count - 2)
            .Where(index => body[index].OpCode == OpCodes.Ldarg_1)
            .Where(index => body[index - 1].OpCode == OpCodes.Call && body[index + 1].OpCode == OpCodes.Ldarg_0)
            .Select(index => body[index])
            .SingleOrDefault();
    }

    // It first keeps the pp that the rank belongs to.
    private static IField FindPp(MethodDef rankShown)
    {
        IList<Instruction> body = rankShown.Body.Instructions;
        int store = Enumerable.Range(2, body.Count - 2)
            .Only(index => body[index].OpCode == OpCodes.Stsfld
                && body[index - 1].OpCode == OpCodes.Ldfld
                && body[index - 2].OpCode == OpCodes.Ldarg_0
                && ((IField)body[index - 1].Operand).FieldSig.Type.ElementType == ElementType.R8);
        return (IField)body[store - 1].Operand;
    }
}
