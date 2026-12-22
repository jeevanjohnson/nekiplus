# profile friends

## Setup
- build the patch CLI and patch an untouched installed neki.exe into a
  temporary folder. copy NekiPlus.Runtime.dll beside it.
- use temporary friend storage only; never use the player's saved list.

## Claims
- **C1**: successful native rename, clone, merge and delete returns reach
  the matching saved-list operation; failed returns do not change storage.
- **C2**: rename moves, clone copies, merge joins by user id and removes
  the source, and delete removes the profile key. identity ignores case.
- **C3**: all four patched native methods JIT in the 32-bit game runtime.
- **C4**: switching profile reloads the leaderboard, and an online list kept
  for one profile is never reused for another. rename, clone, merge and delete
  reload it too.

## Checks
- run `dotnet test src/NekiPlus.Tests` for persisted storage rules.
- run the command below against a temporary patched executable. inspect
  real native return hooks and execute their tails with success and failure
  values against temporary storage. expect zero failures.
- control: run against the previous patched executable; missing hooks fail.
- break attempts: zero-play success, negative failure, null merge failure,
  delete error, case-only names, duplicate ids, empty source, same identity.
- manual: in a test game copy, cancel each manager action and confirm the
  saved list is unchanged. complete each action and reopen its friend panel.
  record names and friend ids before and after. this remains a manual check.
- manual for C4: on Global, Friends and Local, switch profile. the rows and
  personal best change to the new profile without leaving the map; go to a map
  seen before the switch and it does not show the old profile's score.

## Teardown
- remove temporary test files; leave the player's running game untouched.

```powershell
& "$env:WINDIR/SysWOW64/WindowsPowerShell/v1.0/powershell.exe" `
  -NoProfile -ExecutionPolicy Bypass `
  -File src/tests/verifications/friend-profiles/checks/profile-check.ps1 `
  -Exe "$env:TEMP/nekiplus-profile-check/neki.exe" `
  -OsuFolder "$env:LOCALAPPDATA/osu!"
```

- repeat with the untouched installed executable as `-Exe` for the control.
- `ProfileTail.cs` executes each actual return tail with its original calls,
  argument loads and failure guard. only the profile-store path getter is
  replaced, so each run uses a new temporary folder. both zero-count success
  and negative-count failure are checked. the whole native method is JIT
  compiled separately; its earlier game operations are not executed.