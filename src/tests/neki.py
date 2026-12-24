"""Opens the real patched neki out of sight, to click, type and look around in it."""
import argparse
import contextlib
import re
import shutil
import sys
import tempfile
from pathlib import Path

from checking.places import TESTS, Places
from checking.real_neki import (keep_logs, last_words, leave_all_screens, own_errors, start,
                                take_control, wait_for_screen, wait_until_drawn)
from checking.remote import NekiGone, Remote, RemoteError
from checking.session import CannotRun, Session
from checking.stage import make_folder

HOME = TESTS / "runs" / "open-neki"
GAME = HOME / "game"
PIPE = "nekiplus-open-neki"
FIRST_SCREENS = ("Menu", "Rank")
NOT_OPEN = "no neki is open here. start one with: open"
DESCRIPTION = "one neki that stays open between commands and that nobody sees or hears."


def read_arguments() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description=DESCRIPTION)
    orders = parser.add_subparsers(dest="order", required=True)
    opening = orders.add_parser("open", help="patch neki if needed and open it")
    opening.add_argument("--replay", type=Path, help="start on this replay's results screen")
    orders.add_parser("screen", help="say which screen is open")
    picture = orders.add_parser("picture", help="save what neki shows")
    picture.add_argument("name", type=picture_name)
    for name in ("move", "click"):
        order = orders.add_parser(name, help=f"{name} at a place in the picture")
        order.add_argument("x", type=int)
        order.add_argument("y", type=int)
    orders.choices["click"].add_argument("--button", default="left",
                                         choices=("left", "right", "middle"))
    wheel = orders.add_parser("wheel", help="turn the wheel, below 0 is down")
    wheel.add_argument("steps", type=int)
    keys = orders.add_parser("key", help="press keys together, like: control a")
    keys.add_argument("names", nargs="+")
    typing = orders.add_parser("type", help="type a text")
    typing.add_argument("text")
    orders.add_parser("back", help="leave this screen")
    orders.add_parser("close", help="close neki")
    return parser.parse_args()


def picture_name(text: str) -> str:
    if not re.fullmatch(r"[\w -]+", text):
        raise argparse.ArgumentTypeError("use only letters, numbers, spaces, - and _")
    return text


def is_open() -> bool:
    try:
        Remote(PIPE).leave()
        return True
    except NekiGone:
        return False


def open_neki(replay: Path | None) -> str:
    if is_open():
        raise RemoteError("neki is already open here")
    shutil.rmtree(HOME, ignore_errors=True)
    GAME.mkdir(parents=True)
    places = Places.find(None, None)
    make_folder(places.neki.parent, str(places.osu), GAME)
    with tempfile.TemporaryDirectory(prefix="nekiplus-check-") as work:
        session = Session(places, HOME, Path(work))
        session.get_patched_neki()
        shutil.copytree(session.patched.parent, GAME, dirs_exist_ok=True)
    game = (GAME / "neki.exe").rename(GAME / "neki-render.exe")
    remote = take_control(
        start(game, HOME, PIPE, *([replay.resolve()] if replay else [])), PIPE)
    wait_for_screen(remote, *FIRST_SCREENS)
    wait_until_drawn(remote)
    return remote.screen()


def close_neki() -> str:
    """A neki that is gone already only needs its folder cleaned up."""
    if not GAME.exists():
        raise NekiGone("nothing to close")
    with contextlib.suppress(NekiGone):
        if not leave_all_screens(Remote(PIPE)):
            raise RemoteError("neki does not close")
    keep_logs(GAME, HOME)
    shutil.rmtree(GAME, ignore_errors=True)
    return "closed"


def obey(arguments: argparse.Namespace) -> str:
    if arguments.order == "open":
        return open_neki(arguments.replay)
    if arguments.order == "close":
        return close_neki()
    remote = Remote(PIPE)
    match arguments.order:
        case "picture":
            path = HOME / f"{arguments.name}.png"
            remote.picture().save(path)
            return str(path)
        case "move":
            remote.move(arguments.x, arguments.y)
        case "click":
            remote.click(arguments.x, arguments.y, arguments.button)
        case "wheel":
            remote.turn_wheel(arguments.steps)
        case "key":
            remote.press(*arguments.names)
        case "type":
            remote.type(arguments.text)
        case "back":
            remote.go_back()
    return remote.screen()


def explain(problem: RemoteError) -> str:
    if not isinstance(problem, NekiGone):
        return str(problem)
    return f"{problem}. {last_words(HOME)}" if GAME.exists() else NOT_OPEN


def main() -> int:
    try:
        print(obey(read_arguments()))
        for error in own_errors(HOME)[-1:]:
            print(f"nekiplus had an error, all are in {HOME / 'errors.txt'}: {error}")
        return 0
    except RemoteError as problem:
        print(explain(problem))
    except CannotRun as problem:
        print(problem.reason)
    return 1


if __name__ == "__main__":
    sys.exit(main())
