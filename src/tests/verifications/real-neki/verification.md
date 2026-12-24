# real neki

opens the real patched neki on a hidden desktop, clicks and types in it, takes
pictures and closes it. the player can keep working or play their own neki.

## Setup
- nothing to close. it runs offline in a throwaway folder without the account
  settings and with the volume at 0.

## Claims
- **C1**: the main menu, a replay's results screen and song select open and are
  drawn, and neki closes without an error.
- **C2**: an error in nekiplus's own code fails the check and is named with its
  method, also when neki hides it and carries on or closes with exit code 0.
- **C3**: clicks, keys and text reach neki and the nekiplus pages in it.
- **C4**: the player never sees a window, hears a sound, loses the keyboard or
  has the mouse locked in. turning neki's volume up changes nothing.
- **C5**: it runs next to a neki the player has open, in either order.
- **C6**: the remote control only works in a neki that starts fully offline.
  without the variable `NEKIPLUS_REMOTE` nothing in neki changes.
- **C7**: `src/tests/neki.py` keeps one neki open between commands, and names
  the error after a crash.

## Checks
### C1, C3, C4
- run: `python src/tests/check.py real-neki`. expect `failures=0`.
- look at the pictures in the evidence. the results screen has "render video",
  song select the two ranking menus and the friends button.
- control for C3: in `Remote.press` in `checking/remote.py` replace the
  `keydown` line with `pass`. the search and friends page checks fail.
- control for C4: in `checking/hidden_desktop.py` leave out `desktop=NAME`. the
  check on the player's screen fails. this shows a window.
### C2
- control: in `LaunchSignal.Send` throw an `InvalidOperationException` instead
  of `signal.Set()`. `real-neki/menu` fails and names it with
  `LaunchSignal.Send`.
### C4, sound
- run `neki.py open`, turn the volume up with `wheel 10` in the main menu, then
  `powershell -File src/tests/verifications/replay-render/checks/sound-check.ps1
  -Name neki-render`. expect: loud in 0 looks.
- control: leave out `Bass.SetOutput` in `RenderMode.AudioDevice`. it is loud.
### C5
- run `real-neki/menu` with a neki open. expect it to pass and that neki to stay
  open. then open one while `neki.py` has its own.
### C6
- run: `dotnet test src/NekiPlus.Tests --filter "FullyQualifiedName~Remote"`.
  expect 8 passed.
### C7
- `neki.py open`, `click 640 360`, `picture menu`, `close`. expect `Menu`, then
  the picture with the play button, then `closed`. a command after that says
  that no neki is open and exits 1.

## Teardown
- `python src/tests/neki.py close`, if it is still open.
