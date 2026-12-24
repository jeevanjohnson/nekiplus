"""Keeps patched copies of neki, each named after the exact code and neki it was made from."""
import hashlib
import shutil
import tempfile
from pathlib import Path

from checking.places import SOURCE, TESTS

SHELF = TESTS / "runs" / "patched"
MOST_COPIES = 3
SOURCES = ("NekiAvatarPatch", "NekiAvatarPatch.Cli", "NekiPlus.Runtime", "NekiPlus/Fonts")
BUILD_FOLDERS = {"bin", "obj"}


def source_files() -> list[Path]:
    return sorted(path for name in SOURCES for path in (SOURCE / name).rglob("*")
                  if path.is_file() and not BUILD_FOLDERS & set(path.relative_to(SOURCE).parts))


def fingerprint(neki: Path) -> str:
    total = hashlib.sha256(neki.read_bytes())
    for path in source_files():
        total.update(path.relative_to(SOURCE).as_posix().encode())
        total.update(hashlib.sha256(path.read_bytes()).digest())
    return total.hexdigest()[:16]


def take_copy(name: str, folder: Path) -> bool:
    kept = SHELF / name
    if not (kept / "neki.exe").exists():
        return False
    kept.touch()
    shutil.copytree(kept, folder)
    return True


def keep_copy(folder: Path, name: str) -> None:
    """Moving the finished folder in one step never leaves half a copy on the shelf."""
    waiting = Path(tempfile.mkdtemp(prefix="new-", dir=shelf()))
    shutil.copytree(folder, waiting, dirs_exist_ok=True)
    waiting.touch()
    try:
        waiting.rename(SHELF / name)
    except OSError:
        shutil.rmtree(waiting, ignore_errors=True)
    remove_old_copies()


def shelf() -> Path:
    SHELF.mkdir(parents=True, exist_ok=True)
    return SHELF


def remove_old_copies() -> None:
    copies = sorted(SHELF.iterdir(), key=lambda path: path.stat().st_mtime, reverse=True)
    for old in copies[MOST_COPIES:]:
        shutil.rmtree(old, ignore_errors=True)
