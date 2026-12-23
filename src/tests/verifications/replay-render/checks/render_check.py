"""Renders one replay in a throwaway neki folder and compares the result with the replay."""
import json
import os
import re
import shutil
import struct
import subprocess
import sys
from pathlib import Path

SECRETS = {"Username", "Password", "DiscordBotToken", "OsuApiClientId",
           "OsuApiClientSecret", "CredentialEndpoint"}
WIDTH, HEIGHT, RATE = 1280, 720, 60
CLIP_START_MS, CLIP_END_MS = 20_000, 25_000
RESULTS_SECONDS = 8
GAMMA_KEY, GAMMA_FILE = "GameplayGammaByAR", "neki.gamma.json"
SWITCHES = ("CursorTrail", "SmoothCursorTrail", "AutomaticCursorSizing", "SnakingSliders",
            "SnakingOutSliders", "HighQualitySliders", "ComboColourSliderBall", "HitLighting",
            "ComboBurst", "InstantFade", "Shaders", "BloomSoftening")
CLIP_SECONDS = (CLIP_END_MS - CLIP_START_MS) / 1000


def hits_in(replay: Path) -> str:
    """The header holds mode, version and three texts, then the counts."""
    data = replay.read_bytes()
    at = 5
    for _ in range(3):
        if data[at] != 0x0B:
            at += 1
            continue
        at, length, shift = at + 1, 0, 0
        while True:
            byte = data[at]
            length |= (byte & 127) << shift
            at, shift = at + 1, shift + 7
            if byte < 128:
                break
        at += length
    counts = struct.unpack_from("<6HiH", data, at)
    return " ".join(str(count) for count in (counts[7], *counts[:6]))


def said_hits(text: str) -> str | None:
    """The combo and hits the worker told neki+, without the points."""
    score = re.search(r"^score \S+ (.+)$", text, re.MULTILINE)
    return score[1].strip() if score else None


def make_folder(neki: Path, osu: str, folder: Path) -> None:
    for name in ("databases", "native", "config"):
        shutil.copytree(neki / "data" / name, folder / "data" / name)
    (folder / "data" / "replays").mkdir()
    (folder / "data" / "replays.moved").write_text("done\r\n")
    (folder / "neki.ini").write_text(
        f"OsuFolder = {osu}\nFullyOffline = true\nSkipLauncher = true\n", "utf-8-sig")
    wanted = {"Width": WIDTH, "Height": HEIGHT, "FrameSync": "Unlimited", "Fullscreen": 0,
              "Letterboxing": 0, "LowLatencyAudio": 0, "VolumeUniversal": 100, "VolumeInactive": 100,
              "VolumeMusic": 80, "VolumeHitSound": 80, "VolumeEffect": 80, "Offset": 0, "DiscordRichPresence": 0,
              "DiscordBotEnabled": 0, "OsuApiEnabled": 0, "CheckBeatmapUpdates": 0}
    for config in (folder / "data" / "config").glob("*.cfg"):
        lines = config.read_text("utf-8-sig").splitlines()
        kept = [line for line in lines
                if line.split("=")[0].strip() not in SECRETS | wanted.keys()]
        if config.name != "neki.cfg":
            kept += [f"{key} = {value}" for key, value in wanted.items()]
        config.write_text("\n".join(kept) + "\n", "utf-8")


def set_config(folder: Path, key: str, value: int | str) -> None:
    for config in (folder / "data" / "config").glob("neki.*.cfg"):
        lines = [line for line in config.read_text("utf-8").splitlines()
                 if line.split("=")[0].strip() != key]
        config.write_text("\n".join([*lines, f"{key} = {value}"]) + "\n", "utf-8")


def use_gamma_by_ar(folder: Path, _: Path, gamma: float) -> None:
    set_config(folder, GAMMA_KEY, f"-20.0-20.0={gamma}")


def use_gamma_of_map(folder: Path, replay: Path, gamma: float) -> None:
    """neki keeps one gamma per map and AR, so this one is set for every AR."""
    set_config(folder, GAMMA_KEY, "")
    data = replay.read_bytes()
    beatmap = data[7:7 + data[6]].decode("ascii")
    gammas = {f"{beatmap}@{step / 100:.2f}": gamma for step in range(-1000, 1501)}
    (folder / "data" / "config" / GAMMA_FILE).write_text(json.dumps(gammas))


def forget_gamma(folder: Path) -> None:
    """What neki+ does when gamma is off in the look tab."""
    set_config(folder, GAMMA_KEY, "")
    (folder / "data" / "config" / GAMMA_FILE).unlink()


def said_sound(text: str) -> tuple[float, float]:
    """The loudness in LUFS and the highest peak in dB that the worker told neki+."""
    lufs, peak, *_ = re.findall(r"^sound (.+)$", text, re.MULTILINE)[-1].split()
    return float(lufs), float(peak)


def heard_sound(ffmpeg: str, video: Path) -> float:
    """The loudness ffmpeg's own meter finds in the finished video."""
    seen = subprocess.run(
        [ffmpeg, "-hide_banner", "-i", str(video), "-af", "ebur128", "-f", "null", "-"],
        stderr=subprocess.PIPE, check=False).stderr.decode("utf-8", "replace")
    return float(re.findall(r"I:\s+(-?[\d.]+) LUFS", seen)[-1])


def render(folder: Path, replay: Path, ffmpeg: str, video: Path, **changes: object) -> str:
    shutil.copy(replay, folder / "replay.osr")
    job = {"Kind": 0, "OutputPath": str(video), "FfmpegPath": ffmpeg,
           "EncoderArguments": "-c:v libx264 -preset veryfast -crf 23 -pix_fmt yuv420p",
           "PictureShare": "", "Width": WIDTH, "Height": HEIGHT, "FramesPerSecond": RATE,
           "Subframes": 1, "StartMs": None, "EndMs": None, "ShowResults": False,
           "ShowKeys": True, "ShowMods": True, "ShowScoreboard": False, **changes}
    (folder / "job.json").write_text(json.dumps(job))
    done = subprocess.run(
        [str(folder / "neki-render.exe"), str(folder / "replay.osr")],
        cwd=folder, env={**os.environ, "NEKIPLUS_RENDER_JOB": str(folder / "job.json")},
        stdin=subprocess.DEVNULL, stdout=subprocess.PIPE, timeout=900, check=False)
    text = done.stdout.decode("utf-8", "replace")
    print("\n".join(text.splitlines()[-3:]))
    return text


def facts_of(ffmpeg: str, video: Path) -> tuple[int, float, float, float]:
    """Pictures, sound seconds, brightest average picture and loudest sound."""
    seen = subprocess.run(
        [ffmpeg, "-hide_banner", "-i", str(video), "-vf",
         "signalstats,metadata=print:key=lavfi.signalstats.YAVG", "-af", "volumedetect",
         "-f", "null", "-"], stderr=subprocess.PIPE, check=False).stderr.decode("utf-8", "replace")
    light = [float(value) for value in re.findall(r"YAVG=([\d.]+)", seen)]
    loudest = float(re.search(r"max_volume: (-?[\d.]+) dB", seen)[1])
    length = subprocess.run(
        [str(Path(ffmpeg).with_name("ffprobe.exe")),
         "-v", "error", "-select_streams", "a", "-show_entries", "stream=duration",
         "-of", "csv=p=0", str(video)], stdout=subprocess.PIPE, check=True)
    return len(light), float(length.stdout), max(light), loudest


def board_light(ffmpeg: str, video: Path) -> float:
    """How light the left edge is where only a scoreboard with many rows reaches."""
    pixels = subprocess.run(
        [ffmpeg, "-v", "error", "-ss", "3", "-i", str(video), "-frames:v", "1",
         "-vf", "crop=iw*0.1:ih*0.28:0:ih*0.57", "-f", "rawvideo", "-pix_fmt", "gray", "-"],
        stdout=subprocess.PIPE, check=True).stdout
    return sum(pixels) / len(pixels)


def main() -> int:
    neki, osu, work, replay, ffmpeg = sys.argv[1:6]
    speed = float(sys.argv[6])
    folder = Path(work)
    make_folder(Path(neki), osu, folder)
    failures = 0

    def check(name: str, passed: bool, detail: object) -> None:
        nonlocal failures
        failures += not passed
        print("PASS" if passed else "FAIL", name, detail)

    whole = folder / "whole.mp4"
    said = render(folder, Path(replay), ffmpeg, whole, ShowMods=False)
    expected = hits_in(Path(replay))
    check("R-C1 combo and hits match the replay", said_hits(said) == expected,
          f"got {said_hits(said)!r}, want {expected!r}")
    pictures, sound, light, loudest = facts_of(ffmpeg, whole)
    check("whole map has a picture", light > 18, f"brightest average {light}")
    check("whole map has sound", loudest > -30, f"{loudest} dB")
    check("sound is as long as the picture", abs(sound - pictures / RATE) < 0.1,
          f"{sound:.2f} s and {pictures / RATE:.2f} s")

    clip = folder / "clip.mp4"
    said = render(folder, Path(replay), ffmpeg, clip, StartMs=CLIP_START_MS, EndMs=CLIP_END_MS,
                  Subframes=8, ShowResults=True)
    check("a clip's results match the replay", said_hits(said) == expected,
          f"got {said_hits(said)!r}, want {expected!r}")
    pictures, sound, _, _ = facts_of(ffmpeg, clip)
    want = CLIP_SECONDS / speed + RESULTS_SECONDS
    check("a clip is as long as chosen plus the results", abs(pictures / RATE - want) < 0.1,
          f"{pictures / RATE:.2f} s, want {want:.2f} s")

    board = [{"Line": f"{place}|player {place}|{9_000_000 // place}|100|0|1|200|0|0|0|1|0|{place}|{place}"
              "|1700000000|1", "Pp": 100.0 / place} for place in range(1, 8)]
    set_config(folder, "RankType", "Top")
    boards = {}
    for rows in ([], board):
        render(folder, Path(replay), ffmpeg, clip, StartMs=CLIP_START_MS, EndMs=CLIP_END_MS,
               ShowScoreboard=True, BoardRows=rows)
        boards[len(rows)] = board_light(ffmpeg, clip)
    check("a video has the online scores on its scoreboard", boards[7] > boards[0] + 1,
          f"light where rows 3 to 6 are: {boards[0]:.2f} -> {boards[7]:.2f}")

    lights = {}
    for on in (0, 1):
        for key in SWITCHES:
            set_config(folder, key, on)
        render(folder, Path(replay), ffmpeg, clip, StartMs=CLIP_START_MS, EndMs=CLIP_END_MS)
        lights[on] = facts_of(ffmpeg, clip)[2]
    check("neki's look switches change the picture but keep it whole",
          0.05 < abs(lights[1] - lights[0]) < 10, f"brightest average {lights[0]} -> {lights[1]}")

    for name, use in (("by AR", use_gamma_by_ar), ("of one map", use_gamma_of_map)):
        shades = {}
        for gamma in (1.0, 2.0):
            use(folder, Path(replay), gamma)
            render(folder, Path(replay), ffmpeg, clip, StartMs=CLIP_START_MS, EndMs=CLIP_END_MS)
            shades[gamma] = facts_of(ffmpeg, clip)[2]
        check(f"neki draws the gamma {name} into a video", shades[2.0] > shades[1.0] + 5,
              f"brightest average {shades[1.0]} -> {shades[2.0]}")
    forget_gamma(folder)
    render(folder, Path(replay), ffmpeg, clip, StartMs=CLIP_START_MS, EndMs=CLIP_END_MS)
    light = facts_of(ffmpeg, clip)[2]
    check("a video without the gamma is as dark as before", abs(light - shades[1.0]) < 1,
          f"brightest average {light}")

    levels = {}
    for master in (100, 50):
        set_config(folder, "VolumeUniversal", master)
        said = render(folder, Path(replay), ffmpeg, clip, StartMs=CLIP_START_MS, EndMs=CLIP_END_MS)
        levels[master] = said_sound(said)
        heard = heard_sound(ffmpeg, clip)
        check(f"the loudness shown at master {master} is what ffmpeg measures",
              levels[master][1] > 0 or abs(levels[master][0] - heard) < 0.6,
              f"{levels[master][0]:.1f} LUFS, ffmpeg says {heard:.1f}")
    drop = levels[100][0] - levels[50][0]
    check("half the master volume is 6 dB less", abs(drop - 6.02) < 0.5, f"{drop:.2f} dB")
    set_config(folder, "VolumeUniversal", 100)
    set_config(folder, "VolumeHitSound", 0)
    said = render(folder, Path(replay), ffmpeg, clip, StartMs=CLIP_START_MS, EndMs=CLIP_END_MS)
    check("hits have their own volume", said_sound(said)[0] < levels[100][0] - 0.2,
          f"{said_sound(said)[0]:.1f} LUFS without hits")

    broken = folder / "broken.mp4"
    said = render(folder, Path(replay), str(folder / "no-ffmpeg.exe"), broken)
    check("a missing ffmpeg is reported", "failed" in said, "")
    print(f"failures={failures}")
    return failures


if __name__ == "__main__":
    sys.exit(main())
