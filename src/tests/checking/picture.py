"""One picture of neki's window."""
import struct
import zlib
from dataclasses import dataclass
from pathlib import Path

BYTES = 4
CHANGED = 2.0
CLOSE = 3


@dataclass(frozen=True)
class Area:
    left: int
    top: int
    right: int
    bottom: int

    @property
    def middle(self) -> tuple[int, int]:
        return (self.left + self.right) // 2, (self.top + self.bottom) // 2


@dataclass(frozen=True)
class Picture:
    """The pixels are blue, green, red and one unused byte, with the lowest row first."""
    width: int
    height: int
    pixels: bytes

    @property
    def greens(self) -> bytes:
        return self.pixels[1::BYTES]

    @property
    def light(self) -> float:
        return sum(self.greens) / len(self.greens)

    @property
    def brightest(self) -> int:
        return max(self.greens)

    def part(self, area: Area) -> "Picture":
        width, height = area.right - area.left, area.bottom - area.top
        rows = range(self.height - area.bottom, self.height - area.top)
        starts = [(row * self.width + area.left) * BYTES for row in rows]
        pixels = b"".join(self.pixels[at:at + width * BYTES] for at in starts)
        return Picture(width, height, pixels)

    def differs(self, other: "Picture", area: Area) -> bool:
        mine, theirs = self.part(area).pixels[1::BYTES], other.part(area).pixels[1::BYTES]
        change = sum(abs(one - two) for one, two in zip(mine, theirs, strict=True))
        return change / len(mine) > CHANGED

    def shows(self, colour: tuple[int, int, int], area: Area) -> int:
        """How many pixels in the area have this red, green and blue, give or take a little."""
        red, green, blue = colour
        pixels = self.part(area).pixels
        channels = zip(pixels[2::BYTES], pixels[1::BYTES], pixels[0::BYTES], strict=True)
        return sum(abs(r - red) <= CLOSE and abs(g - green) <= CLOSE and abs(b - blue) <= CLOSE
                   for r, g, b in channels)

    def save(self, path: Path) -> None:
        colours = bytearray(self.width * self.height * 3)
        for place in range(3):
            colours[place::3] = self.pixels[2 - place::BYTES]
        row = self.width * 3
        starts = range(len(colours) - row, -1, -row)
        rows = b"".join(b"\0" + colours[at:at + row] for at in starts)
        header = struct.pack(">IIBBBBB", self.width, self.height, 8, 2, 0, 0, 0)
        path.write_bytes(b"\x89PNG\r\n\x1a\n" + png_part(b"IHDR", header)
                         + png_part(b"IDAT", zlib.compress(rows)) + png_part(b"IEND", b""))


def png_part(name: bytes, data: bytes) -> bytes:
    return struct.pack(">I", len(data)) + name + data + struct.pack(">I", zlib.crc32(name + data))
