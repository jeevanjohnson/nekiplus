"""Turns a result into the few lines an agent needs."""
from checking.result import Result

MOST_PROBLEMS = 10
MOST_LINES = 12


def summary_line(result: Result) -> str:
    word = "PASS" if result.passed else "FAIL"
    return f"{word} {result.name:<32} {result.proofs:>4} passed {result.seconds:7.1f}s"


def shorten(problem: str) -> list[str]:
    lines = problem.splitlines()
    return lines if len(lines) <= MOST_LINES else [*lines[:MOST_LINES], "..."]


def explain(result: Result, options: str) -> str:
    lines = [line for problem in result.problems[:MOST_PROBLEMS] for line in shorten(problem)]
    hidden = len(result.problems) - MOST_PROBLEMS
    if hidden > 0:
        lines.append(f"and {hidden} more in the evidence")
    if result.output:
        lines.append(f"evidence: {result.output}")
    lines.append(f"again: python src/tests/check.py {result.name}{options}")
    return "\n".join(f"    {line}" for line in lines)
