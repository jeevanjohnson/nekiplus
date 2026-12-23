"""Uses the real render screen and queue out of sight, on a throwaway neki folder."""
import hashlib
import subprocess
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
from render_check import make_folder

TOOL = Path(__file__).parent / "screen-check" / "bin" / "Release" / "net48" / "ScreenCheck.exe"
SMALL = (160, 90)
IN_PLAY_SECOND, FROM_END_SECONDS = 3, 2


def map_of(replay: Path, osu: Path) -> Path:
    """A replay names its map only by the hash of the map's file."""
    data = replay.read_bytes()
    wanted = data[7:7 + data[6]].decode("ascii")
    return next(path for path in (osu / "Songs").rglob("*.osu")
                if hashlib.md5(path.read_bytes()).hexdigest() == wanted)


def frame(ffmpeg: str, video: Path, place: list[str], picture: Path) -> bytes:
    subprocess.run([ffmpeg, "-v", "error", "-y", *place, "-i", str(video),
                    "-frames:v", "1", str(picture)], check=True)
    return subprocess.run(
        [ffmpeg, "-v", "error", "-i", str(picture), "-vf", f"scale={SMALL[0]}:{SMALL[1]}",
         "-f", "rawvideo", "-pix_fmt", "gray", "-"], stdout=subprocess.PIPE, check=True).stdout


def spots(first: bytes, second: bytes) -> int:
    return sum(abs(a - b) > 25 for a, b in zip(first, second))


def check_mods(ffmpeg: str, videos: list[Path], pictures: Path) -> int:
    """The first video shows mods, the second does not; nothing else differs."""
    failures = 0
    for name, place in (("in play", ["-ss", str(IN_PLAY_SECOND)]),
                        ("on the results screen", ["-sseof", f"-{FROM_END_SECONDS}"])):
        shown, hidden = (frame(ffmpeg, video, place, pictures / f"mods {word} {name}.png")
                         for video, word in zip(videos, ("on", "off")))
        changed = spots(shown, hidden)
        passed = 0 < changed < len(shown) * 0.05
        failures += not passed
        print("PASS" if passed else "FAIL", f"mods off changes only a small part {name}",
              f"{changed} of {len(shown)} spots")
    return failures


def main() -> int:
    neki, osu, work, replay, pictures, ffmpeg = sys.argv[1:7]
    make_folder(Path(neki), osu, Path(work))
    shots = Path(pictures)
    shots.mkdir(parents=True, exist_ok=True)
    game = [osu, work, replay, str(map_of(Path(replay), Path(osu)))]

    def run(*arguments: str) -> int:
        done = subprocess.run([str(TOOL), *arguments], stdout=subprocess.PIPE, check=False)
        print(done.stdout.decode("utf-8", "replace").strip())
        return done.returncode

    failures = run("strip", osu)
    failures += run("scores", osu, str(Path(work) / "neki-render.exe"), str(Path(work) / "empty"))
    failures += run("button", osu, str(Path(work) / "neki-render.exe"), str(Path(work) / "empty"))
    failures += run("page", *game, str(shots / "1080"), "1080")
    failures += run("page", *game, str(shots / "720"), "720")
    for height in ("1080", "720"):
        failures += run("friends", osu, str(shots / f"friends {height}"), height)
    failures += run("queue", *game, str(shots / "queue"), ffmpeg)
    run("fill", *game, ffmpeg)
    failures += run("finish", *game, ffmpeg)
    videos = Path(work) / "cache" / "nekiplus renders" / "videos"
    failures += check_mods(ffmpeg, sorted(videos.glob("*.mp4"), key=lambda path: path.stat().st_mtime), shots)
    print(f"all failures={failures}")
    return failures


if __name__ == "__main__":
    sys.exit(main())
