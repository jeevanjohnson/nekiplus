"""Opens the real patched neki out of sight, uses it like a player and closes it."""
import contextlib
import os
import sys
import time
from collections.abc import Callable
from pathlib import Path

from checking.picture import Area, Picture
from checking.real_neki import (keep_logs, last_words, leave_all_screens,
                                own_errors, start, take_control, wait_for_screen, wait_until,
                                wait_until_drawn)
from checking.remote import RemoteError
from checking.stage import Stage, run_part
from player_watch import PlayerWatch

STILL_SECONDS = 1
ANSWER_SECONDS = 10
LOGO, PLAY, SOLO = (640, 360), (850, 215), (800, 262)
FRIENDS_BUTTON = (253, 121)
FRIENDS_PAGE = Area(960, 140, 1250, 380)
FRIENDS_FIELD = Area(970, 98, 1180, 118)
MAPS = Area(860, 200, 1120, 560)
PAGE_IS_DARK = 25
RENDER_VIDEO, NOWHERE = (1080, 700), (700, 600)
RENDER_BUTTON = Area(1110, 682, 1200, 707)
RESULTS_SCORE = Area(10, 120, 530, 180)


class WrongScreen(Exception):
    """Nothing after this can be right, and its FAIL line is already printed."""


class Visit:
    """One neki from opening to closing."""

    def __init__(self, stage: Stage, *files: Path) -> None:
        self.stage = stage
        pipe = f"nekiplus-check-{os.getpid()}"
        self.process = start(stage.game, stage.pictures, pipe, *files)
        self.watch = PlayerWatch(self.process.process_id)
        self.remote = take_control(self.process, pipe)

    def look(self, name: str, screen: str) -> None:
        opened = wait_for_screen(self.remote, screen)
        self.stage.check(f"the {name} opens", opened, self.remote.screen())
        if not opened:
            raise WrongScreen(name)
        drawn = wait_until_drawn(self.remote)
        picture = self.keep(name)
        self.stage.check(f"neki draws the {name}", drawn, f"light {picture.light:.1f}")

    def keep(self, name: str) -> Picture:
        picture = self.remote.picture()
        picture.save(self.stage.pictures / f"{name}.png")
        return picture

    def keep_when_still(self, name: str, area: Area) -> Picture:
        """A list that is still sliding would look like an answer."""
        last = self.remote.picture()

        def is_still() -> bool:
            nonlocal last
            time.sleep(STILL_SECONDS)
            before, last = last, self.remote.picture()
            return not last.differs(before, area)

        self.stage.check(f"{name} is still", wait_until(is_still, ANSWER_SECONDS), "")
        return self.keep(name)

    def expect(self, name: str, is_right: Callable[[Picture], bool]) -> None:
        passed = wait_until(lambda: is_right(self.remote.picture()), ANSWER_SECONDS)
        self.keep(name)
        self.stage.check(name, passed, "")

    def close(self) -> None:
        """Neki's logs are kept also when it crashed."""
        ended = leave_all_screens(self.remote)
        code = self.process.wait(ANSWER_SECONDS)
        self.process.stop()
        self.watch.finish()
        self.stage.check("neki closes without an error", ended and code == 0, f"exit code {code}")
        self.stage.check("the player's screen, keyboard and mouse are left alone",
                         self.watch.looks > 0 and not self.watch.seen,
                         f"looked {self.watch.looks} times {sorted(self.watch.seen)}")
        errors = own_errors(self.stage.pictures)
        self.stage.check("nekiplus causes no error inside neki", not errors, " ".join(errors[:1]))
        keep_logs(self.stage.folder, self.stage.pictures)


def visit(stage: Stage, walk: Callable[[Visit], None], *files: Path) -> None:
    try:
        guest = Visit(stage, *files)
    except RemoteError as problem:
        stage.check("neki can be used", False, f"{problem}: {last_words(stage.pictures)}")
        return
    try:
        with contextlib.suppress(WrongScreen):
            walk(guest)
        guest.remote.screen()
        stage.check("neki stays open until it is asked to close", True, "")
    except RemoteError as problem:
        stage.check("neki stays open until it is asked to close", False,
                    f"{problem}: {last_words(stage.pictures)}")
    finally:
        guest.close()


def look_at_menu(guest: Visit) -> None:
    guest.look("main menu", "Menu")


def look_at_scores(guest: Visit) -> None:
    guest.look("results screen", "Rank")
    use_render_button(guest)
    guest.remote.go_back()
    guest.look("song select", "SelectPlay")


def use_render_button(guest: Visit) -> None:
    guest.remote.move(*NOWHERE)
    calm = guest.keep_when_still("render video", RENDER_BUTTON)
    guest.remote.move(*RENDER_VIDEO)
    guest.expect("render video lights up under the mouse",
                 lambda now: now.differs(calm, RENDER_BUTTON))
    guest.remote.move(*NOWHERE)
    guest.expect("render video calms down again",
                 lambda now: not now.differs(calm, RENDER_BUTTON))
    guest.remote.click(*RENDER_VIDEO)
    guest.expect("render video opens the render screen",
                 lambda now: now.differs(calm, RESULTS_SCORE))
    guest.remote.press("escape")
    guest.expect("escape shows the results again",
                 lambda now: not now.differs(calm, RESULTS_SCORE))


def use_mouse_and_keys(guest: Visit) -> None:
    guest.look("main menu", "Menu")
    for place in (LOGO, PLAY, SOLO):
        guest.remote.click(*place)
        time.sleep(STILL_SECONDS)
    guest.look("song select", "SelectPlay")

    every_map = guest.keep_when_still("every map", MAPS)
    guest.remote.type("Zz!")
    guest.expect("typing searches", lambda now: now.differs(every_map, MAPS))
    no_map = guest.keep_when_still("no map", MAPS)
    guest.remote.press("escape")
    guest.expect("escape shows the maps again", lambda now: now.differs(no_map, MAPS))

    guest.remote.click(*FRIENDS_BUTTON)
    guest.expect("a click opens the friends page",
                 lambda now: now.part(FRIENDS_PAGE).light < PAGE_IS_DARK)
    field = guest.keep_when_still("empty friend field", FRIENDS_FIELD)
    guest.remote.type("Cookie")
    guest.expect("the friends page takes the text", lambda now: now.differs(field, FRIENDS_FIELD))
    guest.expect("neki does not get that text", lambda now: not now.differs(field, FRIENDS_PAGE))


WALKS: dict[str, Callable[[Stage], None]] = {
    "menu": lambda stage: visit(stage, look_at_menu),
    "scores": lambda stage: visit(stage, look_at_scores, stage.replay),
    "input": lambda stage: visit(stage, use_mouse_and_keys),
}

if __name__ == "__main__":
    sys.exit(run_part(WALKS))
