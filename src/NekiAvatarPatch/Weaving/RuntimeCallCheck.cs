using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Weaving;

// Follows a method's stack along every path and checks what each call into the runtime is given.
internal sealed class RuntimeCallCheck
{
    private readonly string runtimeName;

    public RuntimeCallCheck(string runtimeName)
    {
        this.runtimeName = runtimeName;
    }

    public bool HasRuntimeCall(MethodDef method)
    {
        return method.Body.Instructions.Any(IsRuntimeCall);
    }

    public void Run(MethodDef method, Func<Instruction, string> patchOf)
    {
        StackTypes types = new StackTypes(method);
        IList<Instruction> body = method.Body.Instructions;
        Dictionary<Instruction, int> places = body.Select((instruction, index) => (instruction, index))
            .ToDictionary(pair => pair.instruction, pair => pair.index);
        StackValue[]?[] seen = new StackValue[]?[body.Count];
        Queue<int> waiting = new Queue<int>();

        void Visit(int place, StackValue[] stack)
        {
            StackValue[]? merged = Merge(seen[place], stack, method, patchOf);
            if (merged != null)
            {
                seen[place] = merged;
                waiting.Enqueue(place);
            }
        }

        Visit(0, Array.Empty<StackValue>());
        foreach (ExceptionHandler handler in method.Body.ExceptionHandlers)
        {
            VisitHandler(method, handler, (start, stack) => Visit(places[start], stack));
        }
        while (waiting.Count > 0)
        {
            int place = waiting.Dequeue();
            Instruction instruction = body[place];
            StackValue[] after = Step(method, types, instruction, seen[place]!, patchOf);
            foreach (Instruction target in Branches.TargetsOf(instruction))
            {
                Visit(places[target], after);
            }
            if (RunsOn(instruction))
            {
                Visit(place + 1, after);
            }
        }
    }

    private StackValue[] Step(
        MethodDef method,
        StackTypes types,
        Instruction instruction,
        StackValue[] before,
        Func<Instruction, string> patchOf)
    {
        if (IsRuntimeCall(instruction))
        {
            CheckArguments((IMethod)instruction.Operand, before, patchOf(instruction));
        }
        instruction.CalculateStackUsage(method.HasReturnType, out int pushes, out int pops);
        if (pops < 0)
        {
            return Array.Empty<StackValue>();
        }
        if (pops > before.Length)
        {
            throw PatchException.From(PatchesOf(method, patchOf), new PatchException(
                $"'{instruction}' in '{method.FullName}' needs {pops} values but gets {before.Length}."));
        }
        StackValue[] kept = before[..^pops];
        if (instruction.OpCode == OpCodes.Ret && kept.Length > 0)
        {
            throw PatchException.From(PatchesOf(method, patchOf), new PatchException(
                $"'{method.FullName}' ends with {kept.Length} unused values."));
        }
        if (instruction.OpCode == OpCodes.Dup)
        {
            return kept.Append(before[^1]).Append(before[^1]).ToArray();
        }
        return pushes == 0 ? kept : kept.Append(types.Pushed(instruction, before[^pops..])).ToArray();
    }

    private static void CheckArguments(IMethod called, StackValue[] stack, string patch)
    {
        IReadOnlyList<TypeSig> wanted = StackTypes.ParametersOf(called);
        string name = $"{called.DeclaringType.Name}.{called.Name}";
        if (stack.Length < wanted.Count)
        {
            throw PatchException.From(patch, new PatchException(
                $"the call to {name} needs {wanted.Count} arguments but gets {stack.Length}."));
        }
        for (int index = 0; index < wanted.Count; index++)
        {
            StackValue given = stack[stack.Length - wanted.Count + index];
            if (!given.Fits(wanted[index]))
            {
                throw PatchException.From(patch, new PatchException(
                    $"the call to {name} needs {wanted[index].FullName} as argument {index + 1} but gets {given}."));
            }
        }
    }

    // Null means this path brings nothing new, so it needs no second look.
    private static StackValue[]? Merge(
        StackValue[]? known, StackValue[] arriving, MethodDef method, Func<Instruction, string> patchOf)
    {
        if (known == null)
        {
            return arriving;
        }
        if (known.Length != arriving.Length)
        {
            throw PatchException.From(PatchesOf(method, patchOf), new PatchException(
                $"two paths in '{method.FullName}' meet with a different number of values."));
        }
        StackValue[] merged = known.Zip(arriving, (left, right) => left.Or(right)).ToArray();
        bool same = merged.Zip(known, (now, before) => now.SameAs(before)).All(unchanged => unchanged);
        return same ? null : merged;
    }

    // A stack goes wrong away from its cause, so every patch in the method is named.
    private static string PatchesOf(MethodDef method, Func<Instruction, string> patchOf)
    {
        IEnumerable<string> names = method.Body.Instructions.Select(patchOf).Distinct();
        return string.Join(", ", names.Where(name => name != Weaver.NoPatch));
    }

    private static void VisitHandler(
        MethodDef method, ExceptionHandler handler, Action<Instruction, StackValue[]> visit)
    {
        bool getsProblem = handler.HandlerType is ExceptionHandlerType.Catch or ExceptionHandlerType.Filter;
        TypeSig problem = handler.CatchType?.ToTypeSig() ?? method.Module.CorLibTypes.Object;
        StackValue[] stack = getsProblem ? new[] { StackValue.Of(problem) } : Array.Empty<StackValue>();
        visit(handler.HandlerStart, stack);
        if (handler.FilterStart != null)
        {
            visit(handler.FilterStart, stack);
        }
    }

    private bool IsRuntimeCall(Instruction instruction)
    {
        return instruction.OpCode.Code is Code.Call or Code.Callvirt or Code.Newobj
            && instruction.Operand is IMethod { DeclaringType: var home }
            && home.DefinitionAssembly?.Name == runtimeName;
    }

    private static bool RunsOn(Instruction instruction)
    {
        return instruction.OpCode.FlowControl is not
            (FlowControl.Branch or FlowControl.Return or FlowControl.Throw);
    }
}
