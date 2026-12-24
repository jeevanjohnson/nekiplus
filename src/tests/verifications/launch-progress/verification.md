# launch progress

The launch button fills from 0 to 100% until neki is open: its own window
for "neki launcher", the main menu for "straight to game".

## Setup
- Needs the .NET 8 SDK, PowerShell 7 and a real neki install.
- Close every running neki first. neki allows one copy at a time.
- The check works in its own folder and starts neki with `FullyOffline = true`.
  it all happens on a hidden desktop, with neki's volume at 0.

## Claims
- **P1**: A first launch shows "copying files", "patching neki" and "opening
  neki" in that order, and the percent never goes down.
- **P2**: A later launch shows only "opening neki" (after "starting").
- **P3**: The launcher stays open until neki's window is visible ("neki launcher")
  or the main menu starts ("straight to game"), shows 100%, then closes by
  itself. neki keeps running. The "starting..." box and the black game window
  do not count as open.
- **P4**: When neki is slower than last time, the button waits at 99%.
- **P5**: When neki closes before its window shows, the button says "launch"
  again and the reason shows above it.
- **P6**: Closing the launcher while neki opens leaves neki running.
- **P8**: Started with `--restart-after <process id>`, the launcher waits until
  that process has closed, launches neki without a click and tells it the new
  version.
- **P7** (look at it): the fill is blue, stays inside the pill and has a bright
  right edge.

## Checks
- Math and saved time: `dotnet test src/NekiPlus.Tests -c Release
  --filter "FullyQualifiedName~Launching"`. Expect 13 passed.
- P1 to P6 and P8: `python src/tests/check.py launch-progress/launch`. Expect every line to start
  with PASS and `failures=0`. P4 to P6 and P8 use a small stand-in for neki, because
  the real one cannot be made slow or broken on demand.
- P7: open the `.png` files the check leaves in the evidence folder.
- Control: in `GameOpening.IsReached` return `true` at once. P3, P4 and P5 fail.
