# gif pictures

a gif picked as the profile picture moves in the patched neki.

## setup
`python src/tests/check.py gif-pictures`. the real neki runs out of sight and the gifs
are made by ffmpeg: red, then blue, with green sides that neki has to cut off.

## claims
- **C1**: a gif picked in "Profile settings" moves on the card of the main menu and in
  song select, cut to its middle square.
- **C2**: it moves again after a restart.
- **C3**: picking a still picture ends the movement, and "remove" takes the picture away.
- **C4**: a gif of 8000x4000 pixels moves too.
- **C5**: a broken gif leaves the still picture, and neki goes on.
- **C6**: a gif is saved only after neki has saved the still picture, and is found again
  when the profile's jpg is renamed or copied. gifs of old pictures are deleted.

## checks
### C1 to C5
- run: `python src/tests/check.py gif-pictures/game`
- expect: every line is `PASS`. behind a movement line stand the colours that were seen,
  like `red blue red blue`, and never `green`.
- control: leave `GifHost.Update(game)` out of `Overlay.Draw`. the four lines about
  movement fail with only `red`.
### C6
- run: `python src/tests/check.py gif-pictures/unit`
- control: leave the `Picked` call out of `GifPatch`. the test on its place fails.
### by hand
- the player's own rows in an online leaderboard move too. the hidden neki is offline and
  has none.
- a real gif looks right in speed and smoothness.
