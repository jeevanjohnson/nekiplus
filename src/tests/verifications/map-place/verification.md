# map place

## Setup
- needs the .NET 8 SDK, Windows PowerShell 5 (32-bit), Python 3.10 or newer,
  a real `neki.exe` (`ORIGINAL_EXE`) and its osu! folder (`OSU_FOLDER`).
- C2 needs internet and an osu! API key. it is read from a neki config and
  never printed.

## Claims
- **C1**: neki asks for a place where it draws a personal best without a rank,
  and that method JITs in the 32-bit game runtime.
- **C2**: at least 80% of the shown places are within 1.5x of the real place,
  for scores that were not used to make the guess.
- **C3** (manual): in game, a personal best outside the top 100 shows
  "#1,300 of 10,972" on Global after a few seconds. the board never waits
  and does not load a second time,
  and no other board changes.

## Checks
### C1
- Run: `checks/run.sh <evidence folder>`.
- Expect: both lines PASS, `failures=0`.
### C2
- Run: `checks/collect_cases.py <mode> 40 <cases.json>`, then
  `checks/run.sh <evidence folder> <neki config> <cases.json>`.
- Expect: PASS, with the real and the shown place of every score.
### C3
- Run: launch, pick a map with your score outside the top 100, wait, then
  switch to the other rankings. scroll quickly past ten maps.
- Expect: the place on Global only, and no delay while scrolling.
