# global ranking (pp) verification

## Setup
- Needs .NET 8 SDK, Windows PowerShell 5 (32-bit, loads the .NET Framework exe),
  a real `neki.exe` (`ORIGINAL_EXE`) and its osu! folder (`OSU_FOLDER`).

## Claims
- **P1**: The runtime orders scores by pp, highest first, ties to the higher score,
  unknown pp last, and renumbers copies 1..N; neki's own list keeps score order.
- **P2**: Pp order applies only to Global and Global (Selected Mods), only when the
  pp setting is on and the map is ranked (4) or approved (5).
- **P3**: A pp entry splits into its plain ranking plus the pp flag, and the
  dropdown shows the pp entry only when it is picked and offered.
- **P4**: Every added and changed method in the patched exe JIT-compiles on
  .NET Framework, and real neki score objects sort through the runtime.
- **P5**: The launcher writes `NekiPlus.Runtime.dll` next to the patched exe and
  replaces a stale copy.
- **P7**: With "Show score on pp leaderboards" off, a row that has pp reads
  "pp: <pp> (<combo>x)" and its side text drops the pp line; rows without pp and
  the option on keep neki's text. The Maintenance tab gets a "nekiplus settings"
  section with that checkbox, on by default.
- **P6** (manual): In game, the dropdown lists Global Ranking (pp) after Global
  Ranking and Global (pp, Selected Mods) after Global Ranking (Selected
  Mods), neither cut off; picking one shows pp per row, pp order, and "top N by score, sorted by
  pp" under the rows, with no new request; on a loved map both pp entries are
  gone and the leaderboard shows the score order; the pick returns on a ranked map
  and after a restart.

## Recipes
### P1–P3
- Run: `dotnet test src/NekiPlus.Tests --filter "FullyQualifiedName~PpOrder|FullyQualifiedName~RankingChoice"`.
### P4
- Run: `checks/run.sh <evidence folder>`. It patches a copy, adds the runtime and
  runs `checks/patched-check.ps1`.
- Expect: every line PASS, `failures=0`.
### P5
- Run: `dotnet test src/NekiPlus.Tests --filter PrepareWritesTheRuntimeLibrary`.
### P6
- Run: publish the launcher, launch, open song select on a ranked map with the
  osu! API set up, use the ranking dropdown, then select a loved map.
- Evidence: screenshots, and `data/Logs/runtime.log` showing one
  "Online ranking for beatmap" request per map and mods.
