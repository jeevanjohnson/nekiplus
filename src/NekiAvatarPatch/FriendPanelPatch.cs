using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

public sealed record FriendPanelTypes(TypeDef Profile, TypeDef Input);

public static class FriendPanelPatch
{
    public static FriendPanelTypes Apply(
        ModuleDefMD module, ModuleDefMD runtime, NekiHelpers helpers,
        RowParts row)
    {
        FriendPanelParts parts = FriendPanelParts.Find(module);
        AddTitle(parts);
        parts = parts with { Names = parts.Names.Concat(AvatarNames(row)).ToArray() };
        MethodDef lookup = AddLookup(module, parts);
        MethodDef profiles = FindProfiles(module);
        AddAttach(module, runtime, parts, helpers, lookup, profiles);
        AddDraw(module, runtime, parts);
        AddHint(runtime, module, parts);
        AddInput(runtime, module, parts);
        AddInputKeys(module, runtime, parts);
        AddLeave(runtime, module, parts);
        MethodDef open = AddOpen(module, runtime, parts);
        AddEmptyLinks(module, parts, open);
        return new FriendPanelTypes(parts.Screen,
            parts.Filter.FieldType.ToTypeDefOrRef().ResolveTypeDefThrow());
    }

    private static void AddTitle(FriendPanelParts parts)
    {
        TypeDef dialog = parts.Screen.BaseType.ResolveTypeDefThrow();
        FieldDef title = new FieldDefUser("NekiPlusTitleText",
            new FieldSig(parts.Screen.Module.Find(parts.Names[0], false).ToTypeSig()),
            FieldAttributes.Public);
        dialog.Fields.Add(title);
        MethodDef constructor = dialog.Methods.Single(method =>
            method.IsInstanceConstructor);
        IList<Instruction> body = constructor.Body.Instructions;
        int made = body.Select((instruction, index) => (instruction, index))
            .First(pair => pair.instruction.OpCode == OpCodes.Newobj
                && pair.instruction.Operand is IMethod called
                && called.DeclaringType.FullName == parts.Names[0]).index;
        Local local = body[made + 1].GetLocal(constructor.Body.Variables);
        RankingDropdownPatch.InsertAfter(body, body[made + 1], new[] {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldloc, local),
            Instruction.Create(OpCodes.Stfld, title),
        });
    }

    private static void AddInputKeys(
        ModuleDefMD module, ModuleDefMD runtime, FriendPanelParts parts)
    {
        MethodDef show = parts.Screen.Methods.Single(method =>
            method.Name == "Show");
        RankingDropdownPatch.InsertBeforeTarget(show.Body.Instructions,
            show.Body.Instructions.Last(), new[] {
                Instruction.Create(OpCodes.Ldarg_0),
                Instruction.Create(OpCodes.Ldarg_0),
                Instruction.Create(OpCodes.Ldfld, parts.Filter),
                Instruction.Create(OpCodes.Call, GameRuntime.Method(module,
                    runtime, "FriendPanelView", "RegisterInput")),
            });
        TypeDef input = parts.Filter.FieldType.ToTypeDefOrRef()
            .ResolveTypeDefThrow();
        MethodDef handle = input.Methods.Single(method =>
            method.Name == "HandleKey");
        Instruction original = handle.Body.Instructions[0];
        RankingDropdownPatch.InsertBefore(handle.Body.Instructions,
            original, new[] {
                Instruction.Create(OpCodes.Ldarg_0),
                Instruction.Create(OpCodes.Ldarg_2),
                Instruction.Create(OpCodes.Ldarg_3),
                Instruction.Create(OpCodes.Call, GameRuntime.Method(module,
                    runtime, "FriendPanelView", "HandleInputKey")),
                Instruction.Create(OpCodes.Brfalse, original),
                Instruction.Create(OpCodes.Ldc_I4_1),
                Instruction.Create(OpCodes.Ret),
            });
    }

    private static string[] AvatarNames(RowParts row)
    {
        TypeDef user = row.UserOfScore.FieldSig.Type.ToTypeDefOrRef()
            .ResolveTypeDefThrow();
        IMethod avatar = row.DrawRow.Body.Instructions
            .Select(instruction => instruction.Operand).OfType<IMethod>()
            .First(method => method.DeclaringType.FullName == user.FullName
                && method.MethodSig?.Params.Count == 2
                && method.MethodSig.Params[1].ElementType == ElementType.R4);
        return new[] { user.FullName, avatar.Name.String,
            avatar.MethodSig.Params[0].FullName };
    }

    private static MethodDef NewMethod(
        TypeDef home, string name, MethodSig signature)
    {
        MethodDef method = new MethodDefUser(name, signature,
            MethodAttributes.Assembly | MethodAttributes.Static
            | MethodAttributes.HideBySig)
        {
            Body = new CilBody(),
        };
        home.Methods.Add(method);
        return method;
    }

    private static MethodDef AddLookup(
        ModuleDefMD module, FriendPanelParts parts)
    {
        MethodDef native = ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(module).Where(method =>
                method.IsStatic
                && ModuleSearch.LoadsString(method,
                    "https://osu.ppy.sh/api/v2/users/@{0}/{1}")),
            "osu username lookup");
        MethodDef method = NewMethod(parts.Screen, "NekiPlusLookupFriend",
            MethodSig.CreateStatic(module.CorLibTypes.String,
                module.CorLibTypes.String));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ldstr, "osu"));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Call, native));
        method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        return method;
    }

    private static MethodDef FindProfiles(ModuleDefMD module)
    {
        TypeDef store = ModuleSearch.Single(module.GetTypes().Where(type =>
            type.Methods.Any(method => method.HasBody
                && ModuleSearch.LoadsString(method,
                    "The profile in use cannot be deleted."))),
            "profile store");
        return ModuleSearch.Single(store.Methods.Where(method =>
            method.IsStatic && method.MethodSig.Params.Count == 0
            && method.ReturnType.FullName ==
                "System.Collections.Generic.List`1<System.String>"),
            "profile names");
    }

    private static IEnumerable<Instruction> Delegate(
        ModuleDefMD module, MethodDef method, TypeSig type)
    {
        IMethod constructor = new MemberRefUser(module, ".ctor",
            MethodSig.CreateInstance(module.CorLibTypes.Void,
                module.CorLibTypes.Object, module.CorLibTypes.IntPtr),
            type.ToTypeDefOrRef());
        return new[] {
            Instruction.Create(OpCodes.Ldnull),
            Instruction.Create(OpCodes.Ldftn, method),
            Instruction.Create(OpCodes.Newobj, constructor),
        };
    }

    private static void AddAttach(
        ModuleDefMD module, ModuleDefMD runtime, FriendPanelParts parts,
        NekiHelpers helpers, MethodDef lookup, MethodDef profiles)
    {
        IMethod attach = GameRuntime.Method(module, runtime,
            "FriendPanelView", "Attach");
        MethodDef names = NewMethod(parts.Screen, "NekiPlusFriendPanelNames",
            MethodSig.CreateStatic(new SZArraySig(module.CorLibTypes.String)));
        List<Instruction> mapping = new() {
            Instruction.CreateLdcI4(parts.Names.Length),
            Instruction.Create(OpCodes.Newarr, module.CorLibTypes.String.TypeDefOrRef),
        };
        for (int index = 0; index < parts.Names.Length; index++)
        {
            mapping.Add(Instruction.Create(OpCodes.Dup));
            mapping.Add(Instruction.CreateLdcI4(index));
            mapping.Add(Instruction.Create(OpCodes.Ldstr, parts.Names[index]));
            mapping.Add(Instruction.Create(OpCodes.Stelem_Ref));
        }
        mapping.Add(Instruction.Create(OpCodes.Ret));
        foreach (Instruction instruction in mapping)
            names.Body.Instructions.Add(instruction);
        List<Instruction> body = new() {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, helpers.ProfileStore),
            Instruction.Create(OpCodes.Call, helpers.Profile),
            Instruction.Create(OpCodes.Call, helpers.Calls),
            Instruction.Create(OpCodes.Call, names),
        };
        body.AddRange(Delegate(module, lookup, attach.MethodSig.Params[5]));
        body.AddRange(Delegate(module, profiles, attach.MethodSig.Params[6]));
        body.Add(Instruction.Create(OpCodes.Call, attach));
        IList<Instruction> target = parts.Constructor.Body.Instructions;
        RankingDropdownPatch.InsertBeforeTarget(target, target.Last(), body);
    }

    private static void AddDraw(
        ModuleDefMD module, ModuleDefMD runtime, FriendPanelParts parts)
    {
        IList<Instruction> body = parts.Refresh.Body.Instructions;
        int cleared = body.Select((instruction, index) => (instruction, index))
            .Where(pair => pair.instruction.Operand is IMethod called
                && called.Name == "Clear").Take(2).Last().index;
        int prepared = Enumerable.Range(cleared + 1, body.Count - cleared - 1)
            .First(index => body[index].OpCode == OpCodes.Call
                && body[index].Operand is IMethod called
                && called.DeclaringType == parts.Screen);
        Instruction resume = body[prepared + 1];
        RankingDropdownPatch.InsertBefore(body, resume, new[] {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, GameRuntime.Method(module,
                runtime, "FriendPanelView", "Draw")),
            Instruction.Create(OpCodes.Brfalse, resume),
            Instruction.Create(OpCodes.Ret),
        });
    }

    private static void AddHint(
        ModuleDefMD runtime, ModuleDefMD module, FriendPanelParts parts)
    {
        IList<Instruction> body = parts.FilterHint.Body.Instructions;
        Instruction original = body[0];
        Instruction found = Instruction.Create(OpCodes.Ret);
        RankingDropdownPatch.InsertBefore(body, original, new[] {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, GameRuntime.Method(module,
                runtime, "FriendPanelView", "Hint")),
            Instruction.Create(OpCodes.Dup),
            Instruction.Create(OpCodes.Brtrue, found),
            Instruction.Create(OpCodes.Pop),
            Instruction.Create(OpCodes.Br, original),
            found,
        });
    }

    private static void AddInput(
        ModuleDefMD runtime, ModuleDefMD module, FriendPanelParts parts)
    {
        MethodDef key = parts.Screen.Methods.Single(method =>
            method.Name == "OnKeyDown");
        Instruction original = key.Body.Instructions[0];
        RankingDropdownPatch.InsertBefore(key.Body.Instructions,
            original, new[] {
                Instruction.Create(OpCodes.Ldarg_0),
                Instruction.Create(OpCodes.Ldarg_1),
                Instruction.Create(OpCodes.Box,
                    key.MethodSig.Params[0].ToTypeDefOrRef()),
                Instruction.Create(OpCodes.Call, GameRuntime.Method(module,
                    runtime, "FriendPanelView", "HandleKey")),
                Instruction.Create(OpCodes.Brfalse, original),
                Instruction.Create(OpCodes.Ldc_I4_1),
                Instruction.Create(OpCodes.Ret),
            });
        foreach (MethodDef callback in parts.Screen.Methods.Where(method =>
            method.HasBody && method.Name.String.Contains("<Show>")))
        {
            Instruction start = callback.Body.Instructions[0];
            string name = callback.Body.Instructions.Any(instruction =>
                instruction.Operand is IMethod called
                && called.FullName == parts.Refresh.FullName)
                ? "Filter" : "Focus";
            RankingDropdownPatch.InsertBefore(callback.Body.Instructions,
                start, new[] {
                    Instruction.Create(OpCodes.Ldarg_0),
                    Instruction.Create(OpCodes.Call, GameRuntime.Method(module,
                        runtime, "FriendPanelView", name)),
                    Instruction.Create(OpCodes.Brfalse, start),
                    Instruction.Create(OpCodes.Ret),
                });
        }
    }

    private static void AddLeave(
        ModuleDefMD runtime, ModuleDefMD module, FriendPanelParts parts)
    {
        List<MethodDef> callbacks = parts.Constructor.Body.Instructions
            .Where(instruction => instruction.OpCode == OpCodes.Ldftn)
            .Select(instruction => ((IMethod)instruction.Operand)
                .ResolveMethodDefThrow()).ToList();
        foreach (MethodDef callback in new[] { callbacks[0], callbacks[2] })
        {
            RankingDropdownPatch.InsertBeforeTarget(callback.Body.Instructions,
                callback.Body.Instructions[0], new[] {
                    Instruction.Create(OpCodes.Ldarg_0),
                    Instruction.Create(OpCodes.Call, GameRuntime.Method(module,
                        runtime, "FriendPanelView", "Leave")),
                });
        }
    }

    private static MethodDef AddOpen(
        ModuleDefMD module, ModuleDefMD runtime, FriendPanelParts parts)
    {
        IMethod show = ModuleSearch.MethodsWithBodies(module)
            .SelectMany(method => method.Body.Instructions
                .Select((instruction, index) => (method, instruction, index)))
            .Where(pair => pair.instruction.OpCode == OpCodes.Newobj
                && pair.instruction.Operand is IMethod called
                && called.FullName == parts.Constructor.FullName)
            .Select(pair => pair.method.Body.Instructions[pair.index + 1])
            .Where(instruction => instruction.OpCode == OpCodes.Call)
            .Select(instruction => (IMethod)instruction.Operand).First();
        MethodDef open = NewMethod(parts.Screen, "NekiPlusOpenFriends",
            MethodSig.CreateStatic(module.CorLibTypes.Void));
        foreach (Instruction instruction in new[] {
            Instruction.Create(OpCodes.Ldc_I4_0),
            Instruction.Create(OpCodes.Newobj, parts.Constructor),
            Instruction.Create(OpCodes.Dup),
            Instruction.Create(OpCodes.Call, GameRuntime.Method(module,
                runtime, "FriendPanelView", "Open")),
            Instruction.Create(OpCodes.Call, show),
            Instruction.Create(OpCodes.Ret),
        }) open.Body.Instructions.Add(instruction);
        return open;
    }

    private static void AddEmptyLinks(
        ModuleDefMD module, FriendPanelParts parts, MethodDef open)
    {
        TypeDef text = module.Find(parts.Names[0], false);
        IMethod click = parts.Constructor.Body.Instructions
            .Select(instruction => instruction.Operand).OfType<IMethod>()
            .First(method => method.Name == parts.Names[16]
                && method.MethodSig?.Params.Count == 1
                && method.MethodSig.Params[0].FullName == "System.EventHandler");
        IField clickable = parts.Constructor.Body.Instructions
            .Select(instruction => instruction.Operand).OfType<IField>()
            .First(field => field.Name == parts.Names[17]
                && field.FieldSig.Type.ElementType == ElementType.Boolean);
        TypeSig eventArgs = new ClassSig(new TypeRefUser(module,
            "System", "EventArgs", module.CorLibTypes.AssemblyRef));
        MethodDef handler = NewMethod(parts.Screen, "NekiPlusEmptyFriendsClick",
            MethodSig.CreateStatic(module.CorLibTypes.Void,
                module.CorLibTypes.Object, eventArgs));
        handler.Body.Instructions.Add(Instruction.Create(OpCodes.Call, open));
        handler.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        MethodDef bind = NewMethod(parts.Screen, "NekiPlusLinkFriends",
            MethodSig.CreateStatic(module.CorLibTypes.Void,
                text.ToTypeSig(), module.CorLibTypes.String));
        Instruction done = Instruction.Create(OpCodes.Ret);
        IMethod equals = new MemberRefUser(module, "op_Equality",
            MethodSig.CreateStatic(module.CorLibTypes.Boolean,
                module.CorLibTypes.String, module.CorLibTypes.String),
            module.CorLibTypes.String.TypeDefOrRef);
        List<Instruction> body = new() {
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Ldstr, "No friends yet."),
            Instruction.Create(OpCodes.Call, equals),
            Instruction.Create(OpCodes.Brfalse, done),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldstr, "no friends yet. open friends"),
            Instruction.Create(OpCodes.Callvirt,
                text.Methods.Single(method => method.Name == "SetText")),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldc_I4_1),
            Instruction.Create(OpCodes.Stfld, clickable),
            Instruction.Create(OpCodes.Ldarg_0),
        };
        body.AddRange(Delegate(module, handler, click.MethodSig.Params[0]));
        body.Add(Instruction.Create(OpCodes.Call, click));
        body.Add(done);
        foreach (Instruction instruction in body)
            bind.Body.Instructions.Add(instruction);
        foreach (MethodDef note in module.GetTypes()
            .SelectMany(type => type.Methods).Where(method =>
                method.Name == LeaderboardNotePatch.WhenEmptyName
                || method.Name == LeaderboardNotePatch.UnderRowsName))
        {
            IList<Instruction> instructions = note.Body.Instructions;
            int made = instructions.Select((instruction, index) =>
                    (instruction, index)).Last(pair =>
                    pair.instruction.OpCode == OpCodes.Stfld).index;
            RankingDropdownPatch.InsertAfter(instructions, instructions[made],
                new[] {
                    Instruction.Create(OpCodes.Dup),
                    Instruction.Create(OpCodes.Ldloc, note.Body.Variables[0]),
                    Instruction.Create(OpCodes.Call, bind),
                });
        }
    }
}
