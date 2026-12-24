# nekiplus launcher

Clicking Launch makes `game\` a patched copy of the picked neki and starts it.

## Claims
- **L1**: The first Prepare copies `data\` and `neki.ini` and writes a patched `neki.exe`.
- **L2**: A second Prepare changes nothing.
- **L3**: A new neki.exe or a missing patched exe causes a re-patch; game progress in `game\data` and `game\neki.ini` is kept.
- **L4**: The original install is never written to.
- **L5**: The saved path wins over the default; an exe without a `data` folder is not neki.
- **L6**: Clicking Launch in the real window starts `game\neki.exe` and closes the launcher.
- **L7**: The window matches the Relay look: black with a soft center glow, rounded corners,
  Quicksand type, title "nekiplus" with "a patcher for your neki client" under it, a pill
  holding a status dot and the path (folder muted, `neki.exe` bright) with a round pencil
  button beside it, and a pill Launch button. A long folder shortens as `C:\…\last\parts\`.

## Checks
- L1 to L5: `dotnet test src/NekiPlus.Tests -c Release` (uses the real neki.exe from
  `ORIGINAL_EXE` or the default install). Expect 9 passed.
- L6: start `nekiplus.exe`, click Launch, then expect a `neki` process whose path ends in
  `game\neki.exe` next to `nekiplus.exe`, and no `nekiplus` process.
- L7: start `nekiplus.exe`, screenshot the window, and compare it to the claim. Hover the
  Launch, pencil, and close buttons (each brightens over about 300 ms) and press Tab (a pale
  blue ring shows on the focused button).
- After L6, run `neki-avatar-gate/checks/run.sh <evidence folder>` with
  `PATCHED_EXE` set to that exe.
