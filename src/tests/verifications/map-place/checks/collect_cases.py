"""Collect real scores outside a map's top 100, with their real place, to test the guess with.

OSU_CLIENT_ID=... OSU_CLIENT_SECRET=... python collect_cases.py <mode> <count> <out.json>
"""

from __future__ import annotations

from collections.abc import Iterator
import json
import os
from pathlib import Path
import random
import sys
import time
from typing import Any
from urllib.error import HTTPError
from urllib.parse import urlencode
from urllib.request import Request, urlopen

SITE = "https://osu.ppy.sh"
SECONDS_BETWEEN_REQUESTS = 1.05
LISTED = 100
CASES_PER_PLAYER = 2
MAPS_TRIED_PER_PLAYER = 6
COUNTRIES = ("US", "JP", "KR", "FR", "BR")
LAST_PAGE = 30


def sign_in() -> str:
    form = urlencode(
        {
            "client_id": os.environ["OSU_CLIENT_ID"],
            "client_secret": os.environ["OSU_CLIENT_SECRET"],
            "grant_type": "client_credentials",
            "scope": "public",
        }
    )
    with urlopen(f"{SITE}/oauth/token", form.encode(), timeout=30) as answer:
        return json.load(answer)["access_token"]


class Api:
    def __init__(self) -> None:
        self.token = sign_in()

    def get(self, path: str) -> Any:
        time.sleep(SECONDS_BETWEEN_REQUESTS)
        headers = {"Authorization": f"Bearer {self.token}", "User-Agent": "Mozilla/5.0"}
        try:
            with urlopen(Request(f"{SITE}/api/v2{path}", headers=headers), timeout=30) as answer:
                return json.load(answer)
        except HTTPError as problem:
            if problem.code == 404:
                return None
            raise


def players(api: Api, mode: str) -> Iterator[int]:
    while True:
        country, page = random.choice(COUNTRIES), random.randint(1, LAST_PAGE)
        ranking = api.get(f"/rankings/{mode}/performance?country={country}&cursor[page]={page}")
        listed = ranking["ranking"]
        yield from (entry["user"]["id"] for entry in random.sample(listed, min(2, len(listed))))


def played_maps(api: Api, player: int, mode: str) -> list[int]:
    played = api.get(f"/users/{player}/beatmapsets/most_played?limit=100")
    maps = [entry["beatmap_id"] for entry in played if entry["beatmap"]["mode"] == mode]
    return random.sample(maps, min(MAPS_TRIED_PER_PLAYER, len(maps)))


def case_of(api: Api, player: int, beatmap: int, mode: str) -> dict[str, Any] | None:
    scores = f"/beatmaps/{beatmap}/scores"
    own = api.get(f"{scores}/users/{player}?mode={mode}&legacy_only=1")
    if own is None or own["position"] <= LISTED or not own["score"]["score"]:
        return None
    top = api.get(f"{scores}?mode={mode}&limit={LISTED}&legacy_only=1")
    if len(top["scores"]) < LISTED:
        return None
    return {
        "map": beatmap,
        "mode": mode,
        "points": own["score"]["score"],
        "place": own["position"],
        "total": top["score_count"],
        "last": top["scores"][-1]["score"],
    }


def collect(api: Api, mode: str, count: int) -> list[dict[str, Any]]:
    cases: list[dict[str, Any]] = []
    for player in players(api, mode):
        found = 0
        for beatmap in played_maps(api, player, mode):
            case = case_of(api, player, beatmap, mode)
            if case is not None:
                cases.append(case)
                found += 1
            if len(cases) >= count:
                return cases
            if found >= CASES_PER_PLAYER:
                break
    return cases


def main(arguments: list[str]) -> int:
    if len(arguments) != 3:
        print(__doc__)
        return 2
    mode, count, out = arguments
    Path(out).write_text(json.dumps(collect(Api(), mode, int(count))), encoding="utf-8")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
