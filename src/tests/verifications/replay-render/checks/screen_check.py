"""Uses the real render screen and queue out of sight, on a throwaway neki folder."""
import subprocess
import sys
from pathlib import Path

from checking.stage import Part, Stage, map_of, run_part

TOOL = Path(__file__).parent / "screen-check" / "bin" / "Release" / "net48" / "ScreenCheck.exe"
LOGO = Path(__file__).parents[4] / "NekiAvatarPatch" / "Logo" / "menu-neki@2x.png"
SMALL = (160, 90)
IN_PLAY_SECOND, FROM_END_SECONDS = 3, 2


def frame(ffmpeg: str, video: Path, place: list[str], picture: Path) -> bytes:
    subprocess.run([ffmpeg, "-v", "error", "-y", *place, "-i", str(video),
                    "-frames:v", "1", str(picture)], check=True)
    return subprocess.run(
        [ffmpeg, "-v", "error", "-i", str(picture), "-vf", f"scale={SMALL[0]}:{SMALL[1]}",
         "-f", "rawvideo", "-pix_fmt", "gray", "-"], stdout=subprocess.PIPE, check=True).stdout


def spots(first: bytes, second: bytes) -> int:
    return sum(abs(a - b) > 25 for a, b in zip(first, second))


def tool(command: str, *arguments: object) -> int:
    done = subprocess.run([str(TOOL), command, *map(str, arguments)],
                          stdout=subprocess.PIPE, check=False)
    print(done.stdout.decode("utf-8", "replace").strip(), flush=True)
    return done.returncode


def expect(stage: Stage, command: str, *arguments: object) -> None:
    if code := tool(command, *arguments):
        stage.failed.append(f"{command} exit code {code}")


def replay_game(stage: Stage) -> tuple[object, ...]:
    return stage.osu, stage.folder, stage.replay, map_of(stage.replay, stage.osu)


def check_answers(stage: Stage) -> None:
    expect(stage, "scores", stage.osu, stage.game, stage.folder / "empty")


def check_button(stage: Stage) -> None:
    expect(stage, "button", stage.osu, stage.game, stage.folder / "empty")


def check_picture(stage: Stage) -> None:
    expect(stage, "picture", stage.osu, stage.game, stage.folder / "empty")


def check_strip(stage: Stage) -> None:
    expect(stage, "strip", stage.osu)


def check_page(height: int) -> Part:
    return lambda stage: expect(stage, "page", *replay_game(stage), stage.pictures, height)


def check_friends(height: int) -> Part:
    return lambda stage: expect(stage, "friends", stage.osu, stage.pictures, height)


def check_logo(height: int) -> Part:
    return lambda stage: expect(stage, "logo", stage.osu, LOGO, stage.pictures, height)


def check_queue(stage: Stage) -> None:
    expect(stage, "queue", *replay_game(stage), stage.pictures, stage.ffmpeg)


def check_restart(stage: Stage) -> None:
    """Filling the queue ends with the tool killing itself, so its exit code says nothing."""
    game = replay_game(stage)
    tool("fill", *game, stage.ffmpeg)
    expect(stage, "finish", *game, stage.ffmpeg)
    check_mods(stage)


def check_mods(stage: Stage) -> None:
    """The first video shows mods, the second does not; nothing else differs."""
    folder = stage.folder / "cache" / "nekiplus renders" / "videos"
    videos = sorted(folder.glob("*.mp4"), key=lambda path: path.stat().st_mtime)
    if len(videos) < 2:
        stage.check("there are two videos to compare", False, f"{len(videos)} found")
        return
    for name, place in (("in play", ["-ss", str(IN_PLAY_SECOND)]),
                        ("on the results screen", ["-sseof", f"-{FROM_END_SECONDS}"])):
        shown, hidden = (frame(stage.ffmpeg, video, place, stage.pictures / f"mods {word} {name}.png")
                         for video, word in zip(videos, ("on", "off")))
        changed = spots(shown, hidden)
        stage.check(f"mods off changes only a small part {name}",
                    0 < changed < len(shown) * 0.05, f"{changed} of {len(shown)} spots")


PARTS: dict[str, Part] = {
    "answers": check_answers, "button": check_button, "picture": check_picture,
    "strip": check_strip, "page-1080": check_page(1080), "page-720": check_page(720),
    "friends-1080": check_friends(1080), "friends-720": check_friends(720),
    "logo-1080": check_logo(1080), "logo-720": check_logo(720),
    "queue": check_queue, "restart": check_restart,
}

if __name__ == "__main__":
    sys.exit(run_part(PARTS))
