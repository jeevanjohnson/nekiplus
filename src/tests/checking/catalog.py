"""Every check there is, and the command behind it."""
import sys
from collections.abc import Callable
from dataclasses import dataclass
from pathlib import Path

from checking.places import SOURCE, TESTS, VERIFICATIONS, Places

MINUTE = 60


@dataclass(frozen=True)
class Room:
    """What one check gets to work with. The scratch folder is thrown away."""
    places: Places
    patched: Path
    evidence: Path
    scratch: Path


@dataclass(frozen=True)
class Check:
    name: str
    command: Callable[[Room], list[str]]
    limit: float = 5 * MINUTE
    patched: bool = False
    neki_closed: bool = False
    hidden: bool = False
    replay: bool = False
    screen_tool: bool = False
    must_fail: bool = False
    in_all: bool = True

    @property
    def feature(self) -> str:
        return self.name.split("/")[0]


def unit(feature: str, *words: str) -> Check:
    wanted = "|".join(f"FullyQualifiedName~{word}" for word in words)
    command = ["dotnet", "test", str(SOURCE / "NekiPlus.Tests"), "--filter", wanted]
    return Check(f"{feature}/unit", lambda room: command, in_all=False)


def game(name: str, script: str, original: bool = False) -> Check:
    feature = name.split("/")[0]
    path = VERIFICATIONS / feature / "checks" / script

    def command(room: Room) -> list[str]:
        exe = room.places.neki if original else room.patched
        return [room.places.old_powershell, "-NoProfile", "-ExecutionPolicy", "Bypass",
                "-File", str(path), "-Exe", str(exe), "-OsuFolder", str(room.places.osu)]

    return Check(name, command, patched=not original, must_fail=original)


def all_unit_tests(room: Room) -> list[str]:
    return ["dotnet", "test", str(SOURCE / "NekiPlus.Tests")]


def own_tests(room: Room) -> list[str]:
    return [sys.executable, "-B", str(TESTS / "test_checking.py")]


def avatar_gate(room: Room) -> list[str]:
    script = VERIFICATIONS / "neki-avatar-gate" / "checks" / "run.sh"
    return [room.places.bash, script.as_posix(), room.evidence.as_posix()]


def launch(room: Room) -> list[str]:
    script = VERIFICATIONS / "launch-progress" / "checks" / "run.ps1"
    return ["pwsh", "-NoProfile", "-ExecutionPolicy", "Bypass",
            "-File", str(script), str(room.scratch)]


def stage(name: str, script: str, part: str = "", replay: bool = True,
          home: str = "replay-render") -> Check:
    path = VERIFICATIONS / home / "checks" / script
    wanted = part or name.split("/")[1]

    def command(room: Room) -> list[str]:
        places = room.places
        return [sys.executable, "-B", str(path), wanted, str(places.neki.parent),
                str(places.osu), str(room.patched), str(room.scratch), str(places.replay),
                places.speed, str(places.ffmpeg), str(room.evidence)]

    return Check(name, command, limit=15 * MINUTE, patched=True, replay=replay,
                 screen_tool=script == "screen_check.py")


CHECKS: tuple[Check, ...] = (
    Check("check-command/unit", own_tests),
    Check("unit", all_unit_tests),
    unit("auto-update", "UpdateTests"),
    unit("friend-panel", "Friend"),
    stage("friend-panel/button", "screen_check.py", replay=False),
    stage("friend-panel/picture", "screen_check.py", replay=False),
    stage("friend-panel/page-1080", "screen_check.py", "friends-1080", replay=False),
    stage("friend-panel/page-720", "screen_check.py", "friends-720", replay=False),
    unit("friend-profiles", "FriendProfile"),
    game("friend-profiles/patched", "profile-check.ps1"),
    unit("friend-ranking", "FriendRanking", "FriendColour", "RankingMenu"),
    game("friend-ranking/patched", "friend-check.ps1"),
    unit("gif-pictures", "Gif"),
    stage("gif-pictures/game", "gif_check.py", "gif", replay=False, home="real-neki"),
    unit("global-ranking-pp", "PpOrder", "RankingMenu", "PersonalBest"),
    game("global-ranking-pp/patched", "patched-check.ps1"),
    unit("in-game-scoreboard-pp", "InGameScoreboard"),
    game("in-game-scoreboard-pp/patched", "patched-check.ps1"),
    unit("launch-progress", "Launching"),
    Check("launch-progress/launch", launch, limit=15 * MINUTE, neki_closed=True,
          hidden=True),
    unit("launcher", "PatchedGame", "NekiLocator"),
    Check("neki-avatar-gate/patched", avatar_gate, patched=True),
    unit("logo", "Logo"),
    stage("logo/page-1080", "screen_check.py", "logo-1080", replay=False),
    stage("logo/page-720", "screen_check.py", "logo-720", replay=False),
    stage("logo/game", "open_check.py", "logo", replay=False, home="real-neki"),
    unit("map-place", "Places"),
    game("map-place/patched", "place-check.ps1"),
    unit("neki-window", "NekiWindowChoice"),
    unit("notifications", "NoticeList", "GameUpdate", "UpdateTests"),
    stage("real-neki/menu", "open_check.py", replay=False, home="real-neki"),
    stage("real-neki/scores", "open_check.py", home="real-neki"),
    stage("real-neki/input", "open_check.py", replay=False, home="real-neki"),
    stage("real-neki/options", "open_check.py", replay=False, home="real-neki"),
    stage("real-neki/profile", "open_check.py", replay=False, home="real-neki"),
    unit("replay-render", "Rendering"),
    game("replay-render/hooks", "jit-check.ps1"),
    game("replay-render/hooks-control", "jit-check.ps1", original=True),
    stage("replay-render/whole", "render_check.py"),
    stage("replay-render/clip", "render_check.py"),
    stage("replay-render/look", "render_check.py"),
    stage("replay-render/gamma", "render_check.py"),
    stage("replay-render/sound", "render_check.py"),
    stage("replay-render/preview", "preview_check.py"),
    stage("replay-render/strip", "screen_check.py", replay=False),
    stage("replay-render/answers", "screen_check.py", replay=False),
    stage("replay-render/page-1080", "screen_check.py"),
    stage("replay-render/page-720", "screen_check.py"),
    stage("replay-render/queue", "screen_check.py"),
    stage("replay-render/restart", "screen_check.py"),
    unit("score-links", "ScorePages", "PageLink"),
    game("score-links/patched", "link-check.ps1"),
    game("score-links/control", "link-check.ps1", original=True),
)


def pick(names: list[str]) -> tuple[list[Check], list[str]]:
    def wanted(check: Check, name: str) -> bool:
        if name == "all":
            return check.in_all
        return name in (check.name, check.feature)

    unknown = [name for name in names
               if not any(wanted(check, name) for check in CHECKS)]
    chosen = [check for check in CHECKS if any(wanted(check, name) for name in names)]
    return chosen, unknown
