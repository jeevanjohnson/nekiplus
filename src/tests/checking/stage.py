"""A throwaway neki folder with the patched game, and what every replay check shares."""
import hashlib
import json
import shutil
import sys
import tempfile
from collections.abc import Callable
from dataclasses import dataclass
from pathlib import Path

SECRETS = {"Username", "Password", "DiscordBotToken", "OsuApiClientId",
           "OsuApiClientSecret", "CredentialEndpoint"}
WIDTH, HEIGHT, RATE = 1280, 720, 60
KNOWN_MAPS = Path(tempfile.gettempdir()) / "nekiplus-check-maps.json"


@dataclass(frozen=True)
class Stage:
    neki: Path
    osu: Path
    patched: Path
    folder: Path
    replay: Path
    speed: float
    ffmpeg: str
    pictures: Path
    failed: list[str]

    @property
    def game(self) -> Path:
        return self.folder / "neki-render.exe"

    def check(self, name: str, passed: bool, detail: object) -> None:
        print("PASS" if passed else "FAIL", name, detail, flush=True)
        if not passed:
            self.failed.append(name)

    def set_up(self) -> None:
        make_folder(self.neki, str(self.osu), self.folder)
        shutil.copy2(self.patched, self.game)
        shutil.copy2(self.patched.with_name("NekiPlus.Runtime.dll"), self.folder)
        self.pictures.mkdir(parents=True, exist_ok=True)


Part = Callable[[Stage], None]


def run_part(parts: dict[str, Part]) -> int:
    part, neki, osu, patched, folder, replay, speed, ffmpeg, pictures = sys.argv[1:10]
    stage = Stage(Path(neki), Path(osu), Path(patched), Path(folder), Path(replay),
                  float(speed), ffmpeg, Path(pictures), [])
    stage.set_up()
    parts[part](stage)
    return 1 if stage.failed else 0


def make_folder(neki: Path, osu: str, folder: Path) -> None:
    for name in ("databases", "native", "config"):
        shutil.copytree(neki / "data" / name, folder / "data" / name)
    (folder / "data" / "replays").mkdir()
    (folder / "data" / "replays.moved").write_text("done\r\n")
    (folder / "neki.ini").write_text(
        f"OsuFolder = {osu}\nFullyOffline = true\nSkipLauncher = true\n", "utf-8-sig")
    wanted = {"Width": WIDTH, "Height": HEIGHT, "FrameSync": "Unlimited", "Fullscreen": 0,
              "Letterboxing": 0, "LowLatencyAudio": 0, "VolumeUniversal": 100, "VolumeInactive": 100,
              "VolumeMusic": 80, "VolumeHitSound": 80, "VolumeEffect": 80, "Offset": 0, "DiscordRichPresence": 0,
              "DiscordBotEnabled": 0, "OsuApiEnabled": 0, "CheckBeatmapUpdates": 0}
    for config in (folder / "data" / "config").glob("*.cfg"):
        lines = config.read_text("utf-8-sig").splitlines()
        kept = [line for line in lines
                if line.split("=")[0].strip() not in SECRETS | wanted.keys()]
        if config.name != "neki.cfg":
            kept += [f"{key} = {value}" for key, value in wanted.items()]
        config.write_text("\n".join(kept) + "\n", "utf-8")


def set_config(folder: Path, key: str, value: int | str) -> None:
    for config in (folder / "data" / "config").glob("neki.*.cfg"):
        lines = [line for line in config.read_text("utf-8").splitlines()
                 if line.split("=")[0].strip() != key]
        config.write_text("\n".join([*lines, f"{key} = {value}"]) + "\n", "utf-8")


def read_config(folder: Path, key: str) -> str:
    lines = [line for config in (folder / "data" / "config").glob("neki.*.cfg")
             for line in config.read_text("utf-8").splitlines()]
    return next((line.partition("=")[2].strip() for line in lines
                 if line.split("=")[0].strip() == key), "")


def map_hash(replay: Path) -> str:
    """A replay names its map only by the hash of the map's file."""
    data = replay.read_bytes()
    return data[7:7 + data[6]].decode("ascii")


def is_map(path: Path, wanted: str) -> bool:
    return path.is_file() and hashlib.md5(path.read_bytes()).hexdigest() == wanted


def known_maps() -> dict[str, str]:
    try:
        return json.loads(KNOWN_MAPS.read_text("utf-8"))
    except (OSError, ValueError):
        return {}


def map_of(replay: Path, osu: Path) -> Path:
    """Looking through every song is slow, so the answer is kept for the next run."""
    wanted = map_hash(replay)
    maps = known_maps()
    known = Path(maps.get(wanted, ""))
    if is_map(known, wanted):
        return known
    found = next((path for path in (osu / "Songs").rglob("*.osu") if is_map(path, wanted)), None)
    if not found:
        sys.exit("the map of this replay is not installed")
    KNOWN_MAPS.write_text(json.dumps({**maps, wanted: str(found)}), "utf-8")
    return found
