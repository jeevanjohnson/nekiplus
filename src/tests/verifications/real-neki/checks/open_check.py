"""Opens the real patched neki out of sight, uses it like a player and closes it."""
import contextlib
import os
import sys
import time
from collections.abc import Callable
from pathlib import Path
from statistics import fmean

from checking.picture import Area, Picture
from checking.real_neki import (keep_logs, last_words, leave_all_screens,
                                own_errors, start, take_control, wait_for_screen, wait_until,
                                wait_until_drawn)
from checking.remote import RemoteError
from checking.stage import Stage, read_config, run_part
from player_watch import PlayerWatch

STILL_SECONDS = 1
ANSWER_SECONDS = 10
LOGO, PLAY, SOLO = (640, 360), (850, 215), (800, 262)
FRIENDS_BUTTON = (253, 121)
FRIENDS_PAGE = Area(960, 140, 1250, 380)
FRIENDS_FIELD = Area(970, 98, 1180, 118)
MAPS = Area(860, 200, 1120, 560)
PAGE_IS_DARK = 25
OPTIONS, OPTIONS_TAB, LOGO_COLOURS = (850, 405), (30, 628), (400, 464)
IN_OPTIONS, NOTCHES_TO_THE_END = (250, 400), 10
EMPTY_SPOT, WHITE, CURSOR_PIXELS = (1000, 532), (255, 255, 255), 20
NEKI_HIDES_CURSOR_SECONDS = 7
HEX_BOX, LETTERS_TAB, DONE = (1010, 496), (1180, 97), (1204, 676)
BLUE, GOLD = (0x1B, 0x2A, 0x6B), (0xFF, 0xD1, 0x66)
MENU_LOGO = Area(480, 200, 850, 540)
SONG_SELECT_LOGO = Area(1130, 580, 1280, 720)
RENDER_VIDEO, NOWHERE = (1080, 700), (700, 600)
RENDER_BUTTON = Area(1110, 682, 1200, 707)
RESULTS_SCORE = Area(10, 120, 530, 180)
MANY_PIXELS, SOME_PIXELS = 10_000, 500
ASIDE = (600, 650)
OPTIONS_LIST = Area(90, 170, 455, 650)
SCORE_SWITCH = Area(404, 350, 443, 374)
FAST = Area(362, 518, 438, 538)
PAUSE_SWITCH = Area(404, 575, 443, 599)
RESET_PAUSE = (309, 587)
DRAGGED_TO = (424, 200)
SAVED_OPTIONS = {"NekiPlusShowScoreOnPpBoards": "0", "NekiPlusRenderSpeed": "Fast",
                 "NekiPlusRenderPause": "1"}
CARD, SONG_SELECT_CARD = (100, 30), (760, 670)
NEKIPLUS_PROFILE, LOCAL_PROFILE, CLOSE = (640, 148), (640, 222), (640, 297)
MENU_IS_DARK = 25
UNDER_BUTTONS = Area(700, 380, 1000, 540)
UNDER_CARD = Area(5, 84, 240, 125)
BORDER, ON_BORDER = Area(8, 86, 180, 128), (240, 118)
SONG_SELECT_NUMBER, ON_SONG_SELECT_BORDER = Area(866, 618, 888, 632), (640, 625)
BORDER_DROPS_SECONDS = 7
WORDS_ARE_LIGHT, WINDOW_IS_OVER_IT, WORDS_STAND_OUT = 130, 20, 4
USERNAME_BOX, PLAYS_FILTER = (268, 344), Area(266, 117, 1015, 137)
OPTIONS_BACK, NEW_NAME = (40, 687), "tester"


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


def shows_colours(picture: Picture, area: Area, least: int) -> bool:
    return picture.shows(BLUE, area) > least and picture.shows(GOLD, area) > least / 10


def shows_cursor(picture: Picture, place: tuple[int, int]) -> bool:
    x, y = place
    return picture.shows(WHITE, Area(x - 8, y - 8, x + 8, y + 8)) > CURSOR_PIXELS


def keep_cursor_moving(guest: Visit) -> None:
    """The main menu hides a cursor that neki thinks is left alone."""
    x, y = EMPTY_SPOT
    end = time.monotonic() + NEKI_HIDES_CURSOR_SECONDS
    while time.monotonic() < end:
        for step in range(10):
            guest.remote.move(x + step, y)
        time.sleep(0.1)
    guest.remote.move(x, y)


def pick_logo_colours(guest: Visit) -> None:
    guest.look("main menu", "Menu")
    for place in (LOGO, OPTIONS, OPTIONS_TAB):
        guest.remote.click(*place)
        time.sleep(STILL_SECONDS)
    guest.remote.move(*IN_OPTIONS)
    for _ in range(NOTCHES_TO_THE_END):
        guest.remote.turn_wheel(-1)
        time.sleep(STILL_SECONDS / 5)
    guest.keep_when_still("options", OPTIONS_LIST)
    guest.remote.click(*LOGO_COLOURS)
    keep_cursor_moving(guest)
    guest.expect("the cursor stays while it moves over nekiplus's page",
                 lambda now: shows_cursor(now, EMPTY_SPOT))
    time.sleep(NEKI_HIDES_CURSOR_SECONDS)
    guest.expect("the cursor stays when it rests there",
                 lambda now: shows_cursor(now, EMPTY_SPOT))
    guest.remote.click(*HEX_BOX)
    guest.remote.type("1b2a6b")
    guest.remote.click(*LETTERS_TAB)
    guest.remote.click(*HEX_BOX)
    guest.remote.type("ffd166")
    guest.expect("the logo changes while picking",
                 lambda now: shows_colours(now, MENU_LOGO, MANY_PIXELS))
    guest.remote.click(*DONE)
    time.sleep(STILL_SECONDS)
    guest.expect("the cursor stays when the page closes",
                 lambda now: shows_cursor(now, DONE))
    guest.remote.move(*EMPTY_SPOT)
    guest.expect("the cursor shows on the menu",
                 lambda now: shows_cursor(now, EMPTY_SPOT))
    time.sleep(NEKI_HIDES_CURSOR_SECONDS)
    guest.expect("neki still hides a resting cursor on its menu",
                 lambda now: not shows_cursor(now, EMPTY_SPOT))


def find_logo_colours(guest: Visit) -> None:
    guest.look("main menu after a restart", "Menu")
    guest.expect("the colours are back after a restart",
                 lambda now: shows_colours(now, MENU_LOGO, MANY_PIXELS))
    for place in (LOGO, PLAY, SOLO):
        guest.remote.click(*place)
        time.sleep(STILL_SECONDS)
    guest.look("song select", "SelectPlay")
    guest.expect("song select has the colours too",
                 lambda now: shows_colours(now, SONG_SELECT_LOGO, SOME_PIXELS))


def use_logo_colours(stage: Stage) -> None:
    visit(stage, pick_logo_colours)
    visit(stage, find_logo_colours)


def drag_options(guest: Visit, start: Picture) -> None:
    guest.remote.drag(SCORE_SWITCH.middle, DRAGGED_TO)
    guest.remote.move(*ASIDE)
    dragged = guest.keep_when_still("dragged options", OPTIONS_LIST)
    guest.stage.check("dragging a card scrolls the options",
                      dragged.differs(start, OPTIONS_LIST), "")
    guest.remote.click(*OPTIONS_TAB)
    guest.remote.move(*ASIDE)
    guest.expect("dragging from a switch does not press it",
                 lambda now: not now.differs(start, OPTIONS_LIST)
                 and not now.differs(start, SCORE_SWITCH))


def change_options(guest: Visit) -> None:
    guest.look("main menu", "Menu")
    for place in (LOGO, OPTIONS, OPTIONS_TAB):
        guest.remote.click(*place)
        time.sleep(STILL_SECONDS)
    guest.remote.move(*ASIDE)
    start = guest.keep_when_still("options tab", OPTIONS_LIST)
    drag_options(guest, start)
    for name, area in (("score", SCORE_SWITCH), ("speed", FAST), ("pause", PAUSE_SWITCH)):
        guest.remote.click(*area.middle)
        guest.remote.move(*ASIDE)
        guest.expect(f"a click changes the {name} option",
                     lambda now, area=area: now.differs(start, area))
    guest.remote.click(*RESET_PAUSE)
    guest.remote.move(*ASIDE)
    guest.expect("reset turns the pause option back",
                 lambda now: not now.differs(start, PAUSE_SWITCH))
    guest.remote.type("file name")
    guest.expect("the search finds nekiplus's options",
                 lambda now: now.differs(start, OPTIONS_LIST))


def check_options(stage: Stage) -> None:
    visit(stage, change_options)
    saved = {key: read_config(stage.folder, key) for key in SAVED_OPTIONS}
    stage.check("neki saves the options", saved == SAVED_OPTIONS, saved)


def open_profile_menu(guest: Visit, name: str, card: tuple[int, int]) -> Picture:
    guest.remote.click(*card)
    guest.expect(f"{name}: a click on the card opens the profile menu",
                 lambda now: now.part(UNDER_BUTTONS).light < MENU_IS_DARK)
    return guest.keep_when_still(f"{name} profile menu", PLAYS_FILTER)


def expect_border(guest: Visit, name: str, before: Picture, border: Area,
                  spot: tuple[int, int]) -> None:
    """The words from before are still there. On top of the window, or lit up by the
    mouse, they would be far brighter. Artwork can be as bright, but not in their shape."""
    guest.remote.move(*spot)
    words = before.part(border)
    guest.expect(f"the notification border shows through the {name}, also under the mouse",
                 lambda now: shows_words(now.part(border), words))


def shows_words(now: Picture, words: Picture) -> bool:
    is_word = [light > WORDS_ARE_LIGHT for light in words.greens]
    in_words = [light for light, word in zip(now.greens, is_word, strict=True) if word]
    beside = [light for light, word in zip(now.greens, is_word, strict=True) if not word]
    return (now.brightest < WINDOW_IS_OVER_IT and bool(in_words)
            and fmean(in_words) - fmean(beside) > WORDS_STAND_OUT)


def expect_border_awake(guest: Visit) -> None:
    guest.remote.move(*ON_BORDER)
    guest.expect("the mouse lights up the border again when the menu is closed",
                 lambda now: now.part(BORDER).brightest > WORDS_ARE_LIGHT)


def expect_menu_closed(guest: Visit, name: str) -> None:
    guest.expect(name, lambda now: now.part(UNDER_BUTTONS).light > MENU_IS_DARK)


def use_profile_menu(guest: Visit) -> None:
    guest.look("main menu", "Menu")
    guest.remote.click(*LOGO)
    time.sleep(STILL_SECONDS)
    before = guest.keep_when_still("under the card", UNDER_CARD)

    open_profile_menu(guest, "guest", CARD)
    expect_border(guest, "profile menu", before, BORDER, ON_BORDER)
    guest.remote.click(*CLOSE)
    expect_menu_closed(guest, "close closes the menu")
    expect_border_awake(guest)
    open_profile_menu(guest, "again", CARD)
    guest.remote.press("escape")
    expect_menu_closed(guest, "escape closes the menu")

    open_profile_menu(guest, "nekiplus", CARD)
    guest.remote.click(*NEKIPLUS_PROFILE)
    expect_menu_closed(guest, "the nekiplus button closes the menu")
    guest.expect("a message shows under the card",
                 lambda now: now.differs(before, UNDER_CARD))

    open_profile_menu(guest, "without a name", CARD)
    guest.remote.click(*LOCAL_PROFILE)
    time.sleep(STILL_SECONDS)
    guest.remote.click(*USERNAME_BOX)
    guest.remote.type(NEW_NAME)
    guest.remote.press("enter")
    guest.remote.click(*OPTIONS_BACK)
    time.sleep(STILL_SECONDS)

    before = guest.keep("border before the top plays")
    menu = open_profile_menu(guest, "with a name", CARD)
    guest.remote.click(*LOCAL_PROFILE)
    plays = guest.keep_when_still("top plays", PLAYS_FILTER)
    guest.stage.check("the local button opens the top plays",
                      plays.differs(menu, PLAYS_FILTER)
                      and plays.part(UNDER_BUTTONS).light < MENU_IS_DARK, "")
    expect_border(guest, "top plays", before, BORDER, ON_BORDER)
    guest.remote.press("escape")
    expect_menu_closed(guest, "escape closes the top plays")


def use_profile_menu_in_song_select(guest: Visit) -> None:
    guest.look("main menu before song select", "Menu")
    for place in (LOGO, PLAY, SOLO):
        guest.remote.click(*place)
        time.sleep(STILL_SECONDS)
    guest.look("song select", "SelectPlay")
    time.sleep(BORDER_DROPS_SECONDS)
    before = guest.keep("border in song select")
    open_profile_menu(guest, "song select", SONG_SELECT_CARD)
    expect_border(guest, "menu in song select", before,
                  SONG_SELECT_NUMBER, ON_SONG_SELECT_BORDER)
    guest.remote.click(*CLOSE)
    expect_menu_closed(guest, "close goes back to song select")


def check_profile_menu(stage: Stage) -> None:
    visit(stage, use_profile_menu)
    visit(stage, use_profile_menu_in_song_select)
    name = read_config(stage.folder, "Username")
    stage.check("without a name the local button opens the username option",
                name == NEW_NAME, name)


WALKS: dict[str, Callable[[Stage], None]] = {
    "menu": lambda stage: visit(stage, look_at_menu),
    "scores": lambda stage: visit(stage, look_at_scores, stage.replay),
    "logo": use_logo_colours,
    "options": check_options,
    "profile": check_profile_menu,
    "input": lambda stage: visit(stage, use_mouse_and_keys),
}

if __name__ == "__main__":
    sys.exit(run_part(WALKS))
