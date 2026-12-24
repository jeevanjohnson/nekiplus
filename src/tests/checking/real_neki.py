"""Opens the real patched neki where nobody sees or hears it."""
import contextlib
import os
import re
import shutil
import subprocess
import time
from collections.abc import Callable
from pathlib import Path

from checking.hidden_desktop import HiddenProcess
from checking.remote import NekiGone, Remote
from checking.stage import set_config

DIARY = "ErrorDiary"
COMPILER = Path(os.environ["WINDIR"]) / "Microsoft.NET/Framework/v4.0.30319/csc.exe"
OWN_CODE = "NekiPlus."
REFUSED_COMMAND = "Rendering.Remote.RemoteCommands."
DIARY_FRAMES = ("System.Environment.", f"{DIARY}.")
LAST_ERRORS, FIRST_FRAMES = 2, 6
OPEN_SECONDS, CLOSE_SECONDS, CLOSE_AGAIN_SECONDS = 60, 20, 2
LOOK_AGAIN_SECONDS = 0.05
LEAST_LIGHT, FADE_SECONDS = 15, 1
QUIET = {"VolumeUniversal": 0, "RawInput": 0}


def start(game: Path, evidence: Path, pipe: str, *files: Path) -> HiddenProcess:
    for key, value in QUIET.items():
        set_config(game.parent, key, value)
    diary = evidence / "errors.txt"
    diary.unlink(missing_ok=True)
    settings = {**os.environ, "NEKIPLUS_REMOTE": pipe, **diary_settings(game.parent, diary)}
    return HiddenProcess([str(game), *map(str, files)], game.parent, settings,
                         evidence / "neki.txt")


def take_control(process: HiddenProcess, pipe: str) -> Remote:
    """A neki that cannot be reached cannot be closed later either, so it ends here."""
    end = time.monotonic() + OPEN_SECONDS
    while process.wait(0) is None and time.monotonic() < end:
        with contextlib.suppress(NekiGone):
            return Remote(pipe)
        time.sleep(LOOK_AGAIN_SECONDS)
    process.stop()
    raise NekiGone("neki did not open")


def diary_settings(folder: Path, diary: Path) -> dict[str, str]:
    source = Path(__file__).with_name(f"{DIARY}.cs")
    subprocess.run([str(COMPILER), "/nologo", "/target:library",
                    f"/out:{folder / DIARY}.dll", str(source)], check=True)
    return {"NEKIPLUS_ERROR_DIARY": str(diary), "COMPLUS_Version": "v4.0.30319",
            "APPDOMAIN_MANAGER_TYPE": DIARY,
            "APPDOMAIN_MANAGER_ASM":
                f"{DIARY}, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null"}


def last_words(evidence: Path) -> str:
    errors = own_errors(evidence) or [error for error in read_errors(evidence)
                                      if REFUSED_COMMAND not in error]
    return " ".join(errors[-LAST_ERRORS:]) or "neki ended without an error"


def own_errors(evidence: Path) -> list[str]:
    """Neki hides most errors and carries on, so nekiplus's own are looked for."""
    return [error for error in read_errors(evidence)
            if OWN_CODE in error and REFUSED_COMMAND not in error]


def read_errors(evidence: Path) -> list[str]:
    diary = evidence / "errors.txt"
    if not diary.exists():
        return []
    text = diary.read_text("utf-8", "replace")
    return [shorten(error) for error in re.split(r"^(?=ERROR )", text, flags=re.MULTILINE)[1:]]


def shorten(error: str) -> str:
    """One line, so it stays part of its FAIL line."""
    title, *frames = [line.strip() for line in error.splitlines() if line.strip()]
    useful = [frame for frame in frames if not frame.removeprefix("at ").startswith(DIARY_FRAMES)]
    return " | ".join([title, *useful[:FIRST_FRAMES]])


def wait_until(is_done: Callable[[], bool], seconds: float) -> bool:
    end = time.monotonic() + seconds
    while time.monotonic() < end:
        if is_done():
            return True
        time.sleep(LOOK_AGAIN_SECONDS)
    return False


def wait_for_screen(remote: Remote, *names: str) -> bool:
    return wait_until(lambda: remote.screen() in names, OPEN_SECONDS)


def wait_until_drawn(remote: Remote) -> bool:
    """The main menu counts as open while neki still shows its dark welcome."""
    drawn = wait_until(lambda: remote.picture().light > LEAST_LIGHT, OPEN_SECONDS)
    time.sleep(FADE_SECONDS)
    return drawn


def leave_all_screens(remote: Remote) -> bool:
    """Every screen takes one step back, and the main menu closes neki."""
    end = time.monotonic() + CLOSE_SECONDS
    try:
        while time.monotonic() < end:
            remote.go_back()
            time.sleep(CLOSE_AGAIN_SECONDS)
    except NekiGone:
        return True
    return False


def keep_logs(folder: Path, evidence: Path) -> None:
    for log in (folder / "data").glob("[Ll]ogs/*.log"):
        shutil.copy2(log, evidence)
