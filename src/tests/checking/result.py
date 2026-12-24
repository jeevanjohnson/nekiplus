"""Decides from a check's own words and its exit code if it passed."""
import re
from dataclasses import dataclass
from pathlib import Path

from checking.process import Ending

PASS_LINE = re.compile(r"^PASS\b", re.MULTILINE)
FAIL_LINE = re.compile(r"^FAIL\b.*", re.MULTILINE)
TEST_TOTAL = re.compile(r"Passed:\s+(\d+), Skipped:\s+(\d+), Total:")
PYTHON_TOTAL = re.compile(r"^Ran (\d+) tests? in .+\n\nOK$", re.MULTILINE)
FAILED_TEST = re.compile(r"^  Failed .+?(?=^  Stack Trace:|\Z)", re.MULTILINE | re.DOTALL)
BUILD_ERROR = re.compile(r"^.*\berror [A-Z]+\d+:.*", re.MULTILINE)
LAST_LINES = 8


@dataclass(frozen=True)
class Result:
    name: str
    proofs: int
    seconds: float
    problems: tuple[str, ...]
    output: Path | None

    @property
    def passed(self) -> bool:
        return not self.problems


def count_proofs(text: str) -> int:
    tests = sum(int(found[1]) for found in TEST_TOTAL.finditer(text))
    own = sum(int(found[1]) for found in PYTHON_TOTAL.finditer(text))
    return len(PASS_LINE.findall(text)) + tests + own


def count_faults(text: str) -> int:
    """A control proves something with each fault it finds."""
    return len(FAIL_LINE.findall(text))


def count_skipped(text: str) -> int:
    return sum(int(found[2]) for found in TEST_TOTAL.finditer(text))


def named_problems(text: str) -> list[str]:
    found = [*BUILD_ERROR.findall(text), *FAIL_LINE.findall(text), *FAILED_TEST.findall(text)]
    return list(dict.fromkeys(problem.strip() for problem in found))


def last_lines(text: str) -> str:
    return "\n".join([line for line in text.splitlines() if line.strip()][-LAST_LINES:])


def problems_in(text: str, ending: Ending, limit: float) -> list[str]:
    problems = named_problems(text)
    if not ending.in_time:
        problems.insert(0, f"stopped after its time limit of {limit:.0f}s")
    elif ending.code != 0 and not problems:
        problems.append(f"exit code {ending.code}, last lines:\n{last_lines(text)}")
    if skipped := count_skipped(text):
        problems.append(f"{skipped} tests were skipped")
    if not problems and count_proofs(text) == 0:
        problems.append(f"nothing was checked, last lines:\n{last_lines(text)}")
    return problems


def control_problems(text: str, ending: Ending, limit: float) -> list[str]:
    """A control runs the check on plain neki, so it has to find something wrong."""
    if ending.in_time and ending.code != 0 and FAIL_LINE.search(text):
        return []
    if ending.in_time and ending.code == 0:
        return ["passed on neki without the patch, so this check proves nothing"]
    return problems_in(text, ending, limit)
