# Neki Tailored

A launcher for the neki osu! client. Clicking Launch makes `game\` a patched copy of your neki install
and starts it. The patch shows leaderboard profile pictures, fetched only from `https://a.ppy.sh/<user id>`.
Your original install is never changed.

## Layout
- `src/NekiTailored`: the launcher window.
- `src/NekiTailored.Core`: finds neki and builds the patched copy.
- `src/NekiAvatarPatch`: the IL patches (dnlib).
- `src/NekiAvatarPatch.Cli`: command-line patcher.
- `src/NekiTailored.Tests`: unit tests.
- `src/tests/verifications`: end-to-end checks.

## Build
Needs the .NET 8 SDK.

```powershell
./src/build.ps1
```

This writes `Neki Tailored.exe` to the repo root.

## Test
```powershell
dotnet test src/NekiTailored.Tests -c Release
```
