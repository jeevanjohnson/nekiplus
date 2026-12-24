# logo

the patched neki shows the nekiplus logo wherever neki shows its own.

## setup
- `python src/tests/check.py logo` for C1, C2 and C4 to C8.
- `python src/tests/neki.py open` for C3, guide in `src/tests/README.md`.

## claims
- **C1**: both logo pictures inside the patched exe are nekiplus's, in neki's
  own sizes, and every other file neki stores is unchanged.
- **C2**: the icon inside the patched exe is `nekiplus.ico`. a neki without the
  pictures or without an icon is refused.
- **C3**: the main menu and song select show the white framed "n+" and nothing
  of neki's logo. a click on it opens the menu and starts the map.
- **C4**: options → maintenance → "nekiplus settings" has a "Logo colours" button.
  it opens a colour picker inside neki. a colour typed there shows on the main
  menu's logo while the picker is still open.
- **C5**: after "done" and a restart, the main menu and song select show the
  picked colours. the frame stays white.
- **C6**: dragging in the square, the hue bar and the hex, r, g and b boxes all set
  the same colour. a wrong value changes nothing. a drag past the edge stops at it.
- **C7**: "done" and enter save. "cancel" and escape bring the saved colours back.
  a click outside does nothing. the usual colours change no pixel of the logo.
- **C8**: the cursor stays visible on the main menu while a nekiplus page is open,
  moving or resting, and right after the page closes. without a page neki still
  hides a resting cursor after 5 seconds.

## checks
### C1 and C2
- run: `python src/tests/check.py logo`
- expect: `failures=0`.
- control: without the logo step in `NekiPatcher`, the logo tests fail.

### C3
- run: open neki, `picture menu`, click `640 360`, `picture open`, go to song
  select, `picture select`, click `1200 640`.
- a notice can cover the logo in song select. the first click may only close the
  notice. if neki is still in song select, click again.
- expect: "n+" in a white frame on every picture, also around the edge during
  the pulse. the last click prints or leads to `Play`.
- control: the original neki.exe holds the blue logo under the same names.

### C4 and C5, in the real neki out of sight
- run: `python src/tests/check.py logo/game`
- expect: every line is `PASS`. it counts pixels in the picked colours, `#1B2A6B`
  and `#FFD166`, on the logo.
- control: leave `LogoHost.Update(game)` out of `Overlay.Draw`. "the logo changes
  while picking" fails.

### C8, in the real neki out of sight
- run: `python src/tests/check.py logo/game`
- expect: every "the cursor" line is `PASS`.
- control: leave `KeepCursorShown` out of `ClientPatch.Apply`. the three "the cursor
  stays" lines fail.

### C6 and C7, on the real page
- run: `python src/tests/check.py logo/page-1080 logo/page-720`
- expect: every line is `PASS`. on the pictures nothing overlaps or is cut off.
- control: leave `editor.Cancel()` out of `LogoColoursPage.Closed`. "cancel brings
  the saved colours back" fails.

### C4, by hand
- drag in the square and along the hue bar, also in fullscreen. the logo follows
  without a stutter.

## change the logo
the source is `assets/nekiplus-game-logo.svg`. save it as png with a clear
background at 540 and 1080 px into `src/NekiAvatarPatch/Logo`.

## teardown
`python src/tests/neki.py close`
