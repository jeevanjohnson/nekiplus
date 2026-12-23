# score links verification

## Setup
- Needs .NET 8 SDK, Windows PowerShell 5 (32-bit, loads the .NET Framework exe),
  a real `neki.exe` (`ORIGINAL_EXE`) and its osu! folder (`OSU_FOLDER`).
- Run from the repo's root folder. No check opens a browser or asks osu!.

## Claims
- **C1**: a score id above 0 gives `https://osu.ppy.sh/scores/<mode>/<id>` and a
  user id above 0 gives `https://osu.ppy.sh/users/<id>/<mode>`, with mode `osu`,
  `taiko`, `fruits` or `mania`. an id of 0 or less gives no link.
- **C2**: a page that cannot open shows "could not open the link." and throws nothing.
- **C3**: in the patched game, a real online score's dialog gets "View score" then
  "View profile", after neki's named buttons, with that score's own links. each
  button is missing when its id is unknown, and a play made in neki gets neither.
- **C4** (manual): on a Global, a Friends and a pp board, both pages open in the
  browser and match the row's player, score, mods and accuracy. the dialog
  closes and the leaderboard does not reload.
- **C5** (manual): the two buttons sit right above "Close", which is still on
  screen when every button shows.

## Checks
### C1, C2
- Run: `dotnet test src/NekiPlus.Tests --filter "FullyQualifiedName~ScorePages|FullyQualifiedName~PageLink"`.
- Expect: 0 failed.
- Control: change one expected mode name in `ScorePagesTests`; that case fails.
  for C2, make the catch in `PageLink.Open` rethrow; its message test fails.
### C3
- Run: `src/tests/verifications/score-links/checks/run.sh <evidence folder>`.
- Expect: every line of `patched.txt` is PASS, `failures=0`.
- Control: `control-original.txt`, the same check on neki without the patch, has
  failures.
- Break attempts: no score id, no user id, negative ids, no user at all, and a
  renumbered pp board copy. all are in the script.
### C4, C5
- Run: launch through nekiplus, right-click a row on each board, press each
  button. for C5 pick a score with a replay on the PC.
- Evidence: a screenshot of the dialog and of both pages.
- Control: a play made in neki shows neither button.

## Teardown
- none. the script deletes its temporary folder.
