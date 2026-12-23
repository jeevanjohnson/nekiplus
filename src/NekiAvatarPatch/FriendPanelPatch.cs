using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

public static class FriendPanelPatch
{
    public static void Apply(Weaver weaver, NekiHelpers helpers, RowParts row)
    {
        ModuleDefMD module = weaver.Module;
        FriendPanelParts parts = FriendPanelParts.Find(module);
        AddTitle(weaver, parts);
        parts = parts with { Names = parts.Names.Concat(AvatarNames(row)).ToArray() };
        MethodDef lookup = AddLookup(weaver, parts);
        MethodDef profiles = FindProfiles(module);
        AddAttach(weaver, parts, helpers, lookup, profiles);
        AddDraw(weaver, parts);
        AddHint(weaver, parts);
        AddInput(weaver, parts);
        AddInputKeys(weaver, parts);
        AddLeave(weaver, parts);
        MethodDef open = AddOpen(weaver, parts);
        AddEmptyLinks(weaver, parts, open);
    }

    private static void AddTitle(Weaver weaver, FriendPanelParts parts)
    {
        TypeDef dialog = parts.Screen.BaseType.ResolveTypeDefThrow();
        FieldDef title = new FieldDefUser("NekiPlusTitleText",
            new FieldSig(parts.Screen.Module.Find(parts.Names[0], false).ToTypeSig()),
            FieldAttributes.Public);
        dialog.Fields.Add(title);
        MethodDef constructor = dialog.Methods.Only(method =>
            method.IsInstanceConstructor);
        WovenMethod code = weaver.Into(constructor);
        Instruction made = code.Code.Only(instruction =>
            instruction.OpCode == OpCodes.Newobj
            && instruction.Operand is IMethod called
            && called.DeclaringType.FullName == parts.Names[0]);
        Instruction stored = code.Next(made);
        Local local = stored.GetLocal(constructor.Body.Variables);
        code.After(stored, Jumps.SkipNewCode, new[] {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldloc, local),
            Instruction.Create(OpCodes.Stfld, title),
        });
    }

    private static void AddInputKeys(
        Weaver weaver, FriendPanelParts parts)
    {
        MethodDef show = parts.Screen.Methods.Only(method =>
            method.Name == "Show");
        WovenMethod shown = weaver.Into(show);
        shown.Before(shown.Last, Jumps.RunNewCode, new[] {
                Instruction.Create(OpCodes.Ldarg_0),
                Instruction.Create(OpCodes.Ldarg_0),
                Instruction.Create(OpCodes.Ldfld, parts.Filter),
                Instruction.Create(OpCodes.Call, weaver.Runtime("FriendPanelView", "RegisterInput")),
            });
        TypeDef input = parts.Filter.FieldType.ToTypeDefOrRef()
            .ResolveTypeDefThrow();
        MethodDef handle = input.Methods.Only(method =>
            method.Name == "HandleKey");
        WovenMethod handled = weaver.Into(handle);
        Instruction original = handled.First;
        handled.AtStart(new[] {
                Instruction.Create(OpCodes.Ldarg_0),
                Instruction.Create(OpCodes.Ldarg_2),
                Instruction.Create(OpCodes.Ldarg_3),
                Instruction.Create(OpCodes.Call, weaver.Runtime("FriendPanelView", "HandleInputKey")),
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
            .Only(method => method.DeclaringType.FullName == user.FullName
                && method.MethodSig?.Params.Count == 2
                && method.MethodSig.Params[1].ElementType == ElementType.R4);
        return new[] { user.FullName, avatar.Name.String,
            avatar.MethodSig.Params[0].FullName };
    }

    private static MethodDef NewMethod(string name, MethodSig signature)
    {
        return new MethodDefUser(name, signature,
            MethodAttributes.Assembly | MethodAttributes.Static
            | MethodAttributes.HideBySig);
    }

    private static MethodDef AddLookup(
        Weaver weaver, FriendPanelParts parts)
    {
        ModuleDefMD module = weaver.Module;
        MethodDef native = ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(module).Where(method =>
                method.IsStatic
                && ModuleSearch.LoadsString(method,
                    "https://osu.ppy.sh/api/v2/users/@{0}/{1}")),
            "osu username lookup");
        MethodDef method = NewMethod("NekiPlusLookupFriend",
            MethodSig.CreateStatic(module.CorLibTypes.String,
                module.CorLibTypes.String));
        return weaver.Add(parts.Screen, method, new[] {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldstr, "osu"),
            Instruction.Create(OpCodes.Call, native),
            Instruction.Create(OpCodes.Ret),
        });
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
        Weaver weaver, FriendPanelParts parts,
        NekiHelpers helpers, MethodDef lookup, MethodDef profiles)
    {
        ModuleDefMD module = weaver.Module;
        IMethod attach = weaver.Runtime("FriendPanelView", "Attach");
        MethodDef names = NewMethod("NekiPlusFriendPanelNames",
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
        weaver.Add(parts.Screen, names, mapping);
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
        WovenMethod constructor = weaver.Into(parts.Constructor);
        constructor.Before(constructor.Last, Jumps.RunNewCode, body);
    }

    private static void AddDraw(
        Weaver weaver, FriendPanelParts parts)
    {
        IList<Instruction> body = parts.Refresh.Body.Instructions;
        int cleared = Enumerable.Range(0, body.Count)
            .Where(index => body[index].Operand is IMethod called
                && called.Name == "Clear").ElementAt(1);
        Instruction prepared = body.Skip(cleared + 1)
            .FirstMatch(instruction => instruction.OpCode == OpCodes.Call
                && instruction.Operand is IMethod called
                && called.DeclaringType == parts.Screen);
        WovenMethod refresh = weaver.Into(parts.Refresh);
        Instruction resume = refresh.Next(prepared);
        refresh.After(prepared, Jumps.SkipNewCode, new[] {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, weaver.Runtime("FriendPanelView", "Draw")),
            Instruction.Create(OpCodes.Brfalse, resume),
            Instruction.Create(OpCodes.Ret),
        });
    }

    private static void AddHint(
        Weaver weaver, FriendPanelParts parts)
    {
        WovenMethod hint = weaver.Into(parts.FilterHint);
        Instruction original = hint.First;
        Instruction found = Instruction.Create(OpCodes.Ret);
        hint.AtStart(new[] {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, weaver.Runtime("FriendPanelView", "Hint")),
            Instruction.Create(OpCodes.Dup),
            Instruction.Create(OpCodes.Brtrue, found),
            Instruction.Create(OpCodes.Pop),
            Instruction.Create(OpCodes.Br, original),
            found,
        });
    }

    private static void AddInput(
        Weaver weaver, FriendPanelParts parts)
    {
        MethodDef key = parts.Screen.Methods.Only(method =>
            method.Name == "OnKeyDown");
        WovenMethod pressed = weaver.Into(key);
        Instruction original = pressed.First;
        pressed.AtStart(new[] {
                Instruction.Create(OpCodes.Ldarg_0),
                Instruction.Create(OpCodes.Ldarg_1),
                Instruction.Create(OpCodes.Box,
                    key.MethodSig.Params[0].ToTypeDefOrRef()),
                Instruction.Create(OpCodes.Call, weaver.Runtime("FriendPanelView", "HandleKey")),
                Instruction.Create(OpCodes.Brfalse, original),
                Instruction.Create(OpCodes.Ldc_I4_1),
                Instruction.Create(OpCodes.Ret),
            });
        foreach (MethodDef callback in parts.Screen.Methods.Where(method =>
            method.HasBody && method.Name.String.Contains("<Show>")))
        {
            WovenMethod code = weaver.Into(callback);
            Instruction start = code.First;
            string name = callback.Body.Instructions.Any(instruction =>
                instruction.Operand is IMethod called
                && called.FullName == parts.Refresh.FullName)
                ? "Filter" : "Focus";
            code.AtStart(new[] {
                    Instruction.Create(OpCodes.Ldarg_0),
                    Instruction.Create(OpCodes.Call, weaver.Runtime("FriendPanelView", name)),
                    Instruction.Create(OpCodes.Brfalse, start),
                    Instruction.Create(OpCodes.Ret),
                });
        }
    }

    private static void AddLeave(
        Weaver weaver, FriendPanelParts parts)
    {
        List<MethodDef> callbacks = parts.Constructor.Body.Instructions
            .Where(instruction => instruction.OpCode == OpCodes.Ldftn)
            .Select(instruction => ((IMethod)instruction.Operand)
                .ResolveMethodDefThrow()).ToList();
        foreach (MethodDef callback in new[] { callbacks[0], callbacks[2] })
        {
            WovenMethod code = weaver.Into(callback);
            code.Before(code.First, Jumps.RunNewCode, new[] {
                    Instruction.Create(OpCodes.Ldarg_0),
                    Instruction.Create(OpCodes.Call, weaver.Runtime("FriendPanelView", "Leave")),
                });
        }
    }

    private static MethodDef AddOpen(
        Weaver weaver, FriendPanelParts parts)
    {
        ModuleDefMD module = weaver.Module;
        IMethod show = ModuleSearch.FirstOf(ModuleSearch.MethodsWithBodies(module)
            .SelectMany(method => method.Body.Instructions
                .Select((instruction, index) => (method, instruction, index)))
            .Where(pair => pair.instruction.OpCode == OpCodes.Newobj
                && pair.instruction.Operand is IMethod called
                && called.FullName == parts.Constructor.FullName)
            .Select(pair => pair.method.Body.Instructions[pair.index + 1])
            .Where(instruction => instruction.OpCode == OpCodes.Call)
            .Select(instruction => (IMethod)instruction.Operand),
            "profile screen show");
        MethodDef open = NewMethod("NekiPlusOpenFriends",
            MethodSig.CreateStatic(module.CorLibTypes.Void));
        return weaver.Add(parts.Screen, open, new[] {
            Instruction.Create(OpCodes.Ldc_I4_0),
            Instruction.Create(OpCodes.Newobj, parts.Constructor),
            Instruction.Create(OpCodes.Dup),
            Instruction.Create(OpCodes.Call, weaver.Runtime("FriendPanelView", "Open")),
            Instruction.Create(OpCodes.Call, show),
            Instruction.Create(OpCodes.Ret),
        });
    }

    private static void AddEmptyLinks(
        Weaver weaver, FriendPanelParts parts, MethodDef open)
    {
        ModuleDefMD module = weaver.Module;
        TypeDef text = module.Find(parts.Names[0], false);
        IMethod click = parts.Constructor.Body.Instructions
            .Select(instruction => instruction.Operand).OfType<IMethod>()
            .FirstMatch(method => method.Name == parts.Names[16]
                && method.MethodSig?.Params.Count == 1
                && method.MethodSig.Params[0].FullName == "System.EventHandler");
        IField clickable = parts.Constructor.Body.Instructions
            .Select(instruction => instruction.Operand).OfType<IField>()
            .FirstMatch(field => field.Name == parts.Names[17]
                && field.FieldSig.Type.ElementType == ElementType.Boolean);
        TypeSig eventArgs = new ClassSig(new TypeRefUser(module,
            "System", "EventArgs", module.CorLibTypes.AssemblyRef));
        MethodDef handler = NewMethod("NekiPlusEmptyFriendsClick",
            MethodSig.CreateStatic(module.CorLibTypes.Void,
                module.CorLibTypes.Object, eventArgs));
        weaver.Add(parts.Screen, handler, new[] {
            Instruction.Create(OpCodes.Call, open),
            Instruction.Create(OpCodes.Ret),
        });
        MethodDef bind = NewMethod("NekiPlusLinkFriends",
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
                text.Methods.Only(method => method.Name == "SetText")),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldc_I4_1),
            Instruction.Create(OpCodes.Stfld, clickable),
            Instruction.Create(OpCodes.Ldarg_0),
        };
        body.AddRange(Delegate(module, handler, click.MethodSig.Params[0]));
        body.Add(Instruction.Create(OpCodes.Call, click));
        body.Add(done);
        weaver.Add(parts.Screen, bind, body);
        foreach (MethodDef note in module.GetTypes()
            .SelectMany(type => type.Methods).Where(method =>
                method.Name == LeaderboardNotePatch.WhenEmptyName
                || method.Name == LeaderboardNotePatch.UnderRowsName))
        {
            WovenMethod code = weaver.Into(note);
            Instruction centered = code.Code.Last(instruction =>
                instruction.OpCode == OpCodes.Stfld);
            code.After(centered, Jumps.SkipNewCode, new[] {
                    Instruction.Create(OpCodes.Dup),
                    Instruction.Create(OpCodes.Ldloc, note.Body.Variables[0]),
                    Instruction.Create(OpCodes.Call, bind),
                });
        }
    }
}
