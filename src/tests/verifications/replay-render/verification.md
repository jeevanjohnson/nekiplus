# replay render verification

## Setup
- Needs .NET 8 SDK, Windows PowerShell 5 (32-bit), Python 3, ffmpeg on PATH,
  a real neki folder (`NEKI_FOLDER`), its osu! folder (`OSU_FOLDER`) and a
  replay whose map is installed.
- The checks run neki in a throwaway folder without the account settings.

## Claims
- **V1**: Sizes, names, disk warnings, clip and zoom limits, encoder choice,
  step rate and the worker's settings follow the spec's numbers.
- **V2**: Every game method the patch makes call the rendering runtime still
  JIT-compiles.
- **V3**: A hidden render of a whole replay ends with the replay's own combo
  and hit counts, and gives a video with a picture and equally long sound.
- **V4**: A clip is as long as chosen, plus 8 seconds of results.
- **V5**: A render without a working ffmpeg reports the failure.
- **V7**: Changing the sound, dim or HUD changes a running preview and its
  measured loudness, and the hidden neki never shows a window or takes the
  keyboard focus. It plays to the end of the song and can go back.
- **V6** (manual): the render screen, queue, badge, exit question and options
  work in the game as listed below.
- **V8**: With mods off, a render has no mod icons in play or on the results
  screen; with mods on it has them. The score itself stays the same.
- **V9**: Moving, zooming and dragging on the waveform uploads no picture, and
  drawing the strip at 1920x1080 for a 5 minute song takes under 2 ms.
- **V10**: Waiting videos come back in the same order with the same settings
  after neki is killed. The one in progress starts over. The saved file holds
  no account name, password or token.
- **V11**: The preview finds as many misses as the replay's header says, and
  reports slider breaks apart from them.
- **V12** (manual): the results screen button works in the game as listed
  below, and the pictures of V15 look right.
- **V14**: The loudness neki+ shows for a video is what ffmpeg's own meter
  measures in it. Half the master volume is 6 dB less, and hits have a volume
  of their own.
- **V15**: The tabs, knobs, saved looks, skins, mistake buttons, waveform
  handles, the pill at the top right and the queue window do what they say.
- **V16**: Each of neki's look switches reaches the hidden neki. With all of
  them on, shaders and softening included, the picture changes but stays whole.
- **V18**: The scoreboard can show everyone's or friends' online scores, by
  score or pp, in the preview and in a video. A failed or empty answer shows
  local scores and says so. The answers in the checks are made up; the
  patched neki's own reader turns one into a score.
- **V19** (manual): the scores that osu! really sends reach the preview, and
  the pill is at the bottom left on the main menu only.
- **V17** (manual): the pp and star counters are right from the first picture
  of a clip.
- **V13**: an online score whose replay is not on this PC is downloaded
  through neki, and the written replay has its player, mods, hits and frames.

- **V20**: A clip's results screen has the replay's own counts, spinners
  included.

- **V21**: neki's gamma, by AR or of one map, is in a video only while gamma is
  on in the look tab.
- **V23**: a play that was just finished renders from its results screen,
  before neki has saved its replay. All its frames are in the written replay.
- **V22** (manual): right-clicking an online score offers "Render score".

## Checks
### V1
- Run: `dotnet test src/NekiPlus.Tests --filter FullyQualifiedName~Rendering`.
### V2–V5
- Run: `python src/tests/check.py replay-render`, or only the part in brackets.
  V2 (`hooks`), V3 (`whole`), V4 and V5 (`clip`), V14 (`sound`). use
  `--replay <replay.osr> --speed <speed>` for another replay.
  `speed` is the replay's DT or HT speed, 1 without them.
- Expect: `failures=0`. `hooks-control` runs `hooks` on plain neki and passes
  only if that finds nothing patched.
- Control: in `StepPlan.cs` set `LowestStepRate` to 60 and use a stream map
  replay. V3 fails, because hits are judged wrong at 60 steps a second.
- Control for V14: remove the `Head` filter in `LoudnessMeter.cs`. The unit
  test for a known tone reads 0.7 LUFS too low and fails.
### V20
- Run: `replay-render/clip` with a replay whose map has a spinner before the
  clip.
  Expect: "a clip's results match the replay" passes.
- Control: make `PlayScreen.HasBeenDrawn` always true. The same line fails,
  because the skipped spinners are judged wrong.
### V21
- Run: `dotnet test` as in V1 and `replay-render/gamma`. Expect: the three gamma
  lines pass.
- Control: take `WriteGammas` out of `WorkerFolder.cs`. The unit test about
  map gammas fails.
### V22
- Song select → global ranking → right click another player's score → "Render
  score". Expect: "Downloading the replay...", then the render screen for that
  score. Pick another map while it downloads: nothing opens.
### V16
- Run: `replay-render/look` and `replay-render/page-1080`, and look at `7b switches` and `7c softening`
  in the evidence folder. Expect: `7c` has both shaders and softening filter
  on, and the play is still there.
### V18
- Run: `dotnet test` as in V1, `replay-render/look` and
  `replay-render/page-1080`. Expect: every line PASS,
  and `7d`, `7e` and `7f` in the evidence folder show other players, the
  same by pp, and a line that says local scores are shown.
- Control: take the `ScoreboardFill` hook out of `RenderPatch.cs`. "a video
  has the online scores on its scoreboard" fails.
### V19
- Open the render screen for a score on a ranked map. Turn on scoreboard and
  pick global, friends, by pp and same mods. Expect: the names and scores of
  the same leaderboard in song select.
- Start a render, go to the main menu. Expect: the pill is at the bottom
  left. Go to song select. Expect: top right.
### V17
- Render a clip from the middle of a map with the pp and stars HUD parts on.
  Expect: neither shows 0 in the first picture.
- Control: take the `WaitForPp` calls out of `ExportSession.cs`. Both show 0
  for the first seconds.
### V7
- Run: `replay-render/preview`.
- Expect: every line PASS, `failures=0`.
- Use a replay with slider breaks, or that line fails.
- Control: make `StaysInPlay` in `RenderMode.cs` always false. The preview
  leaves the play after the last note and cannot go back.
- Control: a build without the splash and window-to-front skips shows a
  window named "neki" and takes the focus, and both lines fail.
### V8–V11, V15
- Run: `strip` (V9), `restart` (V8 and V10), `preview` (V11), `page-1080` and
  `page-720` (V15), `queue` and `answers` of `replay-render`. They
  use the real render screen and queue without showing a window.
- Expect: every line PASS, `failures=0`. V8 also needs the first render
  (made with mods off) to match the replay, and the four `mods` pictures in
  the evidence folder to differ only in the mod icons.
- V10: the line `killed at` must say the unfinished file was there.
- V9 is measured on the waveform itself. The clock and the clip's times next
  to it are text and are painted again when they change.
- Control for V9: call `Take` in `WaveDrawer.Draw` on every frame. The upload
  line fails.
- Control for V8: make `HidesMods` in `RenderMode.cs` always false. The
  results screen line fails.
- Control for V10: delete `cache/nekiplus renders/queue.json` between the
  `fill` and `finish` runs of the tool. `finish` fails.
- Control for V11: swap the two codes in `MistakeFinder.cs`. The miss count
  no longer matches the replay.
### V12
- Look at the pictures in the evidence of `page-1080`, `page-720` and
  `queue`: nothing overlaps or is cut off. The ones at the end of
  `queue` have no backdrop, because only the side panel is drawn.
- In the game, open a local score's results screen. Expect: a "render video"
  tab at the bottom right; a click opens the render screen for that score.
- Turn `"Render video" button on results` off in options > nekiplus. Expect: the button is
  gone the next time the results open.
- Do the same with another player's score from the online ranking. Expect:
  the button is there too; a click says "Downloading the replay..." and then
  opens the render screen.
### V13
- Save a leaderboard replay as `online.osr`. Its `legacy_score_id` is in
  `https://osu.ppy.sh/beatmaps/75/scores?mode=osu&legacy_only=1`, the file at
  `https://mirror.hinamizawa.ai/v3/osu/scores/osu/<id>/download`.
- Put the patched `neki.exe` and `NekiPlus.Runtime.dll` in an empty folder.
- Run: `ScreenCheck.exe fetch <osu folder> <patched neki.exe> online.osr
  <empty folder>`. Expect: every line PASS, `failures=0`.
- Control: use a replay that is on no leaderboard. The mirror does not have
  it and "the replay was downloaded" fails.
### V23
- Put the patched `neki.exe` and `NekiPlus.Runtime.dll` in an empty folder.
- Run: `ScreenCheck.exe new <osu folder> <patched neki.exe> <replay.osr>
  <empty folder>`. Expect: every line PASS, `failures=0`.
- Control: return at the start of `PackNewReplay` in `GameControls.cs`.
  "the new play needs no download" fails.
- In the game, finish a map and press "Render video" on its results screen.
  Expect: the render screen opens for that play.
### V6
- Run the patched game in a copy of the neki folder, windowed.
- Song select → right click a local score → "Render score".
  Expect: preview plays, waveform with "start" and "end", misses red
  below it.
- Raise the volume, pause the preview and run
  `checks/sound-check.ps1 -Name neki`. Expect: loud in 0 looks, because the
  song select music stays off. Before the fix it was loud in 77 of 87.
- Move the mouse over the render screen. Expect: the Windows cursor, not
  the skin's. Close it. Expect: the skin's cursor and the music are back.
- Turn off each chip under "show" in the look tab. Expect: that part leaves the preview; the player's
  own settings stay.
- Drag Start and End, render, minimise. Expect: the pill at the
  top right on every screen but gameplay; a click opens the queue.
- Play a map. Expect: `neki-render` uses no CPU until the map is left.
- Close neki. Expect: the question names the count and percent; "Quit and
  finish later" brings the videos back at the next start; "Quit and
  cancel renders" leaves no `neki-render`, no `ffmpeg` and no partial file.
- Kill neki mid render, start it again. Expect: the partial file is gone.
- Right click a score, then switch between windowed and full screen while
  the menu is open. Expect: it stays open, dimmed edge to edge and centred.
  Same for the exit question, key bindings and mania keys. neki itself
  closes mod select and most other dialogs on a switch.
- Repeat the first step with compatibility mode on.
