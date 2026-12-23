using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// neki's Global Ranking fetch: it asks the osu! API client on a background thread,
// reads the answer into score lines and hands them back on the game thread.
public sealed class OnlineFetchParts
{
    private const string FetchNotice = "Online ranking for beatmap ";
    private const string TokenUrl = "https://osu.ppy.sh/oauth/token";
    private const string ApiGetName = "Get";
    private const string ScheduleName = "Schedule";
    private const string UsernameKey = "Username";
    private const string ProfileStoreName = "neki.profile";

    public required MethodDef Fetch { get; init; }
    public required Local Closure { get; init; }
    public required Instruction AfterModsStored { get; init; }
    public required IField BeatmapIdOfQuestion { get; init; }
    public required IField ModeOfQuestion { get; init; }
    public required IField ModsOfQuestion { get; init; }
    public required IField DoneOfQuestion { get; init; }
    public required IField BeatmapIdOfMap { get; init; }
    public required TypeDef ApiClient { get; init; }
    public required MethodDef ApiGet { get; init; }
    public required MethodDef ReadAnswer { get; init; }
    public required MethodDef ModNames { get; init; }
    public required IField Scheduler { get; init; }
    public required IMethod Schedule { get; init; }
    public required IMethod NewGameCallback { get; init; }
    public required IField UsernameSetting { get; init; }
    public required IMethod UsernameRead { get; init; }
    public required IMethod DataFilePath { get; init; }

    public static OnlineFetchParts Find(ModuleDefMD module)
    {
        MethodDef fetch = FindFetch(module);
        IList<Instruction> body = fetch.Body.Instructions;
        Instruction modsStored = StoreOf(body, "mods");
        TypeDef apiClient = FindApiClient(module);
        IField usernameSetting = FindUsernameSetting(module);

        return new OnlineFetchParts
        {
            Fetch = fetch,
            Closure = body[1].GetLocal(fetch.Body.Variables)
                ?? throw new PatchException("The online fetch has an unknown shape."),
            AfterModsStored = body[body.IndexOf(modsStored) + 1],
            BeatmapIdOfQuestion = (IField)StoreOf(body, "beatmapId").Operand,
            ModeOfQuestion = (IField)StoreOf(body, "mode").Operand,
            ModsOfQuestion = (IField)modsStored.Operand,
            DoneOfQuestion = (IField)StoreOf(body, "done").Operand,
            BeatmapIdOfMap = FindBeatmapId(fetch),
            ApiClient = apiClient,
            ApiGet = FindApiGet(apiClient),
            ReadAnswer = FindReadAnswer(fetch.DeclaringType),
            ModNames = FindModNames(fetch.DeclaringType),
            Scheduler = FindScheduleCall(fetch.DeclaringType, out IMethod schedule, out IMethod newCallback),
            Schedule = schedule,
            NewGameCallback = newCallback,
            UsernameSetting = usernameSetting,
            UsernameRead = FindSettingRead(module, usernameSetting),
            DataFilePath = FindDataFilePath(module),
        };
    }

    public static MethodDef FindFetch(ModuleDefMD module)
    {
        IEnumerable<MethodDef> candidates = ModuleSearch.MethodsWithBodies(module)
            .Where(method => method.IsStatic && method.MethodSig.Params.Count == 4)
            .Where(method => method.MethodSig.Params[3].FullName.StartsWith("System.Action`3", StringComparison.Ordinal))
            .Where(method => method.Body.Instructions.Any(instruction =>
                instruction.OpCode == OpCodes.Ldstr
                && ((string)instruction.Operand).StartsWith(FetchNotice, StringComparison.Ordinal)));
        return ModuleSearch.Single(candidates, "online ranking fetch");
    }

    // The map's online id is read right before the fetch keeps it.
    public static IField FindBeatmapId(MethodDef fetch)
    {
        IList<Instruction> body = fetch.Body.Instructions;
        return (IField)body[body.IndexOf(StoreOf(body, "beatmapId")) - 1].Operand;
    }

    // The fetch keeps what it asks for in a closure whose field names the compiler left readable.
    private static Instruction StoreOf(IList<Instruction> body, string name)
    {
        return ModuleSearch.Single(
            body.Where(instruction => instruction.OpCode == OpCodes.Stfld
                && instruction.Operand is IField { Name.String: var stored }
                && stored == name),
            $"online fetch '{name}'");
    }

    private static TypeDef FindApiClient(ModuleDefMD module)
    {
        IEnumerable<TypeDef> candidates = module.GetTypes()
            .Where(type => type.Methods.Any(method => method.HasBody && ModuleSearch.LoadsString(method, TokenUrl)));
        return ModuleSearch.Single(candidates, "osu! API client");
    }

    private static MethodDef FindApiGet(TypeDef apiClient)
    {
        IEnumerable<MethodDef> candidates = apiClient.Methods
            .Where(method => method.IsStatic && method.Name == ApiGetName)
            .Where(method => method.ReturnType.ElementType == ElementType.String)
            .Where(method => method.MethodSig.Params.Count == 2
                && method.MethodSig.Params.All(parameter => parameter.ElementType == ElementType.String));
        return ModuleSearch.Single(candidates, "osu! API get");
    }

    private static MethodDef FindReadAnswer(TypeDef fetchType)
    {
        IEnumerable<MethodDef> candidates = fetchType.Methods
            .Where(method => method.IsStatic && method.HasBody)
            .Where(method => method.ReturnType.FullName == "System.Collections.Generic.List`1<System.String>")
            .Where(method => method.MethodSig.Params.Count == 2
                && method.MethodSig.Params[0].ElementType == ElementType.String
                && method.MethodSig.Params[1].ElementType == ElementType.ByRef);
        return ModuleSearch.Single(candidates, "online answer reader");
    }

    private static MethodDef FindModNames(TypeDef fetchType)
    {
        IEnumerable<MethodDef> candidates = fetchType.Methods
            .Where(method => method.IsStatic && method.HasBody)
            .Where(method => method.ReturnType.FullName == "System.String[]")
            .Where(method => method.MethodSig.Params.Count == 1
                && method.MethodSig.Params[0].ToTypeDefOrRef().ResolveTypeDef()?.IsEnum == true);
        return ModuleSearch.Single(candidates, "mod names");
    }

    private static IField FindScheduleCall(TypeDef fetchType, out IMethod schedule, out IMethod newCallback)
    {
        List<(IField Scheduler, IMethod Schedule, IMethod NewCallback)> calls = fetchType.NestedTypes
            .SelectMany(nested => nested.Methods)
            .Where(method => method.HasBody)
            .SelectMany(method => ScheduleCalls(method.Body.Instructions))
            .GroupBy(call => call.Schedule.FullName)
            .Select(group => group.First())
            .ToList();
        (IField Scheduler, IMethod Schedule, IMethod NewCallback) found = ModuleSearch.Single(calls, "game thread schedule");
        schedule = found.Schedule;
        newCallback = found.NewCallback;
        return found.Scheduler;
    }

    private static IEnumerable<(IField Scheduler, IMethod Schedule, IMethod NewCallback)> ScheduleCalls(
        IList<Instruction> body)
    {
        for (int index = 4; index < body.Count; index++)
        {
            bool isSchedule = body[index].OpCode == OpCodes.Callvirt
                && body[index].Operand is IMethod { Name.String: ScheduleName } method
                && method.MethodSig.Params.Count == 2;
            bool shapeKnown = isSchedule
                && body[index - 1].OpCode == OpCodes.Ldc_I4_0
                && body[index - 2].OpCode == OpCodes.Newobj
                && body[index - 3].OpCode == OpCodes.Ldftn
                && body[index - 5].OpCode == OpCodes.Ldsfld;
            if (shapeKnown)
            {
                yield return ((IField)body[index - 5].Operand, (IMethod)body[index].Operand, (IMethod)body[index - 2].Operand);
            }
        }
    }

    private static IField FindUsernameSetting(ModuleDefMD module)
    {
        IEnumerable<IField> candidates = ModuleSearch.MethodsWithBodies(module)
            .SelectMany(method => FollowingStores(method.Body.Instructions, UsernameKey))
            .GroupBy(field => field.FullName)
            .Select(group => group.First());
        return ModuleSearch.Single(candidates, "username setting");
    }

    private static IEnumerable<IField> FollowingStores(IList<Instruction> body, string key)
    {
        for (int index = 0; index + 3 < body.Count; index++)
        {
            bool isKey = body[index].OpCode == OpCodes.Ldstr && (string)body[index].Operand == key;
            if (isKey && body[index + 2].OpCode == OpCodes.Call && body[index + 3].OpCode == OpCodes.Stsfld)
            {
                yield return (IField)body[index + 3].Operand;
            }
        }
    }

    private static IMethod FindSettingRead(ModuleDefMD module, IField setting)
    {
        IEnumerable<IMethod> candidates = ModuleSearch.MethodsWithBodies(module)
            .SelectMany(method => method.Body.Instructions.Zip(method.Body.Instructions.Skip(1)))
            .Where(pair => pair.First.OpCode == OpCodes.Ldsfld && pair.First.Operand == setting)
            .Where(pair => pair.Second.Operand is IMethod { Name.String: "GetValue" })
            .Select(pair => (IMethod)pair.Second.Operand)
            .GroupBy(method => method.FullName)
            .Select(group => group.First());
        return ModuleSearch.Single(candidates, "username read");
    }

    // neki's profile store getter is just: ldstr "neki.profile"; call <data file path>; ret.
    private static IMethod FindDataFilePath(ModuleDefMD module)
    {
        IEnumerable<IMethod> candidates = ModuleSearch.MethodsWithBodies(module)
            .Select(method => method.Body.Instructions)
            .Where(body => body.Count == 3
                && body[0].OpCode == OpCodes.Ldstr
                && (string)body[0].Operand == ProfileStoreName
                && body[1].OpCode == OpCodes.Call
                && body[2].OpCode == OpCodes.Ret)
            .Select(body => (IMethod)body[1].Operand)
            .GroupBy(method => method.FullName)
            .Select(group => group.First());
        return ModuleSearch.Single(candidates, "data file path");
    }
}
