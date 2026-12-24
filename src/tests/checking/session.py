"""One run of the command: patches neki once and gives each check its room."""
import shutil
import subprocess
from collections.abc import Callable
from pathlib import Path

from checking.catalog import Check, Room
from checking.patched_neki import fingerprint, keep_copy, take_copy
from checking.places import SOURCE, TESTS, VERIFICATIONS, Places
from checking.process import run_command
from checking.result import (Result, control_problems, count_faults, count_proofs,
                             last_lines, named_problems, problems_in)

STEP_LIMIT = 300
SCREEN_TOOL = VERIFICATIONS / "replay-render" / "checks" / "screen-check"
KEPT_FILES = ("*.png", "*.txt")


class CannotRun(Exception):
    def __init__(self, reason: str, output: Path | None = None) -> None:
        super().__init__(reason)
        self.reason = reason
        self.output = output


def neki_is_open() -> bool:
    listed = subprocess.run(["tasklist", "/FI", "IMAGENAME eq neki.exe", "/NH"],
                            capture_output=True, check=True).stdout
    return b"neki.exe" in listed.lower()


class Session:
    def __init__(self, places: Places, evidence: Path, work: Path) -> None:
        self.places = places
        self.evidence = evidence
        self.work = work
        self.patched = work / "patched" / "neki.exe"
        self.prepared: dict[str, CannotRun | None] = {}

    def run(self, check: Check) -> Result:
        try:
            self.prepare(check)
        except CannotRun as problem:
            return Result(check.name, 0, 0.0, (f"could not run: {problem.reason}",), problem.output)
        return self.run_prepared(check)

    def prepare(self, check: Check) -> None:
        if not self.places.neki.exists():
            raise CannotRun(f"there is no neki at {self.places.neki}")
        if check.replay:
            self.look_for_replay()
        if check.neki_closed and neki_is_open():
            raise CannotRun("neki is open. close it first.")
        if check.patched:
            self.once("patched neki", self.get_patched_neki)
        if check.screen_tool:
            self.once("screen tool", self.build_screen_tool)

    def look_for_replay(self) -> None:
        if not self.places.replay.exists():
            raise CannotRun(f"there is no replay at {self.places.replay}. use --replay and --speed.")
        if not self.places.ffmpeg.exists():
            raise CannotRun("there is no ffmpeg. install it or set FFMPEG.")

    def once(self, name: str, make: Callable[[], None]) -> None:
        if name not in self.prepared:
            try:
                make()
                self.prepared[name] = None
            except CannotRun as problem:
                self.prepared[name] = problem
        if problem := self.prepared[name]:
            raise problem

    def get_patched_neki(self) -> None:
        """Code that changes during the build gives a copy that is used now but not kept."""
        name = fingerprint(self.places.neki)
        if take_copy(name, self.patched.parent):
            return
        self.patch()
        if fingerprint(self.places.neki) == name:
            keep_copy(self.patched.parent, name)

    def patch(self) -> None:
        patcher = str(SOURCE / "NekiAvatarPatch.Cli")
        self.patched.parent.mkdir(parents=True)
        self.step("build", ["dotnet", "build", "-c", "Release", patcher])
        self.step("patch", ["dotnet", "run", "-c", "Release", "--no-build", "--project", patcher,
                            "--", "patch", str(self.places.neki), str(self.patched)])
        runtime = SOURCE / "NekiPlus.Runtime" / "bin" / "Release" / "net48" / "NekiPlus.Runtime.dll"
        shutil.copy2(runtime, self.patched.parent)

    def build_screen_tool(self) -> None:
        self.step("screen tool", ["dotnet", "build", "-c", "Release", str(SCREEN_TOOL)])

    def step(self, name: str, command: list[str]) -> None:
        output = self.evidence / "getting ready" / f"{name}.txt"
        ending = run_command(command, output, STEP_LIMIT)
        if ending.code != 0:
            text = output.read_text("utf-8", "replace")
            reason = "\n".join(named_problems(text)) or last_lines(text)
            raise CannotRun(f"the {name} step failed\n{reason}", output)

    def run_prepared(self, check: Check) -> Result:
        folder = self.evidence / check.name
        scratch = self.work / "scratch" / check.name
        folder.mkdir(parents=True, exist_ok=True)
        scratch.mkdir(parents=True)
        room = Room(self.places, self.patched, folder, scratch)
        output = folder / "output.txt"
        ending = run_command(check.command(room), output, check.limit, self.settings(),
                             check.hidden)
        for pattern in KEPT_FILES:
            for kept in scratch.glob(pattern):
                shutil.copy2(kept, folder)
        text = output.read_text("utf-8", "replace")
        if check.must_fail:
            proofs, problems = count_faults(text), control_problems(text, ending, check.limit)
        else:
            proofs, problems = count_proofs(text), problems_in(text, ending, check.limit)
        return Result(check.name, proofs, ending.seconds, tuple(problems), output)

    def settings(self) -> dict[str, str]:
        return {
            "PYTHONPATH": str(TESTS),
            "ORIGINAL_EXE": str(self.places.neki),
            "PATCHED_EXE": str(self.patched),
            "OSU_FOLDER": self.places.osu.as_posix(),
        }
