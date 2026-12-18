# neki avatar gate

The patched clone at `game\neki.exe` next to `nekiplus.exe` (made by the launcher) may reach
`https://a.ppy.sh/<user id>` and no other ppy.sh address.

## Setup
- Build the clone: `dotnet run -c Release --project NekiAvatarPatch.Cli -- patch <original neki.exe> <clone neki.exe>`
- Needs .NET 8 SDK, Windows PowerShell 5 (loads the .NET Framework exe), internet access.
- Optional for C4: ilspycmd 8.2 with `DOTNET_ROLL_FORWARD=Major`.

## Claims
- **C1**: The clone's download gate answers `True` for `https://a.ppy.sh/<1-12 digits>`.
- **C2**: The clone's download gate answers `False` for every other ppy.sh address:
  other subdomains, bare `ppy.sh`, other paths, query, fragment, port, login part,
  plain http, look-alike hosts, 13+ digits.
- **C3**: The clone's own downloader fetches `https://a.ppy.sh/2` as `200 image/*`
  and still refuses `https://osu.ppy.sh/home` with "ppy.sh hosts are permanently blocked".
- **C4**: Decompiling the clone and the original differs only in the avatar host
  string, the one added gate check, the Personal Best avatar change (C5), and the
  launch notice (see `launch-notice/verification.md`).
- **C5**: The leaderboard row's avatar owner (`NekiAvatarOwner`) returns the row's user when
  its osu! id is above 0; otherwise, only in an online ranking (not Local or Local Performance),
  the local profile for the Personal Best row and for any row whose player name equals the
  profile name (ignoring case); otherwise nothing.

## Checks
### C1, C2, C3
- Run: `bash tests/verifications/neki-avatar-gate/checks/run.sh <runs/.../evidence>`
- Expect: `patched-gate.txt` has every line `PASS`, ends `failures=0`, `exit=0`.
- Evidence: `patched-tokens.txt`, `patched-gate.txt`.
- Control: the same script runs the original exe with `-Build original`, which expects
  the avatar URLs refused and the avatar download refused. `original-gate.txt` must
  also be `failures=0`. Run the original with `-Build patched` to see the check fail:
  3 gate lines and the download line turn `FAIL`.
- Break attempts: the refused list in `gate-check.ps1` (query, fragment, port, login,
  http, look-alike host, empty id, non-numeric id, 13 digits, negative id).

### C4
- Run: decompile both exes with `ilspycmd -p` into two folders and `diff -r -x obj -x bin`.
- Expect: changes only in the hosts class (`https://a.offline.invalid` → `https://a.ppy.sh`)
  and the gate (`Regex.IsMatch(result.AbsoluteUri, ...)` returning true), plus the
  `using` line and reordered `<Reference>` lines in the generated csproj.
- Evidence: `decompiled.diff`.
- Control: diffing the original against itself prints nothing.

### C5
- Run: same `run.sh`; it calls `checks/owner-check.ps1` on the patched exe.
- Expect: `patched-owner.txt` has 16 `PASS` lines, `failures=0`, `exit=0`.
- Evidence: `patched-owner.txt`.
- Control: a build without the PB patch has no `NekiAvatarOwner`; `locate` prints
  `owner=0x00000000` and the check exits non-zero.
- Break attempts: no score, online id in the PB slot, id -1 rows in and out of the PB slot,
  other players' names, other letter case, empty score name, empty profile name, no profile,
  own rows and the PB slot in Local Ranking.
  The check runs the real method, so a field it cannot access fails with FieldAccessException.
- In game: the Personal Best row and your own rows in Global Ranking show the profile
  picture saved for the current profile
  (`data/profiles/profile_<md5 of name>.jpg`). No network request is made for it.
  Your own rows in Local Ranking show no picture.

## Teardown
Nothing to stop. Each request in C3 is a single GET.
