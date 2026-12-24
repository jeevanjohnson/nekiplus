"""Starts a program on a desktop of its own, where it cannot reach the player's screen."""
import ctypes
import msvcrt
import os
import subprocess
import time
from ctypes import wintypes
from pathlib import Path

USER = ctypes.WinDLL("user32", use_last_error=True)
KERNEL = ctypes.WinDLL("kernel32", use_last_error=True)
NAME = "nekiplus-checks"
EVERY_RIGHT = 0x10000000
OWN_ENVIRONMENT = 0x0400
GIVE_OUTPUT = 0x0100
WAITED_ENOUGH = 258
SHORT_WAIT_MS = 100


class StartWishes(ctypes.Structure):
    _fields_ = [("size", wintypes.DWORD), ("unused_1", wintypes.LPWSTR),
                ("desktop", wintypes.LPWSTR), ("title", wintypes.LPWSTR),
                ("places", wintypes.DWORD * 7), ("flags", wintypes.DWORD),
                ("show", wintypes.WORD), ("unused_2", wintypes.WORD),
                ("unused_3", wintypes.LPVOID), ("input", wintypes.HANDLE),
                ("output", wintypes.HANDLE), ("errors", wintypes.HANDLE)]


class Started(ctypes.Structure):
    _fields_ = [("process", wintypes.HANDLE), ("thread", wintypes.HANDLE),
                ("process_id", wintypes.DWORD), ("thread_id", wintypes.DWORD)]


USER.CreateDesktopW.restype = wintypes.HANDLE
USER.CreateDesktopW.argtypes = [wintypes.LPCWSTR, wintypes.LPCWSTR, wintypes.LPVOID,
                                wintypes.DWORD, wintypes.DWORD, wintypes.LPVOID]
KERNEL.CreateProcessW.argtypes = [
    wintypes.LPCWSTR, wintypes.LPWSTR, wintypes.LPVOID, wintypes.LPVOID, wintypes.BOOL,
    wintypes.DWORD, wintypes.LPVOID, wintypes.LPCWSTR, ctypes.POINTER(StartWishes),
    ctypes.POINTER(Started)]
KERNEL.WaitForSingleObject.argtypes = [wintypes.HANDLE, wintypes.DWORD]
KERNEL.GetExitCodeProcess.argtypes = [wintypes.HANDLE, wintypes.LPDWORD]
KERNEL.TerminateProcess.argtypes = [wintypes.HANDLE, wintypes.UINT]
KERNEL.CloseHandle.argtypes = [wintypes.HANDLE]


class HiddenProcess:
    def __init__(self, command: list[str], folder: Path, settings: dict[str, str],
                 output: Path) -> None:
        """Windows keeps the desktop for as long as a program runs on it."""
        desktop = USER.CreateDesktopW(NAME, None, None, 0, EVERY_RIGHT, None)
        if not desktop:
            raise ctypes.WinError(ctypes.get_last_error())
        with output.open("wb") as file:
            started = start(command, folder, settings, msvcrt.get_osfhandle(file.fileno()))
        self.handle: int = started.process
        self.process_id: int = started.process_id

    def wait(self, seconds: float) -> int | None:
        """Short waits, because control and c does nothing during one."""
        end = time.monotonic() + seconds
        while KERNEL.WaitForSingleObject(self.handle, SHORT_WAIT_MS) == WAITED_ENOUGH:
            if time.monotonic() >= end:
                return None
        code = wintypes.DWORD()
        KERNEL.GetExitCodeProcess(self.handle, ctypes.byref(code))
        return code.value

    def stop(self) -> None:
        KERNEL.TerminateProcess(self.handle, 1)


def start(command: list[str], folder: Path, settings: dict[str, str], output: int) -> Started:
    os.set_handle_inheritable(output, True)
    wishes = StartWishes(desktop=NAME, flags=GIVE_OUTPUT, output=output, errors=output)
    wishes.size = ctypes.sizeof(wishes)
    started = Started()
    line = ctypes.create_unicode_buffer(subprocess.list2cmdline(command))
    pairs = "".join(f"{name}={value}\0" for name, value in sorted(settings.items()))
    block = ctypes.create_unicode_buffer(pairs)
    if not KERNEL.CreateProcessW(None, line, None, None, True, OWN_ENVIRONMENT, block,
                                 str(folder), ctypes.byref(wishes), ctypes.byref(started)):
        raise ctypes.WinError(ctypes.get_last_error())
    KERNEL.CloseHandle(started.thread)
    return started
