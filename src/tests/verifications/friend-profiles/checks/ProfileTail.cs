using System;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;

public static class ProfileTail
{
    public static bool Check(MethodInfo method, int start, bool success)
    {
        string folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "nekiplus.friends.json");
        string before = "{\"profiles\":{\"source\":[{\"id\":2,\"name\":\"ann\"}],"
            + "\"target\":[{\"id\":3,\"name\":\"bob\"}]}}";
        File.WriteAllText(path, before);
        try
        {
            DynamicMethod tail = Build(method, start);
            object result = Result(method.ReturnType, success);
            tail.Invoke(null, new object[] {
                result, "source", "target", Path.Combine(folder, "neki.profile")
            });
            string after = File.ReadAllText(path);
            if (!success) return before == after;
            string operation = Operation(method, start);
            bool source = after.Contains("\"source\"");
            bool ann = after.Contains("\"ann\"");
            bool bob = after.Contains("\"bob\"");
            if (operation == "Rename") return !source && ann && !bob;
            if (operation == "Clone") return source && ann && !bob;
            if (operation == "Merge") return !source && ann && bob;
            return !source && !ann && bob;
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    private static object Result(Type type, bool success)
    {
        if (type == typeof(int)) return success ? 0 : -1;
        if (type == typeof(string)) return success ? null : "failed";
        return success ? Activator.CreateInstance(type, true) : null;
    }

    private static string Operation(MethodInfo method, int start)
    {
        byte[] bytes = method.GetMethodBody().GetILAsByteArray();
        for (int index = start; index < bytes.Length; index++)
        {
            if (bytes[index] != 0x6f) continue;
            MethodBase called = method.Module.ResolveMethod(
                BitConverter.ToInt32(bytes, index + 1));
            return called.Name;
        }
        throw new InvalidOperationException("missing storage call");
    }

    private static DynamicMethod Build(MethodInfo method, int start)
    {
        DynamicMethod tail = new DynamicMethod("profileTail", method.ReturnType,
            new Type[] { method.ReturnType, typeof(string), typeof(string),
                typeof(string) }, typeof(ProfileTail).Module, true);
        ILGenerator emit = tail.GetILGenerator();
        Label done = emit.DefineLabel();
        byte[] bytes = method.GetMethodBody().GetILAsByteArray();
        emit.Emit(OpCodes.Ldarg_0);
        for (int index = start; index < bytes.Length;)
        {
            byte code = bytes[index++];
            if (code == 0x25) emit.Emit(OpCodes.Dup);
            else if (code == 0x16) emit.Emit(OpCodes.Ldc_I4_0);
            else if (code == 0x02) emit.Emit(OpCodes.Ldarg_1);
            else if (code == 0x03) emit.Emit(OpCodes.Ldarg_2);
            else if (code == 0x2c || code == 0x2d || code == 0x32)
            {
                int target = index + 1 + (sbyte)bytes[index];
                if (bytes[target] != 0x2a)
                    throw new InvalidOperationException("guard must return");
                index++;
                OpCode branch = code == 0x2c ? OpCodes.Brfalse :
                    code == 0x2d ? OpCodes.Brtrue : OpCodes.Blt;
                emit.Emit(branch, done);
            }
            else if (code == 0x28 || code == 0x6f)
            {
                MethodInfo called = (MethodInfo)method.Module.ResolveMethod(
                    BitConverter.ToInt32(bytes, index));
                index += 4;
                if (called.Name == "NekiPlusReloadLeaderboard")
                    continue;
                if (called.Name == "NekiPlusProfileStore")
                    emit.Emit(OpCodes.Ldarg_3);
                else emit.Emit(code == 0x28 ? OpCodes.Call : OpCodes.Callvirt,
                    called);
            }
            else if (code == 0x2a)
            {
                emit.MarkLabel(done);
                emit.Emit(OpCodes.Ret);
                return tail;
            }
            else throw new InvalidOperationException("unexpected tail opcode " + code);
        }
        throw new InvalidOperationException("missing return");
    }
}
