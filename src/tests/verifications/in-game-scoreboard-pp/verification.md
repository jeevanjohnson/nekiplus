# in-game scoreboard (pp) verification

## Setup
- Needs .NET 8 SDK, Windows PowerShell 5 (32-bit, loads the .NET Framework exe),
  a real `neki.exe` (`ORIGINAL_EXE`) and its osu! folder (`OSU_FOLDER`).

## Claims
- **S1**: With "show score on pp leaderboards and in-game" off, a pp board on a map that
  gives pp puts every scoreboard row in pp mode: other rows show online pp,
  else local pp, else none, and the player's live row starts at 0.
- **S2**: With the setting on, or on a score board, a map without pp, or a map
  neki cannot work out pp for, the scoreboard keeps score order. Local
  Ranking (pp) keeps its pp mode only with the setting off.
- **S3**: The personal best row on a pp scoreboard is the player's highest-pp
  local score or online row, ranked by its pp place, with no rank below a
  full board.
- **S4**: The patched game's player screen and scoreboard row JIT-compile, the
  row implements `IScoreboardRow`, and real rows answer it.
- **S5** (manual): In game, with the setting off, playing from Global Ranking
  (pp) shows pp on the scoreboard and the player's row climbs past rows as
  live pp grows; with it on, the scoreboard shows score, also on Local
  Ranking (pp).

## Recipes
### S1–S3
- Run: `dotnet test src/NekiPlus.Tests --filter FullyQualifiedName~InGameScoreboard`.
### S4
- Run: `python src/tests/check.py in-game-scoreboard-pp/patched`.
- Expect: every line PASS, `failures=0`.
### S5
- Run: publish the launcher, launch, turn the setting off in options >
  maintenance > nekiplus settings, pick Global Ranking (pp) on a ranked map
  and play it. Then turn the setting on and play from Local Ranking (pp).
- Evidence: screenshots of the scoreboard in both plays.
