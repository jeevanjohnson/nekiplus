using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

// Runs the code nekiplus added to the score dialog on a real score, and lists the
// buttons it makes. Only the call that draws a button is replaced: it needs the game's window.
public static class DialogButtons
{
    private static List<string> made;

    public static string[] Of(ConstructorInfo dialog, object score)
    {
        made = new List<string>();
        Build(dialog, score.GetType()).Invoke(null, new object[] { score });
        return made.ToArray();
    }

    public static void Record(string text, EventHandler pressed)
    {
        string page = pressed.Target.GetType()
            .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(field => field.FieldType == typeof(string))
            .Select(field => (string)field.GetValue(pressed.Target))
            .Single();
        made.Add(text + " > " + page);
    }

    private static DynamicMethod Build(ConstructorInfo dialog, Type score)
    {
        byte[] code = dialog.GetMethodBody().GetILAsByteArray();
        Module module = dialog.Module;
        int start = FirstPageCall(code, module) - 1;
        DynamicMethod added = new DynamicMethod("addedButtons", typeof(void),
            new Type[] { typeof(object) }, typeof(DialogButtons).Module, true);
        ILGenerator emit = added.GetILGenerator();
        LocalBuilder pressed = emit.DeclareLocal(typeof(EventHandler));
        LocalBuilder text = emit.DeclareLocal(typeof(string));
        Dictionary<int, Label> labels = new Dictionary<int, Label>();
        int index = start;
        while (true)
        {
            Label here;
            if (labels.TryGetValue(index, out here)) emit.MarkLabel(here);
            byte op = code[index++];
            if (op == 0x02 && code[index] == 0x20) break;
            if (op == 0x00) emit.Emit(OpCodes.Nop);
            else if (op == 0x02) { }
            else if (op == 0x03) { emit.Emit(OpCodes.Ldarg_0); emit.Emit(OpCodes.Castclass, score); }
            else if (op == 0x14) emit.Emit(OpCodes.Ldnull);
            else if (op == 0x16 || op == 0x17 || op == 0x26) { }
            else if (op == 0x2c)
            {
                int target = index + 1 + (sbyte)code[index];
                index++;
                if (!labels.ContainsKey(target)) labels[target] = emit.DefineLabel();
                emit.Emit(OpCodes.Brfalse, labels[target]);
            }
            else if (op == 0x72)
            {
                emit.Emit(OpCodes.Ldstr, module.ResolveString(Token(code, ref index)));
                emit.Emit(OpCodes.Stloc, text);
            }
            else if (op == 0xfe && code[index] == 0x06)
            {
                index++;
                emit.Emit(OpCodes.Ldftn, (MethodInfo)module.ResolveMethod(Token(code, ref index)));
            }
            else if (op == 0x73)
                emit.Emit(OpCodes.Newobj, (ConstructorInfo)module.ResolveMethod(Token(code, ref index)));
            else if (op == 0x28)
            {
                MethodInfo called = (MethodInfo)module.ResolveMethod(Token(code, ref index));
                bool addsButton = !called.IsStatic && called.GetParameters().Length == 6;
                if (!addsButton)
                {
                    emit.Emit(OpCodes.Call, called);
                    if (called.ReturnType.IsValueType) emit.Emit(OpCodes.Pop);
                    continue;
                }
                emit.Emit(OpCodes.Stloc, pressed);
                emit.Emit(OpCodes.Ldloc, text);
                emit.Emit(OpCodes.Ldloc, pressed);
                emit.Emit(OpCodes.Call, typeof(DialogButtons).GetMethod("Record"));
            }
            else throw new InvalidOperationException("unexpected opcode " + op);
        }
        emit.Emit(OpCodes.Ret);
        return added;
    }

    private static int FirstPageCall(byte[] code, Module module)
    {
        for (int index = 0; index < code.Length - 4; index++)
        {
            if (code[index] != 0x28) continue;
            try
            {
                MethodBase called = module.ResolveMethod(BitConverter.ToInt32(code, index + 1));
                if (called.DeclaringType.Name == "ScorePages") return index;
            }
            catch (ArgumentException) { }
        }
        throw new InvalidOperationException("the dialog has no page buttons");
    }

    private static int Token(byte[] code, ref int index)
    {
        int token = BitConverter.ToInt32(code, index);
        index += 4;
        return token;
    }
}
