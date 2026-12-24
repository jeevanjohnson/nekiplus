"""Looks at the player's own desktop while a check runs, to prove nothing happens there."""
import ctypes
import threading
from ctypes import wintypes

USER = ctypes.WinDLL("user32")
USER.GetForegroundWindow.restype = wintypes.HWND
USER.GetWindowThreadProcessId.argtypes = [wintypes.HWND, wintypes.LPDWORD]
USER.IsWindowVisible.argtypes = [wintypes.HWND]
LOOK_SECONDS = 0.02
EACH_WINDOW = ctypes.WINFUNCTYPE(ctypes.c_bool, wintypes.HWND, wintypes.LPARAM)


def owner_of(window: int | None) -> int:
    owner = wintypes.DWORD()
    USER.GetWindowThreadProcessId(window, ctypes.byref(owner))
    return owner.value


def shows_window(process_id: int) -> bool:
    owners: list[int] = []

    def look(window: int, _: int) -> bool:
        if USER.IsWindowVisible(window):
            owners.append(owner_of(window))
        return True

    USER.EnumWindows(EACH_WINDOW(look), 0)
    return process_id in owners


def mouse_limits() -> tuple[int, int, int, int]:
    limits = wintypes.RECT()
    USER.GetClipCursor(ctypes.byref(limits))
    return limits.left, limits.top, limits.right, limits.bottom


class PlayerWatch(threading.Thread):
    def __init__(self, process_id: int) -> None:
        super().__init__(daemon=True)
        self.process_id = process_id
        self.limits_before = mouse_limits()
        self.looks = 0
        self.seen: set[str] = set()
        self.is_over = threading.Event()
        self.start()

    def run(self) -> None:
        while not self.is_over.wait(LOOK_SECONDS):
            self.looks += 1
            if owner_of(USER.GetForegroundWindow()) == self.process_id:
                self.seen.add("neki had the keyboard")
            if shows_window(self.process_id):
                self.seen.add("neki showed a window")
            if mouse_limits() != self.limits_before:
                self.seen.add("the mouse was locked in")

    def finish(self) -> None:
        self.is_over.set()
        self.join()
