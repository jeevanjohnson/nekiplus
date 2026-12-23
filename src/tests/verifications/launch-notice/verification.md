# launch notice

The patched clone shows "you've successfully launched nekiplus!" as an in-game notification
once per launch, the first time the main menu opens.

## Setup
- Build the clone: `dotnet run -c Release --project NekiAvatarPatch.Cli -- patch <original neki.exe> <clone neki.exe>`
- The clone needs the `data` folder and `neki.ini` next to it (the launcher's `game` folder has both).

## Claims
- **C1**: The main menu's `Initialize` starts with a check of the static flag
  `NekiPlusLaunchNoticeShown`; when unset it sets the flag and calls the game's
  notification method (the one the screenshot toast uses) with the message,
  `LightSkyBlue`, `6000` ms and no click action.
- **C2**: In game, the notification appears in the bottom-right corner after pressing play,
  and does not appear again when returning to the main menu.

## Checks
### C1
- Run: dump the clone's IL for the type holding `NekiPlusLaunchNoticeShown`
  (any dnlib or ilspycmd dump of `Initialize`).
- Expect: the first nine instructions are `ldsfld flag`, `brtrue <original start>`,
  `ldc.i4.1`, `stsfld flag`, `ldstr` message, `call get_LightSkyBlue`, `ldc.i4 6000`,
  `ldnull`, `call` notification method. Next come `ldstr "nekiplus-menu-open"` and
  `call LaunchSignal.Send`, which tell the launcher the menu is open; the original
  body follows unchanged.
- Control: the original exe has no `NekiPlusLaunchNoticeShown` field.

### C2
- Run: start the clone, press play, screenshot within 6 seconds; then open song select
  and go back to the menu.
- Expect: the light blue notification with the message on the first menu only.
- Evidence: the screenshot.

## Teardown
Close the game.
