"""Answers a Windows file window on the hidden desktop, where no mouse can reach it."""
import ctypes
import threading
import time
from ctypes import wintypes
from pathlib import Path

from checking.hidden_desktop import EVERY_RIGHT, NAME

USER = ctypes.WinDLL("user32", use_last_error=True)
SEARCH = ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)
USER.OpenDesktopW.restype = wintypes.HANDLE
USER.OpenDesktopW.argtypes = [wintypes.LPCWSTR, wintypes.DWORD, wintypes.BOOL, wintypes.DWORD]
USER.SetThreadDesktop.argtypes = [wintypes.HANDLE]
USER.EnumDesktopWindows.argtypes = [wintypes.HANDLE, SEARCH, wintypes.LPARAM]
USER.GetDlgItem.restype = wintypes.HWND
USER.GetDlgItem.argtypes = [wintypes.HWND, ctypes.c_int]
USER.GetClassNameW.argtypes = [wintypes.HWND, wintypes.LPWSTR, ctypes.c_int]
USER.IsWindowVisible.argtypes = [wintypes.HWND]
USER.SendMessageW.argtypes = [wintypes.HWND, wintypes.UINT, wintypes.WPARAM, wintypes.LPVOID]
USER.PostMessageW.argtypes = [wintypes.HWND, wintypes.UINT, wintypes.WPARAM, wintypes.LPARAM]
WINDOW_CLASS, FILE_NAME_BOX, OPEN_BUTTON = "#32770", 0x47C, 1
SET_TEXT, COMMAND = 0x000C, 0x0111
APPEAR_SECONDS, SETTLE_SECONDS, LOOK_AGAIN_SECONDS = 15, 1, 0.1


class FileAnswer:
    """Waits for the window next to the click that opens it: neki answers nothing until it closes."""

    def __init__(self, file: Path) -> None:
        self.file = file
        self.answered = False
        self.thread = threading.Thread(target=self.answer, daemon=True)
        self.thread.start()

    def finish(self) -> bool:
        self.thread.join(APPEAR_SECONDS)
        return self.answered

    def answer(self) -> None:
        desktop = USER.OpenDesktopW(NAME, 0, False, EVERY_RIGHT)
        USER.SetThreadDesktop(desktop)
        end = time.monotonic() + APPEAR_SECONDS
        while time.monotonic() < end:
            window = find_window(desktop)
            if window:
                time.sleep(SETTLE_SECONDS)
                box = USER.GetDlgItem(window, FILE_NAME_BOX)
                USER.SendMessageW(box, SET_TEXT, 0, ctypes.c_wchar_p(str(self.file)))
                self.answered = bool(USER.PostMessageW(window, COMMAND, OPEN_BUTTON, 0))
                return
            time.sleep(LOOK_AGAIN_SECONDS)


def find_window(desktop: int) -> int | None:
    found: list[int] = []

    def look(window: int, _: int) -> bool:
        name = ctypes.create_unicode_buffer(32)
        USER.GetClassNameW(window, name, len(name))
        if (name.value == WINDOW_CLASS and USER.IsWindowVisible(window)
                and USER.GetDlgItem(window, FILE_NAME_BOX)):
            found.append(window)
        return True

    USER.EnumDesktopWindows(desktop, SEARCH(look), 0)
    return found[0] if found else None
