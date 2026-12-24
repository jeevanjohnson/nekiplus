# notifications

nekiplus's messages come out from behind the profile card on the main menu and
in song select, and behind a bell on the results screen. a panel on the right
keeps all of them until neki closes. nekiplus is updated from one of them.

## Claims
- **N1**: the list counts unread messages, shows the newest three, waits during a
  map or a covered card, and counts fails without a preview or sound.
- **N2**: the update goes from offer to download to restart. one offer per
  version, a failed download can be tried again, fully offline never asks.
- **N3**: the launcher finds and installs an update for the game and tells the
  version and the percent in lines.
- **N4** (manual): the border is as wide as the card. under the mouse it holds the
  unread ones. closing one leaves the others until the mouse leaves.
- **N5** (manual): results shows no preview. the bell has the number, and the stack
  only opens under the mouse.
- **N6** (manual): the panel dims the game, turns the music down to 40% and gives
  the player's volume back when it closes.
- **N7** (manual): restart closes neki and starts the launcher, which opens neki
  again. neki then says "nekiplus is now v...".
- **N8** (manual): "show previews" and "play a sound" work without a restart.

## Checks
### N1, N2, N3
- Run: `python src/tests/check.py notifications/unit`. Expect: PASS.
- Control: let `NoticeList` show messages while a map is played. The test for
  waiting fails.
### N4 to N8
Look at it in an open neki, `src/tests/README.md` tells how.
- N4: move over the strip under the card, close one message with ×, then leave.
  Expect: the other stays until the mouse leaves. Song select is the same, but
  the border ends right on top of the bottom bar's line and never covers it.
  Look at 1024x768 too.
- N5: open with `--replay`. Expect: a bell with a number at the top right. Its
  stack covers nothing of neki's scroll bar.
- N6: click "see all". Expect: the panel, a dim game. A right click removes a
  message. Escape closes it.
- N7: needs a nekiplus older than the latest release, see U6 in
  `auto-update/verification.md`, with neki online. Click through offer,
  download and restart. Expect: neki closes and opens by itself with the new
  version's message.
- N8: options > nekiplus > notifications. With previews off a new message only
  raises the number.

`neki.py` is offline, so the update offer never shows there.
