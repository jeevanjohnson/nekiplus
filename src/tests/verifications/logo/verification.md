# logo

the patched neki shows the nekiplus logo wherever neki shows its own.

## setup
- `python src/tests/check.py logo` for C1 and C2.
- `python src/tests/neki.py open` for C3, guide in `src/tests/README.md`.

## claims
- **C1**: both logo pictures inside the patched exe are nekiplus's, in neki's
  own sizes, and every other file neki stores is unchanged.
- **C2**: the icon inside the patched exe is `nekiplus.ico`. a neki without the
  pictures or without an icon is refused.
- **C3**: the main menu and song select show the white framed "n+" and nothing
  of neki's logo. a click on it opens the menu and starts the map.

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

## change the logo
the source is `assets/nekiplus-game-logo.svg`. save it as png with a clear
background at 540 and 1080 px into `src/NekiAvatarPatch/Logo`.

## teardown
`python src/tests/neki.py close`
