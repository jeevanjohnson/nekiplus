# friends page

## Setup
- close the game, then build and run the launcher from this branch.
- save a copy of `data/stats/nekiplus.friends.json` first. use two test
  profiles.

## Claims
- **C1**: a "friends · N" button stands beside song select's two ranking
  menus on every ranking. it opens the friends page and N follows the list.
  "no friends yet. open friends" under an empty friend ranking opens it too.
  the profile screen is plain neki's.
- **C2**: a real username is added and saved at once. an unknown name, the
  profile's own name and a friend that is already there each show a red line
  and add nothing.
- **C3**: remove saves at once and undo puts the friend back in place. clear
  all asks first.
- **C4**: clone lists the other profiles. one without friends gets the list
  at once, one with friends is asked about. the own list stays the same.
- **C5**: edits change an open friend ranking. a lookup that ends after the
  page closed still adds the friend.
- **C6**: every changed neki method JIT-compiles in the real 32-bit game.
- **C8**: a friend's row shows their osu! picture. their first letter stands
  in until it is there or if it cannot be had. only rows in view ask for one.
- **C7**: escape, the cross and a click outside close the page. while it is
  open neki gets no clicks, wheel or keys.

## Checks
### C2-C5, without the game
- run: `dotnet test src/NekiPlus.Tests --filter FullyQualifiedName~Friend`.
- control: in `FriendPanel.Restore` insert at 0. the undo test fails.
### C3, C4, C7, C8, on the real page out of sight
- run: `dotnet build -c Release` in `replay-render/checks/screen-check`, then
  `ScreenCheck.exe friends <osu folder> <pictures folder> 1080`, and 720.
- expect `failures=0`. look at the pictures: nothing overlaps or is cut off.
- control: in `FriendsPage.ShowNewPictures` leave out `surface.Change()`. the
  pictures show letters only.
### C1, on the real neki out of sight
- `ScreenCheck.exe button <osu folder> <patched neki.exe> <empty folder>`.
  expect `failures=0`: neki's own text class makes the button and presses it.
### C8, a real osu! picture
- `ScreenCheck.exe picture <osu folder> <patched neki.exe> <empty folder>`.
  expect `failures=0`. it asks osu! for one picture with neki's own download,
  while other web requests are refused as in the game.
### C6
- run `friend-ranking/checks/run.sh` and `global-ranking-pp/checks/run.sh`.
  expect `failures=0`.
### C1, C2, C5, C7, C8, in the game (manual)
- in song select the button is beside the menus, clear of their text and of
  neki's web icon. open the mod screen: it covers the button.
- click friends. every friend has their osu! picture. add a real player by typing and by ctrl+v.
- try the same name again, a name that does not exist, and your own.
- remove someone, undo it. scroll a long list.
- press add and close the page at once. open it again: the friend is there.
- on a ranked map with the ranking on friends, clear the list and click the
  note. add someone: the ranking fills.
- press escape with the page open. only the page closes, song select stays.

## Teardown
- close the game and put the saved friends file back.
