# Neki Tailored launcher

Clicking Launch makes `game\` a patched copy of the picked neki and starts it.

## Claims
- **L1**: The first Prepare copies `data\` and `neki.ini` and writes a patched `neki.exe`.
- **L2**: A second Prepare changes nothing.
- **L3**: A new neki.exe or a missing patched exe causes a re-patch; game progress in `game\data` and `game\neki.ini` is kept.
- **L4**: The original install is never written to.
- **L5**: The saved path wins over the default; an exe without a `data` folder is not neki.
- **L6**: Clicking Launch in the real window starts `game\neki.exe` and closes the launcher.

## Checks
- L1 to L5: `dotnet test src/NekiTailored.Tests -c Release` (uses the real neki.exe from
  `ORIGINAL_EXE` or the default install). Expect 9 passed.
- L6: start `Neki Tailored.exe`, click Launch, then expect a `neki` process whose path ends in
  `Neki Tailored\game\neki.exe`, and no `Neki Tailored` process.
- After L6, run `neki-avatar-gate/checks/run.sh` on that exe.
