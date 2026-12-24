# backup global rank

## Setup
- needs the .NET 8 SDK, Windows PowerShell 5 (32-bit), a real `neki.exe`
  (`ORIGINAL_EXE`), its osu! folder (`OSU_FOLDER`) and internet.
- everything runs on a patched copy in a temporary folder. the player's own
  neki and its data are never used.

## Claims
- **C1**: with neki's rank server reachable, the patched neki shows the rank
  the server gives, and `nekiplus.ranks.json` gets the server's real points.
- **C2**: with the server blocked, the patched neki gets an estimated rank
  for a pp in all four modes, and only the first question waits for it.
- **C3**: a rank that was estimated is never handed on to be saved as a best
  rank, while a server rank is.
- **C5**: the changed neki methods JIT in the 32-bit game runtime.
- **C6** (manual): in game with the server blocked, the user panel shows a
  rank after a play or a profile switch.

## Checks
### C1, C2, C3 and C5
- Run: `checks/run.sh <evidence folder>`. it calls neki's own rank lookup in
  the patched copy, first with internet and then with a dead proxy.
- Expect: every line PASS, `failures=0`.
- Control: the last part runs the same blocked lookup on the unpatched neki,
  which must give no rank.
### C6
- Run: block `scores.nekiak.com` (point it to 127.0.0.1 in the hosts file),
  launch, and switch profile. compare `neki.peaks.json` before and after.
- Expect: a rank in the user panel; the file keeps its old rank.
- Teardown: take the line out of the hosts file.
