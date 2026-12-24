# checks

one command runs every check. it needs windows, the .net 8 sdk, python 3.10 or newer,
git bash, powershell 7, ffmpeg, a real neki install and its osu! folder.

```
python src/tests/check.py --list
python src/tests/check.py friend-ranking/patched
python src/tests/check.py friend-ranking
python src/tests/check.py all
```

- the exit code is 0 only if everything asked for ran and passed. 1 means a
  check failed or could not run, 2 means a wrong name.
- a failure shows what is wrong, the full output's path and the command to
  run only that check again.
- `all` runs every unit test once, not again per feature.
- the parts of `replay-render` take from a few seconds to about 4 minutes
  (`whole`). run the whole feature in the background, it takes about 15.
- neki is patched once and the copy is reused until the code or neki changes.
- no check shows a window, plays a sound or takes your mouse and keyboard. each
  neki runs on a hidden desktop. `launch-progress/launch` still needs your neki
  closed.
- `real-neki` leaves pictures of the main menu, results screen and song select
  in the evidence folder, with neki's log and `errors.txt`: every error inside
  neki with its stack, also the ones neki hides.
- `replay-render` has a usual replay. use `--replay` and `--speed` for
  another one. its map must be installed.
- `friend-panel/picture` and `neki-avatar-gate/patched` need the internet.
- full output goes to `src/tests/runs/`, or to `--evidence <folder>`.
- `ORIGINAL_EXE` and `OSU_FOLDER` point to another neki or osu! folder.

## which to run
1. while coding: the feature's `/unit` check.
2. when it works: the whole feature.
3. before saying it is done: `unit` and every feature the change can reach.
4. `real-neki`, only when 1 to 3 cannot show it: how a screen looks, or a crash
   seen only in game.
5. to look around yourself, use the open neki below.

## use neki yourself
opens the patched neki out of sight and keeps it open between commands. you can
keep playing your own neki.

```
python src/tests/neki.py open [--replay file.osr]
python src/tests/neki.py click 640 360
python src/tests/neki.py type "some text"
python src/tests/neki.py key control a
python src/tests/neki.py wheel -3
python src/tests/neki.py picture menu
python src/tests/neki.py back
python src/tests/neki.py close
```

- `picture` prints the path of a png. places are pixels in it, from the top left.
- the other commands print the screen that is open: `Menu`, `SelectPlay`,
  `Rank` for results, `Play`. an animation can still be running, so take a
  picture before the next click.
- from the menu to song select: click `640 360`, `850 215`, `800 262`, with a
  second between them.
- after a command comes nekiplus's last error with its method, if it had one. after
  a crash the next command prints it too. everything is in `src/tests/runs/open-neki`.
- it is offline and has its own scores and settings, but the songs are your real
  ones. never delete a map in it.
- `open` patches the code as it is now. close and open it to see a change.
- it closes by itself after 10 minutes without a command.

## add a check
add a line to `CHECKS` in `checking/catalog.py`. a script prints `PASS <name>`
or `FAIL <name> <what was seen>` for each thing it looks at, and exits with
something other than 0 when one fails.
