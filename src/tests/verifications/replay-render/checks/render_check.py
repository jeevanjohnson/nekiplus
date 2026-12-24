"""Renders one replay in a throwaway neki folder and compares the result with the replay."""
import json
import os
import re
import shutil
import struct
import subprocess
import sys
from pathlib import Path

from checking.stage import HEIGHT, RATE, WIDTH, Part, Stage, map_hash, run_part, set_config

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


def use_gamma_by_ar(folder: Path, _: Path, gamma: float) -> None:
    set_config(folder, GAMMA_KEY, f"-20.0-20.0={gamma}")


def use_gamma_of_map(folder: Path, replay: Path, gamma: float) -> None:
    """neki keeps one gamma per map and AR, so this one is set for every AR."""
    set_config(folder, GAMMA_KEY, "")
    beatmap = map_hash(replay)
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


def render_clip(stage: Stage, **changes: object) -> tuple[Path, str]:
    clip = stage.folder / "clip.mp4"
    said = render(stage.folder, stage.replay, stage.ffmpeg, clip,
                  StartMs=CLIP_START_MS, EndMs=CLIP_END_MS, **changes)
    return clip, said


def clip_light(stage: Stage) -> float:
    clip, _ = render_clip(stage)
    return facts_of(stage.ffmpeg, clip)[2]


def check_hits(stage: Stage, name: str, said: str) -> None:
    expected = hits_in(stage.replay)
    stage.check(name, said_hits(said) == expected, f"got {said_hits(said)!r}, want {expected!r}")


def check_whole(stage: Stage) -> None:
    whole = stage.folder / "whole.mp4"
    said = render(stage.folder, stage.replay, stage.ffmpeg, whole, ShowMods=False)
    check_hits(stage, "R-C1 combo and hits match the replay", said)
    pictures, sound, light, loudest = facts_of(stage.ffmpeg, whole)
    stage.check("whole map has a picture", light > 18, f"brightest average {light}")
    stage.check("whole map has sound", loudest > -30, f"{loudest} dB")
    stage.check("sound is as long as the picture", abs(sound - pictures / RATE) < 0.1,
                f"{sound:.2f} s and {pictures / RATE:.2f} s")


def check_clip(stage: Stage) -> None:
    clip, said = render_clip(stage, Subframes=8, ShowResults=True)
    check_hits(stage, "a clip's results match the replay", said)
    pictures = facts_of(stage.ffmpeg, clip)[0]
    want = CLIP_SECONDS / stage.speed + RESULTS_SECONDS
    stage.check("a clip is as long as chosen plus the results", abs(pictures / RATE - want) < 0.1,
                f"{pictures / RATE:.2f} s, want {want:.2f} s")
    broken = render(stage.folder, stage.replay, str(stage.folder / "no-ffmpeg.exe"),
                    stage.folder / "broken.mp4")
    stage.check("a missing ffmpeg is reported", "failed" in broken, "")


def check_look(stage: Stage) -> None:
    board = [{"Line": f"{place}|player {place}|{9_000_000 // place}|100|0|1|200|0|0|0|1|0|{place}|{place}"
              "|1700000000|1", "Pp": 100.0 / place} for place in range(1, 8)]
    set_config(stage.folder, "RankType", "Top")
    boards = {}
    for rows in ([], board):
        clip, _ = render_clip(stage, ShowScoreboard=True, BoardRows=rows)
        boards[len(rows)] = board_light(stage.ffmpeg, clip)
    stage.check("a video has the online scores on its scoreboard", boards[7] > boards[0] + 1,
                f"light where rows 3 to 6 are: {boards[0]:.2f} -> {boards[7]:.2f}")

    lights = {}
    for on in (0, 1):
        for key in SWITCHES:
            set_config(stage.folder, key, on)
        lights[on] = clip_light(stage)
    stage.check("neki's look switches change the picture but keep it whole",
                0.05 < abs(lights[1] - lights[0]) < 10, f"brightest average {lights[0]} -> {lights[1]}")


def check_gamma(stage: Stage) -> None:
    for name, use in (("by AR", use_gamma_by_ar), ("of one map", use_gamma_of_map)):
        shades = {}
        for gamma in (1.0, 2.0):
            use(stage.folder, stage.replay, gamma)
            shades[gamma] = clip_light(stage)
        stage.check(f"neki draws the gamma {name} into a video", shades[2.0] > shades[1.0] + 5,
                    f"brightest average {shades[1.0]} -> {shades[2.0]}")
    forget_gamma(stage.folder)
    light = clip_light(stage)
    stage.check("a video without the gamma is as dark as before", abs(light - shades[1.0]) < 1,
                f"brightest average {light}")


def check_sound(stage: Stage) -> None:
    levels = {}
    for master in (100, 50):
        set_config(stage.folder, "VolumeUniversal", master)
        clip, said = render_clip(stage)
        levels[master] = said_sound(said)
        heard = heard_sound(stage.ffmpeg, clip)
        stage.check(f"the loudness shown at master {master} is what ffmpeg measures",
                    levels[master][1] > 0 or abs(levels[master][0] - heard) < 0.6,
                    f"{levels[master][0]:.1f} LUFS, ffmpeg says {heard:.1f}")
    drop = levels[100][0] - levels[50][0]
    stage.check("half the master volume is 6 dB less", abs(drop - 6.02) < 0.5, f"{drop:.2f} dB")
    set_config(stage.folder, "VolumeUniversal", 100)
    set_config(stage.folder, "VolumeHitSound", 0)
    _, said = render_clip(stage)
    stage.check("hits have their own volume", said_sound(said)[0] < levels[100][0] - 0.2,
                f"{said_sound(said)[0]:.1f} LUFS without hits")


PARTS: dict[str, Part] = {"whole": check_whole, "clip": check_clip, "look": check_look,
                          "gamma": check_gamma, "sound": check_sound}

if __name__ == "__main__":
    sys.exit(run_part(PARTS))
