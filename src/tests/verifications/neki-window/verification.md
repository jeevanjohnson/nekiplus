# neki window choice

A two-sided switch above Launch picks "neki launcher" or "straight to game".
It is stored only as the `SkipLauncher` line of `game\neki.ini`.

## Claims
- **W1**: Writing changes only the `SkipLauncher` line and keeps the BOM, the
  line endings, and every other line. A missing line is added.
- **W2**: The switch starts from `game\neki.ini`, then the original install's
  `neki.ini`, then "neki launcher".
- **W3**: Picking a side saves at once when `game\neki.ini` exists; before the
  first launch the pick is held and written on Launch, after Prepare.
- **W4**: The original install's `neki.ini` is never written.
- **W5**: In the real window, clicking a side moves the blue highlight there;
  Left and Right keys pick a side; Enter or Space flips it; the switch is
  disabled while preparing.
- **W6**: With "straight to game" picked, Launch starts the game without neki's
  window; with "neki launcher" picked, neki's window shows even if "don't show
  this window on start" was ticked before.

## Checks
- W1 to W4: `dotnet test src/NekiPlus.Tests -c Release --filter NekiWindowChoiceTests`.
  Expect 8 passed.
- W5: publish `nekiplus.exe` to an empty folder with a `settings.json`, start it,
  screenshot, click the right half of the switch, screenshot again.
- W6: close any running neki first. Pick "straight to game", Launch, and expect
  the game with no neki window. Close it, pick "neki launcher", Launch, and
  expect neki's window.
