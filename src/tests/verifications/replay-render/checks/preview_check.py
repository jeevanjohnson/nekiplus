"""Runs one hidden preview, changes its settings live and looks for windows it shows."""
import ctypes
import json
import mmap
import os
import shutil
import struct
import subprocess
import sys
import threading
import time
from ctypes import wintypes
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
from render_check import HEIGHT, WIDTH, hits_in, make_folder
from screen_check import map_of

HEADER = 64
SHARE_BYTES = HEADER + 1920 * 1200 * 4
SEEK_MS = 40_000


class Preview:
    def __init__(self, folder: Path, replay: Path, **settings: int) -> None:
        self.windows: set[str] = set()
        self.took_focus = False
        self.mistakes: dict[str, list[int]] = {}
        self.sound: list[float] = []
        name = f"nekiplus-check-{os.getpid()}"
        self.share = mmap.mmap(-1, SHARE_BYTES, tagname=name)
        config = next(path for path in (folder / "data" / "config").glob("neki.*.cfg"))
        lines = [line for line in config.read_text("utf-8").splitlines()
                 if line.split("=")[0].strip() not in settings]
        config.write_text("\n".join(lines + [f"{key} = {value}" for key, value in settings.items()]), "utf-8")
        shutil.copy(replay, folder / "replay.osr")
        (folder / "job.json").write_text(json.dumps({
            "Kind": 1, "PictureShare": name, "Width": WIDTH, "Height": HEIGHT, "FramesPerSecond": 60,
            "Subframes": 1, "StartMs": SEEK_MS, "EndMs": None, "ShowKeys": True,
            "ShowMods": True, "ShowScoreboard": False}))
        self.process = subprocess.Popen(
            [str(folder / "neki-render.exe"), str(folder / "replay.osr")], cwd=folder, text=True,
            env={**os.environ, "NEKIPLUS_RENDER_JOB": str(folder / "job.json")},
            stdin=subprocess.PIPE, stdout=subprocess.PIPE)
        threading.Thread(target=self.listen, daemon=True).start()
        threading.Thread(target=self.watch, daemon=True).start()

    def listen(self) -> None:
        for line in self.process.stdout:
            word, *times = line.split()
            if word == "mistakes":
                breaks, misses = " ".join(times).split("|")
                self.mistakes = {"sliderbreaks": [int(time) for time in breaks.split()],
                                 "misses": [int(time) for time in misses.split()]}
            elif word == "sound":
                self.sound = [float(number) for number in times]

    def watch(self) -> None:
        user = ctypes.windll.user32
        kind = ctypes.WINFUNCTYPE(ctypes.c_bool, wintypes.HWND, wintypes.LPARAM)

        def look(window: int, _: int) -> bool:
            owner = wintypes.DWORD()
            user.GetWindowThreadProcessId(window, ctypes.byref(owner))
            if owner.value == self.process.pid and user.IsWindowVisible(window):
                title = ctypes.create_unicode_buffer(200)
                user.GetWindowTextW(window, title, 200)
                self.windows.add(title.value)
            return True

        while self.process.poll() is None:
            user.EnumWindows(kind(look), 0)
            owner = wintypes.DWORD()
            user.GetWindowThreadProcessId(user.GetForegroundWindow(), ctypes.byref(owner))
            self.took_focus |= owner.value == self.process.pid
            time.sleep(0.01)

    def send(self, line: str) -> None:
        self.process.stdin.write(line + "\n")
        self.process.stdin.flush()

    @property
    def number(self) -> int:
        return struct.unpack_from("<i", self.share, 0)[0]

    @property
    def song_ms(self) -> int:
        return struct.unpack_from("<i", self.share, 12)[0]

    def light(self, left: float, top: float, right: float, bottom: float) -> float:
        """Average brightness of a part of the picture; its lowest row comes first."""
        total = count = 0
        for y in range(int(top * HEIGHT), int(bottom * HEIGHT), 4):
            start = HEADER + ((HEIGHT - 1 - y) * WIDTH + int(left * WIDTH)) * 4
            row = self.share[start:start + int((right - left) * WIDTH) * 4]
            total += sum(row[1::16])
            count += len(row[1::16])
        return total / count


def song_length(map_file: Path, ffmpeg: str) -> int:
    lines = map_file.read_text("utf-8-sig").splitlines()
    name = next(line for line in lines if line.startswith("AudioFilename")).split(":", 1)[1].strip()
    said = subprocess.run(
        [str(Path(ffmpeg).with_name("ffprobe.exe")), "-v", "error", "-show_entries",
         "format=duration", "-of", "csv=p=0", str(map_file.parent / name)],
        stdout=subprocess.PIPE, check=True).stdout
    return int(float(said) * 1000)


def main() -> int:
    neki, osu, work, replay = sys.argv[1:5]
    folder = Path(work)
    make_folder(Path(neki), osu, folder)
    failures = 0

    def check(name: str, passed: bool, detail: object) -> None:
        nonlocal failures
        failures += not passed
        print("PASS" if passed else "FAIL", name, detail)

    # A job without OutputLevel keeps the speakers silent.
    preview = Preview(folder, Path(replay), VolumeUniversal=100, VolumeInactive=100,
                      DimLevel=100, ShowInterface=1, FrameSync="Custom", CustomFrameLimit=240)
    try:
        preview.send("pause")
        end = time.time() + 60
        while (preview.number == 0 or abs(preview.song_ms - SEEK_MS) > 100) and time.time() < end:
            time.sleep(0.05)
        check("a paused preview waits at the wanted time", abs(preview.song_ms - SEEK_MS) <= 100, preview.song_ms)
        found = len(preview.mistakes.get("misses", []))
        header = int(hits_in(Path(replay)).split()[-1])
        check("the preview finds every miss of the replay", found == header, f"{found}, the replay says {header}")
        breaks = preview.mistakes.get("sliderbreaks", [])
        check("slider breaks are told apart from misses", len(breaks) > 0
              and not set(breaks) & set(preview.mistakes["misses"]), f"{len(breaks)} slider breaks")
        time.sleep(2)
        whole, hud = (0.0, 0.0, 1.0, 1.0), (0.75, 0.0, 1.0, 0.1)
        dark, with_hud = preview.light(*whole), preview.light(*hud)
        preview.send("set ShowInterface 0")
        time.sleep(2)
        without_hud = preview.light(*hud)
        check("HUD goes away live", without_hud < with_hud / 2, f"{with_hud:.1f} -> {without_hud:.1f}")
        preview.send("set DimLevel 0")
        time.sleep(2)
        bright = preview.light(*whole)
        check("dim changes live", bright > dark + 10, f"{dark:.1f} -> {bright:.1f}")
        before = preview.number
        preview.send("play")
        time.sleep(2)
        check("the preview still plays", preview.number > before + 30 and preview.song_ms > SEEK_MS + 1000,
              f"{preview.number - before} pictures, at {preview.song_ms}")
        loud = preview.sound[0]
        check("a running preview tells its loudness", -60 < loud < 0, f"{loud:.1f} LUFS")
        for volume in ("VolumeMusic", "VolumeHitSound", "VolumeEffect"):
            preview.send(f"set {volume} 10")
        time.sleep(3)
        quiet = preview.sound[0]
        check("the volumes change live and are measured anew", quiet < loud - 10,
              f"{loud:.1f} -> {quiet:.1f} LUFS")
        length = song_length(map_of(Path(replay), Path(osu)), sys.argv[5])
        preview.send("seek 99999999")
        end = time.time() + 90
        while abs(preview.song_ms - length) > 400 and time.time() < end:
            time.sleep(0.05)
        check("the preview plays to the end of the song", abs(preview.song_ms - length) <= 400,
              f"{preview.song_ms} of {length}")
        time.sleep(4)
        preview.send(f"seek {SEEK_MS}")
        time.sleep(3)
        check("it can go back from there", 0 < preview.song_ms - SEEK_MS < 5000, preview.song_ms)
        check("no window was ever visible", not preview.windows, sorted(preview.windows))
        check("the keyboard focus was never taken", not preview.took_focus, "")
    finally:
        preview.process.kill()
        preview.process.wait()
    print(f"failures={failures}")
    return failures


if __name__ == "__main__":
    sys.exit(main())
