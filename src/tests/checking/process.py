"""Runs one command with a time limit and leaves nothing running after it."""
import ctypes
import os
import subprocess
import time
from ctypes import wintypes
from dataclasses import dataclass
from pathlib import Path

from checking.hidden_desktop import HiddenProcess

KERNEL = ctypes.WinDLL("kernel32", use_last_error=True)
KERNEL.CreateJobObjectW.restype = wintypes.HANDLE
KERNEL.CreateJobObjectW.argtypes = [wintypes.LPVOID, wintypes.LPCWSTR]
KERNEL.AssignProcessToJobObject.argtypes = [wintypes.HANDLE, wintypes.HANDLE]
KERNEL.TerminateJobObject.argtypes = [wintypes.HANDLE, wintypes.UINT]
KERNEL.CloseHandle.argtypes = [wintypes.HANDLE]
KERNEL.SetInformationJobObject.argtypes = [
    wintypes.HANDLE, ctypes.c_int, wintypes.LPVOID, wintypes.DWORD]
EXTENDED_LIMITS = 9
END_WITH_THE_JOB = 0x2000
END_SECONDS = 10


class BasicLimits(ctypes.Structure):
    _fields_ = [("process_time", ctypes.c_int64), ("job_time", ctypes.c_int64),
                ("flags", wintypes.DWORD), ("smallest_memory", ctypes.c_size_t),
                ("largest_memory", ctypes.c_size_t), ("processes", wintypes.DWORD),
                ("affinity", ctypes.c_size_t), ("priority", wintypes.DWORD),
                ("scheduling", wintypes.DWORD)]


class ExtendedLimits(ctypes.Structure):
    _fields_ = [("basic", BasicLimits), ("io_counters", ctypes.c_uint64 * 6),
                ("process_memory", ctypes.c_size_t), ("job_memory", ctypes.c_size_t),
                ("most_process_memory", ctypes.c_size_t), ("most_job_memory", ctypes.c_size_t)]


@dataclass(frozen=True)
class Ending:
    code: int | None
    seconds: float

    @property
    def in_time(self) -> bool:
        return self.code is not None


class ProcessFamily:
    """A Windows job: it also holds children whose parent has already closed.

    Windows ends the whole family if this program is killed. After a normal end
    it is let go, because other builds may be using the same build server.
    """

    def __init__(self, process_handle: int) -> None:
        self.job = KERNEL.CreateJobObjectW(None, None)
        self.set_flags(END_WITH_THE_JOB)
        if not KERNEL.AssignProcessToJobObject(self.job, process_handle):
            raise ctypes.WinError(ctypes.get_last_error())

    def set_flags(self, flags: int) -> None:
        limits = ExtendedLimits()
        limits.basic.flags = flags
        if not KERNEL.SetInformationJobObject(self.job, EXTENDED_LIMITS, ctypes.byref(limits),
                                              ctypes.sizeof(limits)):
            raise ctypes.WinError(ctypes.get_last_error())

    def stop(self) -> None:
        KERNEL.TerminateJobObject(self.job, 1)

    def let_go(self) -> None:
        self.set_flags(0)
        KERNEL.CloseHandle(self.job)


class ShownProcess:
    """A program that uses the player's desktop."""

    def __init__(self, command: list[str], settings: dict[str, str], output: Path) -> None:
        with output.open("wb") as file:
            self.process = subprocess.Popen(command, stdin=subprocess.DEVNULL, stdout=file,
                                            stderr=subprocess.STDOUT, env=settings)
        self.handle = int(self.process._handle)

    def wait(self, seconds: float) -> int | None:
        try:
            return self.process.wait(seconds)
        except subprocess.TimeoutExpired:
            return None

    def stop(self) -> None:
        self.process.kill()


def run_command(command: list[str], output: Path, limit: float,
                extra: dict[str, str] | None = None, hidden: bool = False) -> Ending:
    settings = {**os.environ, "PYTHONUTF8": "1", "PYTHONUNBUFFERED": "1", **(extra or {})}
    output.parent.mkdir(parents=True, exist_ok=True)
    started = time.monotonic()
    process = (HiddenProcess(command, Path.cwd(), settings, output) if hidden
               else ShownProcess(command, settings, output))
    try:
        family = ProcessFamily(process.handle)
    except OSError:
        process.stop()
        raise
    try:
        code = process.wait(limit)
        if code is None:
            family.stop()
            process.wait(END_SECONDS)
    except KeyboardInterrupt:
        family.stop()
        raise
    finally:
        family.let_go()
    return Ending(code, time.monotonic() - started)
