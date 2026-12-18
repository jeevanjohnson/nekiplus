# nekiplus auto update

On start the launcher asks GitHub for the latest release. If it is newer, a chip in the
top left offers it; clicking the chip downloads the new `nekiplus.exe`, swaps it in, and
restarts.

## Claims
- **U1**: Tags like `v1.1` become versions; only a release newer than the running build that
  carries a `nekiplus.exe` asset is offered.
- **U2**: Installing puts the new exe in place, keeps the old one as `nekiplus.old.exe`, and
  leaves no `nekiplus.new.exe` behind.
- **U3**: A failed download leaves the running exe untouched.
- **U4**: The next start deletes `nekiplus.old.exe`.
- **U5**: With no network, or no newer release, the chip never shows and the launcher works
  as before.
- **U6**: In the real window the chip reads "v1.0 is out · update" in the Relay look (accent
  glass pill, glowing dot, "update" in accent blue), shows "updating… N%" while downloading,
  and the launcher restarts as the new version.

## Checks
- U1 to U4: `dotnet test src/NekiPlus.Tests -c Release --filter UpdateTests`. Expect 12 passed.
- U5: start `nekiplus.exe` built at the latest released version (or offline); expect no chip.
- U6: publish a copy below the latest release into an empty folder:
  `dotnet publish src/NekiPlus/NekiPlus.csproj -c Release -r win-x64 --self-contained false
  -p:PublishSingleFile=true -p:Version=0.9.0 -o <folder>`.
  Start it, screenshot the chip, click it, then expect `nekiplus.exe` to report the release's
  FileVersion, `nekiplus.old.exe` to report 0.9.0.0, and one running `nekiplus` process.
