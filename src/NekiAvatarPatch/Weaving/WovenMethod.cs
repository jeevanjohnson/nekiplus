using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Weaving;

// One method of neki's that gets new code. A place is always named by the instruction itself.
public sealed class WovenMethod
{
    private readonly MethodDef method;
    private readonly CilBody body;
    private readonly Action<Instruction> remember;

    internal WovenMethod(MethodDef method, Action<Instruction> remember)
    {
        this.method = method;
        this.remember = remember;
        body = method.Body;
    }

    public IReadOnlyList<Instruction> Code => body.Instructions.ToArray();

    public Instruction First => body.Instructions[0];

    public Instruction Last => body.Instructions[body.Instructions.Count - 1];

    public IReadOnlyList<Instruction> Returns =>
        body.Instructions.Where(instruction => instruction.OpCode == OpCodes.Ret).ToArray();

    public Instruction Place(string description, Func<Instruction, bool> shape)
    {
        return ModuleSearch.Single(body.Instructions.Where(shape), description);
    }

    public Instruction Next(Instruction place)
    {
        return Neighbour(place, 1);
    }

    public Instruction Previous(Instruction place)
    {
        return Neighbour(place, -1);
    }

    public Local AddLocal(TypeSig type, string? name = null)
    {
        return body.Variables.Add(new Local(type, name));
    }

    public void Before(Instruction place, Jumps jumps, IEnumerable<Instruction> code)
    {
        int index = IndexOf(place);
        Instruction[] added = Checked(code);
        if (jumps == Jumps.RunNewCode)
        {
            MoveJumps(place, added[0]);
            MoveBlockStarts(place, added[0]);
        }
        else if (body.ExceptionHandlers.Any(handler => handler.HandlerStart == place || handler.FilterStart == place))
        {
            throw new PatchException($"Code before '{place}' in '{method.FullName}' would never run.");
        }
        MoveBlockEnds(place, added[0]);
        Insert(index, added);
    }

    public void After(Instruction place, Jumps jumps, IEnumerable<Instruction> code)
    {
        Before(Next(place), jumps, code);
    }

    public void AtStart(IEnumerable<Instruction> code)
    {
        Before(First, Jumps.SkipNewCode, code);
    }

    public void Replace(IReadOnlyList<Instruction> old, IEnumerable<Instruction> code)
    {
        int index = IndexOf(old[0]);
        Instruction[] added = Checked(code);
        TakeOut(old, added[0]);
        Insert(index, added);
    }

    public void Remove(IReadOnlyList<Instruction> old)
    {
        bool setsLocal = old.Any(instruction => instruction.IsStloc());
        bool jumpsOut = old.SelectMany(Branches.TargetsOf).Any(target => !old.Contains(target));
        if (setsLocal || jumpsOut)
        {
            throw new PatchException($"The code to take out of '{method.FullName}' is needed by the rest.");
        }
        TakeOut(old, Next(old[old.Count - 1]));
    }

    public void Rewrite(Instruction place, OpCode opCode, object? operand)
    {
        IndexOf(place);
        place.OpCode = opCode;
        place.Operand = operand;
        remember(place);
    }

    internal void Append(IEnumerable<Instruction> code)
    {
        Insert(body.Instructions.Count, Checked(code));
    }

    // Added code can push a short branch out of its range.
    internal void ResizeBranches()
    {
        body.SimplifyBranches();
        body.OptimizeBranches();
    }

    private void Insert(int index, IReadOnlyList<Instruction> added)
    {
        for (int offset = 0; offset < added.Count; offset++)
        {
            body.Instructions.Insert(index + offset, added[offset]);
            remember(added[offset]);
        }
    }

    private int IndexOf(Instruction place)
    {
        int index = body.Instructions.IndexOf(place);
        return index >= 0
            ? index
            : throw new PatchException($"The place '{place}' is not in '{method.FullName}'.");
    }

    private Instruction Neighbour(Instruction place, int distance)
    {
        int index = IndexOf(place) + distance;
        return index >= 0 && index < body.Instructions.Count
            ? body.Instructions[index]
            : throw new PatchException($"Nothing stands next to '{place}' in '{method.FullName}'.");
    }

    private Instruction[] Checked(IEnumerable<Instruction> code)
    {
        Instruction[] added = code.ToArray();
        bool usedTwice = added.Distinct().Count() != added.Length || added.Any(body.Instructions.Contains);
        if (added.Length == 0 || usedTwice)
        {
            throw new PatchException($"The code for '{method.FullName}' is empty or uses an instruction twice.");
        }
        return added;
    }

    private void TakeOut(IReadOnlyList<Instruction> old, Instruction newStart)
    {
        int index = IndexOf(old[0]);
        Instruction[] rest = old.Skip(1).ToArray();
        bool standTogether = body.Instructions.Skip(index).Take(old.Count).SequenceEqual(old);
        bool jumpedInto = body.Instructions.Except(old).Any(outside => Branches.TargetsOf(outside).Any(rest.Contains));
        bool atBlockEdge = body.ExceptionHandlers.Any(handler => Edges(handler).Any(rest.Contains));
        if (!standTogether || jumpedInto || atBlockEdge)
        {
            throw new PatchException($"The code to take out of '{method.FullName}' has an unknown shape.");
        }
        MoveJumps(old[0], newStart);
        MoveBlockStarts(old[0], newStart);
        MoveBlockEnds(old[0], newStart);
        for (int count = 0; count < old.Count; count++)
        {
            body.Instructions.RemoveAt(index);
        }
    }

    private void MoveJumps(Instruction from, Instruction to)
    {
        foreach (Instruction instruction in body.Instructions)
        {
            if (instruction.Operand == from)
            {
                instruction.Operand = to;
            }
            else if (instruction.Operand is Instruction[] targets)
            {
                instruction.Operand = targets.Select(target => target == from ? to : target).ToArray();
            }
        }
    }

    private void MoveBlockStarts(Instruction from, Instruction to)
    {
        foreach (ExceptionHandler handler in body.ExceptionHandlers)
        {
            handler.TryStart = handler.TryStart == from ? to : handler.TryStart;
            handler.HandlerStart = handler.HandlerStart == from ? to : handler.HandlerStart;
            handler.FilterStart = handler.FilterStart == from ? to : handler.FilterStart;
        }
    }

    // A block ends right before this instruction, so added code stays outside the block.
    private void MoveBlockEnds(Instruction from, Instruction to)
    {
        foreach (ExceptionHandler handler in body.ExceptionHandlers)
        {
            handler.TryEnd = handler.TryEnd == from ? to : handler.TryEnd;
            handler.HandlerEnd = handler.HandlerEnd == from ? to : handler.HandlerEnd;
        }
    }

    private static IEnumerable<Instruction> Edges(ExceptionHandler handler)
    {
        return new[]
        {
            handler.TryStart, handler.TryEnd, handler.HandlerStart, handler.HandlerEnd, handler.FilterStart,
        };
    }
}
