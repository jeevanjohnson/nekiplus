"""Where the tools, the original neki and the replay are on this PC."""
import os
import shutil
from dataclasses import dataclass
from pathlib import Path

TESTS = Path(__file__).resolve().parent.parent
SOURCE = TESTS.parent
VERIFICATIONS = TESTS / "verifications"
USUAL_REPLAY = "b1af07f239b336f30f4da4cd672eee1e-134417067255561870.osr"
USUAL_SPEED = "0.9"


def git_bash() -> str:
    """Windows has its own bash.exe, which cannot run these scripts."""
    git = shutil.which("git")
    for folder in Path(git).parents if git else ():
        bash = folder / "bin" / "bash.exe"
        if bash.exists():
            return str(bash)
    return "bash"


@dataclass(frozen=True)
class Places:
    neki: Path
    osu: Path
    replay: Path
    speed: str
    bash: str
    old_powershell: str
    ffmpeg: Path

    @staticmethod
    def find(replay: Path | None, speed: str | None) -> "Places":
        apps = Path(os.environ["LOCALAPPDATA"])
        neki = Path(os.environ.get("ORIGINAL_EXE", apps / "Programs/neki/neki.exe"))
        usual = neki.parent / "data" / "replays" / USUAL_REPLAY
        powershell = "SysWOW64/WindowsPowerShell/v1.0/powershell.exe"
        return Places(
            neki=neki,
            osu=Path(os.environ.get("OSU_FOLDER", apps / "osu!")),
            replay=(replay or usual).resolve(),
            speed=speed or USUAL_SPEED,
            bash=git_bash(),
            old_powershell=str(Path(os.environ["WINDIR"]) / powershell),
            ffmpeg=Path(os.environ.get("FFMPEG") or shutil.which("ffmpeg") or "ffmpeg.exe"),
        )
