"""Picks a gif as profile picture in the real neki and looks if it moves."""
import itertools
import subprocess
import sys
import time
from pathlib import Path

from checking.file_window import FileAnswer
from checking.picture import Area
from checking.real_neki import own_errors
from checking.stage import Stage, run_part, set_config
from open_check import (ASIDE, CARD, LOCAL_PROFILE, LOGO, PLAY, SOLO, STILL_SECONDS, Visit,
                        visit)

PROFILE_SETTINGS = (963, 65)
ADD, CHANGE, REMOVE = (687, 459), (712, 459), (793, 459)
CARD_PICTURE, SONG_SELECT_CARD = Area(6, 6, 74, 76), Area(610, 610, 910, 720)
RED, BLUE, GOLD, GREEN = "C02040", "2040C0", "E0B020", "00FF00"
LEAST_PIXELS = 1500
FRAME_SECONDS, WATCH_SECONDS, BIG_GIF_SECONDS = 0.6, 4, 30
NAME = "tester"


def make_gif(stage: Stage, name: str, side: int) -> Path:
    """The colours fill the middle square. Neki cuts off the green sides."""
    gif = stage.folder / f"{name}.gif"
    inputs = [part for colour in (RED, BLUE) for part in (
        "-f", "lavfi", "-i", f"color=0x{colour}:s={side}x{side}:r=10:d={FRAME_SECONDS}")]
    pad = f"pad={side * 2}:{side}:{side // 2}:0:0x{GREEN}"
    run_ffmpeg(stage, *inputs, "-filter_complex",
               f"[0]{pad}[red];[1]{pad}[blue];[red][blue]concat=n=2", str(gif))
    return gif


def make_still(stage: Stage) -> Path:
    still = stage.folder / "still.png"
    run_ffmpeg(stage, "-f", "lavfi", "-i", f"color=0x{GOLD}:s=300x300", "-frames:v", "1", str(still))
    return still


def run_ffmpeg(stage: Stage, *arguments: str) -> None:
    subprocess.run([stage.ffmpeg, "-v", "error", "-y", *arguments], check=True)


def colours_seen(guest: Visit, area: Area, seconds: float) -> str:
    """The colours in the order they came. The main menu fades away from a resting mouse."""
    names = {"red": RED, "blue": BLUE, "gold": GOLD, "green": GREEN}
    seen: list[str] = []
    end = time.monotonic() + seconds
    for step in itertools.count():
        if time.monotonic() > end:
            break
        guest.remote.move(ASIDE[0] + step % 2, ASIDE[1])
        picture = guest.remote.picture()
        for name, code in names.items():
            colour = (int(code[:2], 16), int(code[2:4], 16), int(code[4:], 16))
            if picture.shows(colour, area) > LEAST_PIXELS and seen[-1:] != [name]:
                seen.append(name)
    return " ".join(seen)


def expect_moving(guest: Visit, name: str, area: Area, seconds: float = WATCH_SECONDS) -> None:
    seen = colours_seen(guest, area, seconds)
    guest.keep(name)
    guest.stage.check(name, "red blue red blue" in seen and "green" not in seen, seen)


def expect_only(guest: Visit, name: str, colour: str) -> None:
    seen = colours_seen(guest, CARD_PICTURE, WATCH_SECONDS)
    guest.keep(name)
    guest.stage.check(name, seen == colour, seen)


def open_settings(guest: Visit) -> None:
    for place in (CARD, LOCAL_PROFILE, PROFILE_SETTINGS):
        guest.remote.click(*place)
        time.sleep(STILL_SECONDS)


def close_settings(guest: Visit) -> None:
    guest.remote.press("escape")
    time.sleep(STILL_SECONDS)


def pick(guest: Visit, file: Path, button: tuple[int, int]) -> None:
    open_settings(guest)
    answer = FileAnswer(file)
    guest.remote.click(*button)
    guest.stage.check(f"{file.name} is picked", answer.finish(), "")
    time.sleep(STILL_SECONDS)
    close_settings(guest)


def open_menu(guest: Visit) -> None:
    guest.look("main menu", "Menu")
    guest.remote.click(*LOGO)
    time.sleep(STILL_SECONDS)


def saved_gifs(stage: Stage) -> list[Path]:
    return list((stage.folder / "data" / "profiles").glob("nekiplus_*.gif"))


def use_gif(guest: Visit) -> None:
    open_menu(guest)
    pick(guest, make_gif(guest.stage, "small", 400), ADD)
    expect_moving(guest, "the gif moves on the main menu", CARD_PICTURE)
    for place in (PLAY, SOLO):
        guest.remote.click(*place)
        time.sleep(STILL_SECONDS)
    guest.look("song select", "SelectPlay")
    expect_moving(guest, "the gif moves in song select", SONG_SELECT_CARD)


def change_gif(guest: Visit) -> None:
    open_menu(guest)
    expect_moving(guest, "the gif still moves after a restart", CARD_PICTURE)
    pick(guest, make_still(guest.stage), CHANGE)
    expect_only(guest, "a still picture ends the movement", "gold")
    pick(guest, make_gif(guest.stage, "big", 4000), CHANGE)
    expect_moving(guest, "a gif of 8000x4000 moves too", CARD_PICTURE, BIG_GIF_SECONDS)
    open_settings(guest)
    guest.remote.click(*REMOVE)
    time.sleep(STILL_SECONDS)
    close_settings(guest)
    expect_only(guest, "remove takes the picture away", "")
    pick(guest, make_gif(guest.stage, "small", 400), ADD)


def break_gif(guest: Visit) -> None:
    open_menu(guest)
    expect_only(guest, "a broken gif leaves the still picture", "red")
    errors = own_errors(guest.stage.pictures)
    guest.stage.check("only reading the broken gif fails",
                      len(errors) == 1 and "SmallGif.Read" in errors[0], errors)
    (guest.stage.pictures / "errors.txt").unlink()


def check_gif(stage: Stage) -> None:
    set_config(stage.folder, "Username", NAME)
    visit(stage, use_gif)
    visit(stage, change_gif)
    for gif in saved_gifs(stage):
        gif.write_bytes(b"GIF89a and nothing more")
    visit(stage, break_gif)
    stage.check("gifs of old pictures are gone", len(saved_gifs(stage)) == 1, saved_gifs(stage))


if __name__ == "__main__":
    sys.exit(run_part({"gif": check_gif}))
