using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

public sealed record NekiHelpers(
    MethodDef Calls,
    MethodDef Profile,
    MethodDef ProfileStore,
    MethodDef ReloadLeaderboard);

// Small static methods inside neki that hand its API client, settings and game thread to the runtime.
public static class NekiHelpersPatch
{
    public const string ApiGetName = "NekiPlusGet";
    public const string CallsName = "NekiPlusCalls";
    public const string ProfileName = "NekiPlusProfile";
    public const string ProfileStoreName = "NekiPlusProfileStore";
    public const string RedrawName = "NekiPlusRedrawLeaderboard";
    public const string ReloadName = "NekiPlusReloadLeaderboard";

    private const string EmptyScores = "{\"scores\":[]}";
    private const string ProfileStoreFile = "neki.profile";

    public static NekiHelpers Apply(
        ModuleDefMD module,
        ModuleDefMD runtime,
        OnlineFetchParts fetch,
        SongSelectParts songSelect,
        PersonalBestParts best,
        FieldDef ppByScoreId)
    {
        TypeDef home = fetch.Fetch.DeclaringType;
        MethodDef redraw = AddRefresh(module, songSelect, best, RedrawName, OpCodes.Ldc_I4_1);
        return new NekiHelpers(
            AddCalls(module, runtime, fetch, redraw, ppByScoreId),
            AddProfile(module, fetch, home),
            AddProfileStore(module, fetch, home),
            AddRefresh(module, songSelect, best, ReloadName, OpCodes.Ldc_I4_0));
    }

    private static MethodDef NewStatic(string name, MethodSig signature)
    {
        MethodAttributes attributes = MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig;
        return new MethodDefUser(name, signature, attributes) { Body = new CilBody { InitLocals = true } };
    }

    private static MethodDef Add(TypeDef home, MethodDef method, IEnumerable<Instruction> instructions)
    {
        foreach (Instruction instruction in instructions)
        {
            method.Body.Instructions.Add(instruction);
        }
        home.Methods.Add(method);
        return method;
    }

    // Friend requests go through neki's own client and share its token, but skip its one-a-second gate:
    // the runtime paces them itself, several at once.
    private static MethodDef AddApiGet(ModuleDefMD module, OnlineFetchParts fetch)
    {
        FieldDef skipGate = AddSkipGate(module, fetch);
        MethodSig signature = MethodSig.CreateStatic(module.CorLibTypes.String, module.CorLibTypes.String);
        MethodDef get = NewStatic(ApiGetName, signature);
        Local answer = new Local(module.CorLibTypes.String);
        get.Body.Variables.Add(answer);
        Instruction tryStart = Instruction.Create(OpCodes.Ldarg_0);
        Instruction finallyStart = Instruction.Create(OpCodes.Ldc_I4_0);
        Instruction end = Instruction.Create(OpCodes.Ldloc, answer);
        Add(fetch.ApiClient, get, new[]
        {
            Instruction.Create(OpCodes.Ldc_I4_1),
            Instruction.Create(OpCodes.Stsfld, skipGate),
            tryStart,
            Instruction.Create(OpCodes.Ldstr, EmptyScores),
            Instruction.Create(OpCodes.Call, fetch.ApiGet),
            Instruction.Create(OpCodes.Stloc, answer),
            Instruction.Create(OpCodes.Leave, end),
            finallyStart,
            Instruction.Create(OpCodes.Stsfld, skipGate),
            Instruction.Create(OpCodes.Endfinally),
            end,
            Instruction.Create(OpCodes.Ret),
        });
        get.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Finally)
        {
            TryStart = tryStart,
            TryEnd = finallyStart,
            HandlerStart = finallyStart,
            HandlerEnd = end,
        });
        return get;
    }

    // A per-thread flag, so neki's own requests on other threads still wait at the gate.
    private static FieldDef AddSkipGate(ModuleDefMD module, OnlineFetchParts fetch)
    {
        FieldDef skipGate = new FieldDefUser(
            "NekiPlusSkipGate",
            new FieldSig(module.CorLibTypes.Boolean),
            FieldAttributes.Private | FieldAttributes.Static);
        TypeRef threadStatic = new TypeRefUser(module, "System", "ThreadStaticAttribute", module.CorLibTypes.AssemblyRef);
        MemberRef constructor = new MemberRefUser(
            module, ".ctor", MethodSig.CreateInstance(module.CorLibTypes.Void), threadStatic);
        skipGate.CustomAttributes.Add(new CustomAttribute(constructor));
        fetch.ApiClient.Fields.Add(skipGate);

        IList<Instruction> body = fetch.ApiGet.Body.Instructions;
        Instruction gateCall = FindGateCall(fetch);
        Instruction afterGate = body[body.IndexOf(gateCall) + 1];
        RankingDropdownPatch.InsertBeforeTarget(body, gateCall, new[]
        {
            Instruction.Create(OpCodes.Ldsfld, skipGate),
            Instruction.Create(OpCodes.Brtrue, afterGate),
        });
        return skipGate;
    }

    // The gate is the one call in neki's Get whose method sleeps.
    private static Instruction FindGateCall(OnlineFetchParts fetch)
    {
        IEnumerable<Instruction> matches = fetch.ApiGet.Body.Instructions
            .Where(instruction => instruction.OpCode == OpCodes.Call)
            .Where(instruction => instruction.Operand is MethodDef { HasBody: true } called
                && called.MethodSig.Params.Count == 0
                && called.Body.Instructions.Any(inner => inner.Operand is IMethod { Name.String: "Sleep" }));
        return ModuleSearch.Single(matches, "osu! API request gate");
    }

    private static MethodDef AddReadAnswer(ModuleDefMD module, OnlineFetchParts fetch, TypeDef home)
    {
        TypeSig lines = fetch.ReadAnswer.MethodSig.RetType;
        MethodDef read = NewStatic("NekiPlusReadAnswer", MethodSig.CreateStatic(lines, module.CorLibTypes.String));
        Local total = new Local(module.CorLibTypes.Int32);
        read.Body.Variables.Add(total);
        return Add(home, read, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldloca, total),
            Instruction.Create(OpCodes.Call, fetch.ReadAnswer),
            Instruction.Create(OpCodes.Ret),
        });
    }

    private static MethodDef AddModNames(ModuleDefMD module, OnlineFetchParts fetch, TypeDef home)
    {
        TypeSig names = fetch.ModNames.MethodSig.RetType;
        MethodSig signature = MethodSig.CreateStatic(names, module.CorLibTypes.Int32);
        return Add(home, NewStatic("NekiPlusModNames", signature), new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, fetch.ModNames),
            Instruction.Create(OpCodes.Ret),
        });
    }

    private static MethodDef AddOnGameThread(ModuleDefMD module, OnlineFetchParts fetch, TypeDef home)
    {
        TypeSig action = ActionSig(module);
        MethodSig signature = MethodSig.CreateStatic(module.CorLibTypes.Void, action);
        IMethod invoke = new MemberRefUser(
            module, "Invoke", MethodSig.CreateInstance(module.CorLibTypes.Void), action.ToTypeDefOrRef());
        return Add(home, NewStatic("NekiPlusOnGameThread", signature), new[]
        {
            Instruction.Create(OpCodes.Ldsfld, fetch.Scheduler),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Dup),
            Instruction.Create(OpCodes.Ldvirtftn, invoke),
            Instruction.Create(OpCodes.Newobj, fetch.NewGameCallback),
            Instruction.Create(OpCodes.Ldc_I4_0),
            Instruction.Create(OpCodes.Callvirt, fetch.Schedule),
            Instruction.Create(OpCodes.Pop),
            Instruction.Create(OpCodes.Ret),
        });
    }

    private static MethodDef AddProfile(ModuleDefMD module, OnlineFetchParts fetch, TypeDef home)
    {
        MethodSig signature = MethodSig.CreateStatic(module.CorLibTypes.String);
        return Add(home, NewStatic(ProfileName, signature), new[]
        {
            Instruction.Create(OpCodes.Ldsfld, fetch.UsernameSetting),
            Instruction.Create(OpCodes.Callvirt, fetch.UsernameRead),
            Instruction.Create(OpCodes.Ret),
        });
    }

    private static MethodDef AddProfileStore(ModuleDefMD module, OnlineFetchParts fetch, TypeDef home)
    {
        MethodSig signature = MethodSig.CreateStatic(module.CorLibTypes.String);
        return Add(home, NewStatic(ProfileStoreName, signature), new[]
        {
            Instruction.Create(OpCodes.Ldstr, ProfileStoreFile),
            Instruction.Create(OpCodes.Call, fetch.DataFilePath),
            Instruction.Create(OpCodes.Ret),
        });
    }

    // Redraw shows the scores neki has, for answers that arrive when neki no longer waits for them.
    // Reload also asks online again when neki has none.
    private static MethodDef AddRefresh(
        ModuleDefMD module,
        SongSelectParts songSelect,
        PersonalBestParts best,
        string name,
        OpCode onlyKeptScores)
    {
        TypeDef songSelectType = songSelect.SongSelect;
        MethodDef refresh = NewStatic(name, MethodSig.CreateStatic(module.CorLibTypes.Void));
        Instruction notShown = Instruction.Create(OpCodes.Pop);
        return Add(songSelectType, refresh, new[]
        {
            Instruction.Create(OpCodes.Ldsfld, CurrentScreen(best)),
            Instruction.Create(OpCodes.Isinst, songSelectType),
            Instruction.Create(OpCodes.Dup),
            Instruction.Create(OpCodes.Brfalse, notShown),
            Instruction.Create(onlyKeptScores),
            Instruction.Create(OpCodes.Call, songSelect.Refresh),
            Instruction.Create(OpCodes.Ret),
            notShown,
            Instruction.Create(OpCodes.Ret),
        });
    }

    // neki's local pp callback starts by checking that the song select is the screen on show.
    private static IField CurrentScreen(PersonalBestParts best)
    {
        IList<Instruction> body = best.LocalPpReady.Body.Instructions;
        IEnumerable<IField> candidates = Enumerable.Range(0, body.Count - 1)
            .Where(index => body[index].OpCode == OpCodes.Ldsfld && body[index + 1].OpCode == OpCodes.Ldarg_0)
            .Select(index => (IField)body[index].Operand);
        return ModuleSearch.Single(candidates, "current screen");
    }

    private static MethodDef AddCalls(
        ModuleDefMD module,
        ModuleDefMD runtime,
        OnlineFetchParts fetch,
        MethodDef redraw,
        FieldDef ppByScoreId)
    {
        IMethod newCalls = GameRuntime.Method(module, runtime, "NekiCalls", ".ctor");
        MethodSig signature = MethodSig.CreateStatic(newCalls.DeclaringType.ToTypeSig());
        TypeDef home = fetch.Fetch.DeclaringType;
        MethodDef apiGet = AddApiGet(module, fetch);
        MethodDef read = AddReadAnswer(module, fetch, home);
        MethodDef modNames = AddModNames(module, fetch, home);
        MethodDef onGameThread = AddOnGameThread(module, fetch, home);
        IList<TypeSig> parameters = newCalls.MethodSig.Params;

        List<Instruction> body = new List<Instruction>();
        body.AddRange(NewDelegate(module, apiGet, parameters[0]));
        body.AddRange(NewDelegate(module, read, parameters[1]));
        body.AddRange(NewDelegate(module, modNames, parameters[2]));
        body.AddRange(NewDelegate(module, onGameThread, parameters[3]));
        body.AddRange(NewDelegate(module, redraw, parameters[4]));
        body.Add(Instruction.Create(OpCodes.Ldsfld, ppByScoreId));
        body.Add(Instruction.Create(OpCodes.Newobj, newCalls));
        body.Add(Instruction.Create(OpCodes.Ret));
        return Add(home, NewStatic(CallsName, signature), body);
    }

    private static IEnumerable<Instruction> NewDelegate(ModuleDefMD module, MethodDef target, TypeSig delegateType)
    {
        MethodSig constructor = MethodSig.CreateInstance(
            module.CorLibTypes.Void, module.CorLibTypes.Object, module.CorLibTypes.IntPtr);
        IMethod newDelegate = new MemberRefUser(
            module, ".ctor", constructor, delegateType.ToTypeDefOrRef());
        return new[]
        {
            Instruction.Create(OpCodes.Ldnull),
            Instruction.Create(OpCodes.Ldftn, target),
            Instruction.Create(OpCodes.Newobj, newDelegate),
        };
    }

    private static TypeSig ActionSig(ModuleDefMD module)
    {
        TypeRef action = new TypeRefUser(module, "System", "Action", module.CorLibTypes.AssemblyRef);
        return new ClassSig(action);
    }
}
