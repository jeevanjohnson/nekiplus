"""Clicks, types and takes pictures in a neki that was started with the remote control on."""
import ctypes
import tempfile
from ctypes import wintypes
from pathlib import Path
from typing import BinaryIO

from checking.picture import Picture

USER = ctypes.WinDLL("user32")
USER.VkKeyScanW.argtypes = [wintypes.WCHAR]
USER.VkKeyScanW.restype = ctypes.c_short
SHIFT_ONLY = 1
DRAG_STEPS = 20
KEYS = {"enter": 0x0D, "escape": 0x1B, "backspace": 0x08, "tab": 0x09, "space": 0x20,
        "left": 0x25, "up": 0x26, "right": 0x27, "down": 0x28, "delete": 0x2E,
        "shift": 0x10, "control": 0x11, "alt": 0x12,
        **{f"f{number}": 0x6F + number for number in range(1, 13)}}


class RemoteError(Exception):
    """Neki did not do what was asked."""


class NekiGone(RemoteError):
    """There is no neki to ask."""


class Remote:
    def __init__(self, name: str) -> None:
        try:
            self.pipe: BinaryIO = open(rf"\\.\pipe\{name}", "r+b", buffering=0)
        except OSError as problem:
            raise NekiGone("no neki is listening") from problem

    def ask(self, line: str) -> str:
        """Neki answers after the frame that shows what the command did."""
        try:
            self.pipe.write(f"{line}\n".encode())
            answer = self.pipe.readline().decode().strip()
        except OSError as problem:
            raise NekiGone("neki closed") from problem
        word, _, details = answer.partition(" ")
        if not word:
            raise NekiGone("neki closed")
        if word != "ok":
            raise RemoteError(details)
        return details

    def screen(self) -> str:
        return self.ask("screen")

    def move(self, x: int, y: int) -> None:
        self.ask(f"move {x} {y}")

    def click(self, x: int, y: int, button: str = "left") -> None:
        self.move(x, y)
        self.ask(f"press {button}")
        self.ask(f"release {button}")

    def drag(self, start: tuple[int, int], end: tuple[int, int]) -> None:
        self.move(*start)
        self.ask("press left")
        for step in range(1, DRAG_STEPS + 1):
            self.move(*(first + (last - first) * step // DRAG_STEPS
                        for first, last in zip(start, end)))
        self.ask("release left")

    def turn_wheel(self, steps: int) -> None:
        self.ask(f"wheel {steps}")

    def press(self, *names: str) -> None:
        """Keys pressed together, like control and a."""
        codes = [key_code(name) for name in names]
        for code in codes:
            self.ask(f"keydown {code}")
        for code in reversed(codes):
            self.ask(f"keyup {code}")

    def type(self, text: str) -> None:
        for letter in text:
            self.press(*(["shift"] if needs_shift(letter) else []), letter)

    def go_back(self) -> None:
        """Neki leaves the screen it shows, and from the main menu it closes."""
        self.ask("back")

    def picture(self) -> Picture:
        with tempfile.TemporaryDirectory(prefix="nekiplus-check-") as folder:
            path = Path(folder) / "picture.raw"
            width, height = self.ask(f"picture {path}").split()
            return Picture(int(width), int(height), path.read_bytes())

    def leave(self) -> None:
        self.pipe.close()


def key_code(name: str) -> int:
    if name.lower() in KEYS:
        return KEYS[name.lower()]
    code = USER.VkKeyScanW(name) if len(name) == 1 else -1
    if code == -1 or code >> 8 > SHIFT_ONLY:
        raise RemoteError(f"no key is called '{name}'")
    return code & 0xFF


def needs_shift(letter: str) -> bool:
    return USER.VkKeyScanW(letter) >> 8 == SHIFT_ONLY
