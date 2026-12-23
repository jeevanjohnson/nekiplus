using System.Reflection;
using dnlib.DotNet;
using dnlib.DotNet.Emit;
using NekiAvatarPatch.Weaving;
using Xunit;

namespace NekiPlus.Tests.Weaving;

public sealed class WeaverTests
{
    [Fact]
    public void A_place_stays_right_when_other_code_is_added_above_it()
    {
        TinyProgram program = new TinyProgram(OneStep);
        Instruction place = program.StartOfStep(1);

        program.Run.AtStart(program.Step(2));
        program.Run.AtStart(program.Step(3));
        program.Run.Before(place, Jumps.RunNewCode, program.Step(4));

        Assert.Equal(3241, program.Play());
    }

    [Theory]
    [InlineData(Jumps.RunNewCode, 21)]
    [InlineData(Jumps.SkipNewCode, 1)]
    public void A_jump_to_the_place_runs_or_skips_the_new_code(Jumps jumps, int trail)
    {
        TinyProgram program = new TinyProgram(JumpToStepOne);

        program.Run.Before(program.StartOfStep(1), jumps, program.Step(2));

        Assert.Equal(trail, program.Play());
    }

    [Theory]
    [InlineData(Jumps.RunNewCode, 0, 31)]
    [InlineData(Jumps.SkipNewCode, 0, 1)]
    [InlineData(Jumps.RunNewCode, 1, 2)]
    [InlineData(Jumps.RunNewCode, 2, 31)]
    [InlineData(Jumps.SkipNewCode, 2, 1)]
    public void A_switch_to_the_place_runs_or_skips_the_new_code(Jumps jumps, int pick, int trail)
    {
        TinyProgram program = new TinyProgram(SwitchOnPick);

        program.Run.Before(program.StartOfStep(1), jumps, program.Step(3));

        Assert.Equal(trail, program.Play(pick));
    }

    [Fact]
    public void A_short_jump_still_lands_when_the_new_code_makes_it_far()
    {
        TinyProgram program = new TinyProgram(JumpToStepOne);
        Instruction jump = program.Run.Place("jump", instruction => instruction.OpCode == OpCodes.Br_S);

        program.Run.Before(program.StartOfStep(1), Jumps.SkipNewCode, ManyNops(500));

        Assert.Equal(1, program.Play());
        Assert.Equal(OpCodes.Br, jump.OpCode);
    }

    [Fact]
    public void Code_that_jumps_run_joins_the_protected_block_that_starts_there()
    {
        TinyProgram program = new TinyProgram(StepOneProtected, Protect);

        program.Run.Before(program.StartOfStep(1), Jumps.RunNewCode, Crash());

        Assert.Equal(897, program.Play());
    }

    [Theory]
    [InlineData(1, Jumps.SkipNewCode)]
    [InlineData(7, Jumps.RunNewCode)]
    public void Other_code_stays_outside_the_protected_block_next_to_it(int step, Jumps jumps)
    {
        TinyProgram program = new TinyProgram(StepOneProtected, Protect);

        program.Run.Before(program.StartOfStep(step), jumps, Crash());

        TargetInvocationException problem = Assert.Throws<TargetInvocationException>(() => program.Play());
        Assert.IsType<NullReferenceException>(problem.InnerException);
    }

    [Fact]
    public void Code_that_nothing_would_run_is_refused()
    {
        TinyProgram program = new TinyProgram(StepOneProtected, Protect);
        Instruction rescue = program.Method.Body.ExceptionHandlers[0].HandlerStart;

        Assert.Throws<PatchException>(() =>
            program.Run.Before(rescue, Jumps.SkipNewCode, program.Step(2)));
    }

    [Fact]
    public void Replaced_code_is_run_by_the_jumps_to_the_old_code()
    {
        TinyProgram program = new TinyProgram(JumpToStepOne);
        Instruction start = program.StartOfStep(1);
        Instruction[] old = program.Run.Code.SkipWhile(instruction => instruction != start).Take(6).ToArray();

        program.Run.Replace(old, program.Step(7));

        Assert.Equal(7, program.Play());
    }

    [Fact]
    public void Code_that_something_jumps_into_is_not_taken_out()
    {
        TinyProgram program = new TinyProgram(JumpToStepOne);
        IReadOnlyList<Instruction> all = program.Run.Code;
        Instruction beforeTarget = program.Run.Previous(program.StartOfStep(1));
        Instruction[] old = { beforeTarget, program.StartOfStep(1) };

        Assert.Throws<PatchException>(() => program.Run.Replace(old, program.Step(7)));
        Assert.Equal(all, program.Run.Code);
    }

    [Fact]
    public void A_missing_place_stops_the_patch_and_is_named()
    {
        TinyProgram program = new TinyProgram(OneStep);

        PatchException problem = Assert.Throws<PatchException>(() =>
            program.Weaver.Patch("my patch", () => program.StartOfStep(5)));

        Assert.Equal("my patch: Expected one step 5, found 0.", problem.Message);
    }

    [Fact]
    public void A_place_found_twice_stops_the_patch_and_is_named()
    {
        TinyProgram program = new TinyProgram(trail => TinyProgram.Step(trail, 5).Concat(OneStep(trail))
            .Concat(TinyProgram.Step(trail, 5)).ToArray());

        PatchException problem = Assert.Throws<PatchException>(() =>
            program.Weaver.Patch("my patch", () => program.StartOfStep(5)));

        Assert.Equal("my patch: Expected one step 5, found 2.", problem.Message);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_place_from_somewhere_else_is_refused(bool before)
    {
        TinyProgram program = new TinyProgram(OneStep);
        Instruction stranger = Instruction.Create(OpCodes.Nop);
        IReadOnlyList<Instruction> all = program.Run.Code;

        Assert.Throws<PatchException>(() =>
        {
            if (before)
            {
                program.Run.Before(stranger, Jumps.RunNewCode, program.Step(2));
            }
            else
            {
                program.Run.After(stranger, Jumps.RunNewCode, program.Step(2));
            }
        });
        Assert.Equal(all, program.Run.Code);
    }

    [Fact]
    public void Any_other_problem_in_a_patch_names_the_patch_too()
    {
        TinyProgram program = new TinyProgram(OneStep);

        PatchException problem = Assert.Throws<PatchException>(() =>
            program.Weaver.Patch("my patch", () => Array.Empty<int>().First()));

        Assert.StartsWith("my patch: ", problem.Message);
    }

    private static Instruction[] OneStep(Local trail)
    {
        return TinyProgram.Step(trail, 1).Concat(Answer(trail)).ToArray();
    }

    // Jumps over step 9, onto step 1.
    private static Instruction[] JumpToStepOne(Local trail)
    {
        Instruction[] one = OneStep(trail);
        return TinyProgram.Step(trail, 9)
            .Prepend(Instruction.Create(OpCodes.Br_S, one[0]))
            .Concat(one)
            .ToArray();
    }

    // Picks 0 and 2 go to step 1, and pick 1 goes to step 2.
    private static Instruction[] SwitchOnPick(Local trail)
    {
        Instruction[] one = OneStep(trail);
        Instruction[] two = TinyProgram.Step(trail, 2).Concat(Answer(trail)).ToArray();
        return new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Switch, new[] { one[0], two[0], one[0] }),
        }.Concat(two).Concat(one).ToArray();
    }

    // Step 8, then step 1 in a protected block that turns a crash into step 9, then step 7.
    private static Instruction[] StepOneProtected(Local trail)
    {
        Instruction[] seven = TinyProgram.Step(trail, 7);
        return TinyProgram.Step(trail, 8)
            .Concat(TinyProgram.Step(trail, 1))
            .Append(Instruction.Create(OpCodes.Leave_S, seven[0]))
            .Append(Instruction.Create(OpCodes.Pop))
            .Concat(TinyProgram.Step(trail, 9))
            .Append(Instruction.Create(OpCodes.Leave_S, seven[0]))
            .Concat(seven)
            .Concat(Answer(trail))
            .ToArray();
    }

    private static void Protect(MethodDef method)
    {
        IList<Instruction> code = method.Body.Instructions;
        Instruction rescue = code.Single(instruction => instruction.OpCode == OpCodes.Pop);
        method.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Catch)
        {
            CatchType = method.Module.CorLibTypes.Object.TypeDefOrRef,
            TryStart = code[6],
            TryEnd = rescue,
            HandlerStart = rescue,
            HandlerEnd = code[code.Count - 8],
        });
    }

    private static Instruction[] Crash()
    {
        return new[] { Instruction.Create(OpCodes.Ldnull), Instruction.Create(OpCodes.Throw) };
    }

    private static Instruction[] Answer(Local trail)
    {
        return new[] { Instruction.Create(OpCodes.Ldloc, trail), Instruction.Create(OpCodes.Ret) };
    }

    private static IEnumerable<Instruction> ManyNops(int count)
    {
        return Enumerable.Range(0, count).Select(_ => Instruction.Create(OpCodes.Nop));
    }
}
