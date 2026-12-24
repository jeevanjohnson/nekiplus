# friend ranking verification (step 1: rankings, no panel yet)

## Setup
- Needs .NET 8 SDK, Windows PowerShell 5 (32-bit), a real `neki.exe`
  (`ORIGINAL_EXE`) and its osu! folder (`OSU_FOLDER`).
- Until the friends panel exists, friends are added by hand in
  `data/stats/nekiplus.friends.json`:
  `{"profiles":{"<profile name>":[{"id":2,"name":"peppy"}]}}`.

## Claims
- **C1**: A dropdown pick splits into neki's ranking plus pp and friend flags;
  only a Global pp switch skips a new fetch.
- **C2**: A friend board keeps each friend's best score (or best-pp score on pp
  entries, or only scores with the selected mods), highest first, ranks 1..N.
- **C3**: Each friend costs one `/beatmaps/{id}/scores/users/{user}/all?...&legacy_only=1`
  request, up to 5 at once; cached friends cost none; a failed friend is
  counted and asked again next time; a newer question stops the older one.
- **C8**: Friend requests wait nothing under 20 in the last minute, 0.5 s
  apart under 35, 1.5 s apart above, never more than 50 a minute; a 429 adds a
  2 s pause that doubles up to 30 s; a quiet minute clears both. They skip
  neki's one-a-second gate only on their own thread.
- **C4**: The note reads "No friends yet.", "8 / 14 checked",
  "13 / 14 checked, 1 failed" or "None of your 14 friends have played this map
  yet.", and nothing once a board with rows is complete.
- **C5**: The friend file is read per profile, case ignored, re-read after a
  hand edit, and a broken file reads as empty.
- **C6**: In the patched exe every touched method JIT-compiles; neki's own
  answer reader turns a named `/all` answer into one line with the friend's
  name, score, mods and user id and keeps its pp; the fetch hands friend
  rankings to the runtime; rows ask for the friend colour.
- **C7** (manual): in game, two menus side by side, "Local / Global /
  Friends" and "Score / pp / Mods / pp + Mods" (Local: Score and pp only);
  Friends is missing on pending, graveyard and WIP maps;
  rows slot in with "n / N checked" under them; coming back to the map shows
  them at once; friends' names are yellow on Local and Global boards and white
  on friend boards; the pick survives a restart.

## Checks
### C1–C5
- Run: `dotnet test src/NekiPlus.Tests --filter "FullyQualifiedName~FriendRanking|FullyQualifiedName~RankingMenu"`
- Expect: all pass.
- Control: make `FriendBoard.BestOf` keep the first score; the board test fails.
### C6
- Run: `python src/tests/check.py friend-ranking/patched`
- Expect: every line PASS, `failures=0`.
- Control: the "unnamed answer gives no line" line shows neki drops an answer
  without the injected username.
- C8 in the exe: the "skip the gate on their own thread only" line.
### C7
- Run: publish the launcher, add 2+ friends to the file, launch, pick each
  Friends sort on a ranked map, switch maps and back, open a pending map,
  open Local.
- Seen working in game by the user 2026-12-18.
- Evidence: screenshots, and `data/Logs/runtime.log`.

- Centering regression: choose Friends on two maps with no friend scores, one
  with your own score and one without. The empty message must share the same
  horizontal center on both maps. Repeat while friend checks are loading.
