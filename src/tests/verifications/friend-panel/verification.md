# friends panel

## Setup
- build and publish the launcher, then launch the patched game.
- use two test profiles and save their friend lists before trying changes.+- run `dotnet test src/NekiPlus.Tests` for saved-list rules.
- run the friend-ranking and global-ranking-pp patched-exe checks.

## Claims
- **C1**: the profile screen's friends link opens a third list mode with
  `friends · N`, avatars, names and remove links. the filter box becomes
  `add by osu! username`; top plays and most played still work.
- **C2**: entering a real username adds one friend and saves immediately.
  an unknown name, the profile's own name and a duplicate show an error
  under the box and leave the list unchanged.
- **C3**: remove saves immediately. clear all asks before removing every
  friend; cancel leaves the list unchanged.
- **C4**: clone lists other profiles. choosing an empty profile copies the
  list; choosing a populated profile asks before replacing it. cancel
  leaves both lists unchanged; confirming leaves the source unchanged.
- **C5**: edits update a loaded friend ranking. the no-friends message
  opens the panel. closing and reopening the game keeps saved changes.
- **C6**: every patched profile method and added helper JIT-compiles in
  the real 32-bit game assembly.

## Checks
### C1–C5
- open the profile, choose friends, add `peppy`, then try the same name
  with different case, a nonexistent name, and the profile's own name.
- record the visible error and friend count after each attempt.
- remove a row; cancel clear all once, then confirm it.
- add two friends, clone to an empty test profile, then try replacing a
  populated profile with cancel and confirm.
- compare `nekiplus.friends.json` before and after each action; save copies
  in the evidence folder without any API credentials.
- open an already loaded friend ranking after edits and compare its rows
  and count with the saved list. clear the list and follow its empty link.
- restart and check both profiles' lists.
- control: the previous launcher has no friends link or panel.
- break attempts: empty input, rapid repeated Enter, switching profile
  during a lookup, closing during a lookup, no API configuration, offline.
- evidence: screenshots, saved-list copies and runtime log.

### C6
- run both patched-exe check scripts against the installed original.
- expect all added helpers and all profile methods to JIT, `failures=0`.
- control: run the panel helper checks on the previous patched assembly;
  missing panel helpers must fail.

## Teardown
- restore the test profiles' saved lists and close the game.
