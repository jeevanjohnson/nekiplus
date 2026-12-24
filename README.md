<img src="assets/nekiplus-logo.png" alt="nekiplus logo" width="128" />

# nekiplus

a launcher for the [neki client](https://nekigame.nekiak.com/) that includes features I wish it had.

## features

### replay videos

turn a replay into a smooth video from inside neki, with no screen recording and no dropped frames. right-click a score and pick "render score", or press "render video" on the results screen.

- works with your own scores and online scores that have a replay
- preview the replay, jump between your mistakes, and cut the video to the part you want
- up to 4k and 120 fps, with optional motion blur
- pick the skin, hud, background dim, and scoreboard just for the video, and save looks you like
- set music and hit volumes, and see if youtube would turn your video down
- queue up videos and keep playing while they render. the queue is still there after you close neki

videos need [ffmpeg](https://ffmpeg.org/download.html#build-windows), a free tool that nekiplus does not include. the easiest way to get it is to run `winget install Gyan.FFmpeg` in a terminal, then restart nekiplus.

### leaderboards

- fixed leaderboard profile pictures
- separate ranking menus for local, global, and friends boards, with score, pp, and selected-mod views where supported
- global pp leaderboards, including your best-pp personal best and its place in the list
- a setting under options > nekiplus to show or hide score on pp leaderboards
- with score hidden, pp leaderboards rank the in-game scoreboard by live pp too
- an estimated place on the global score leaderboard when your best is outside the top 100, like "#1,300 of 10,972"
- right-click a leaderboard score to open its osu! page or the player's profile in your browser
- leaderboards refresh right away when you delete a score or switch profiles
- friend leaderboards with loading progress, plus yellow friend names on local and global boards

### friends

- a friends button beside the song select ranking menus: add by osu! username, remove, clear, or copy friends to another profile
- separate friend lists for each neki profile that follow profile manager renames, clones, merges, and deletions

### launcher

- a launch button that fills up and shows each step until neki is open
- automatic update checks within the launcher, with a notice when a new version is available

### notifications

- nekiplus's messages come out from behind your profile card on the main menu and in song select, and behind a bell on the results screen
- click one to do what it is for, or close it with × or a right click
- a panel with every message since neki opened, with filters
- update nekiplus from inside neki: click to download, click to restart
- turn previews and the sound on or off under options > nekiplus

## warning!

this patcher has only been tested on windows :c

requires the [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (x64).

## getting started

1. download `nekiplus.exe` from the [latest release](https://github.com/jeevanjohnson/nekiplus/releases/latest) and put it in its own folder.
2. launch the patcher. if your neki.exe isn't found, click the pencil to pick it, then click "launch".
3. enjoy the features!

## community

join the [discord server](https://discord.gg/KcgTtV25En) for:

- help with troubleshooting or any errors that pop up
- suggestions for new features
- hanging out with other people who play neki

you can also contact me directly through there!
