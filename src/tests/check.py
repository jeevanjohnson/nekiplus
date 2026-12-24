"""Runs any check by name and exits 0 only when all of them ran and passed."""
import argparse
import shutil
import sys
import tempfile
import time
from datetime import datetime
from pathlib import Path

from checking.catalog import CHECKS, Check, pick
from checking.places import TESTS, Places
from checking.report import explain, summary_line
from checking.session import Session

WORK_PREFIX = "nekiplus-check-"
DAY = 24 * 60 * 60
DESCRIPTION = "run checks by name: a feature, one part of it, or all."


def read_arguments() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description=DESCRIPTION)
    parser.add_argument("names", nargs="*", help="like friend-ranking, friend-ranking/patched or all")
    parser.add_argument("--list", action="store_true", help="show every name")
    parser.add_argument("--evidence", type=Path, help="folder for the full output")
    parser.add_argument("--replay", type=Path, help="the .osr file replay-render uses")
    parser.add_argument("--speed", help="that replay's speed, 1 without dt or ht")
    arguments = parser.parse_args()
    if bool(arguments.replay) != bool(arguments.speed):
        parser.error("--replay and --speed go together")
    return arguments


def show_names() -> None:
    print("all")
    for check in CHECKS:
        print(check.name)


def remove_old_work() -> None:
    """A run that was killed could not throw its own folder away."""
    for folder in Path(tempfile.gettempdir()).glob(f"{WORK_PREFIX}*/"):
        if time.time() - folder.stat().st_mtime > DAY:
            shutil.rmtree(folder, ignore_errors=True)


def run_all(checks: list[Check], session: Session, options: str) -> int:
    started = time.monotonic()
    failed = 0
    for check in checks:
        result = session.run(check)
        print(summary_line(result), flush=True)
        if not result.passed:
            failed += 1
            print(explain(result, options), flush=True)
    seconds = time.monotonic() - started
    print(f"failures={failed} of {len(checks)} checks, {seconds:.1f}s")
    return 1 if failed else 0


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8")
    arguments = read_arguments()
    if arguments.list or not arguments.names:
        show_names()
        return 0 if arguments.list else 2
    checks, unknown = pick(arguments.names)
    if unknown:
        print(f"no check is called {', '.join(unknown)}. --list shows every name.")
        return 2

    stamp = datetime.now().strftime("%Y%m%d-%H%M%S-%f")
    evidence = (arguments.evidence or TESTS / "runs" / stamp).resolve()
    places = Places.find(arguments.replay, arguments.speed)
    options = f' --replay "{places.replay}" --speed {places.speed}' if arguments.replay else ""
    remove_old_work()
    work = Path(tempfile.mkdtemp(prefix=WORK_PREFIX))
    try:
        return run_all(checks, Session(places, evidence, work), options)
    finally:
        shutil.rmtree(work, ignore_errors=True)


if __name__ == "__main__":
    sys.exit(main())
