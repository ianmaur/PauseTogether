"""Draws resources/modicon.png (256x256) with no third-party libraries.

Run: python tools/make_icon.py
"""
import math
import os
import struct
import zlib

SIZE = 256
SS = 4  # supersampling per axis for anti-aliasing

BG_TOP = (38, 52, 72)
BG_BOTTOM = (22, 30, 44)
SUN_IN = (255, 205, 112)
SUN_OUT = (236, 140, 52)
RAY = (246, 170, 74)
BAR = (30, 36, 50)


def rounded_rect(x, y, x0, y0, x1, y1, r):
    cx = min(max(x, x0 + r), x1 - r)
    cy = min(max(y, y0 + r), y1 - r)
    return (x - cx) ** 2 + (y - cy) ** 2 <= r * r


def color_at(x, y):
    """Returns (r, g, b, a) for a point in 0..SIZE coordinates."""
    if not rounded_rect(x, y, 8, 8, SIZE - 8, SIZE - 8, 44):
        return (0, 0, 0, 0)

    t = y / SIZE
    c = tuple(BG_TOP[i] * (1 - t) + BG_BOTTOM[i] * t for i in range(3))

    cx, cy = SIZE / 2, SIZE / 2
    dx, dy = x - cx, y - cy
    d = math.hypot(dx, dy)

    # Sun rays: 12 tapered spokes between the disc and the frame.
    ang = math.atan2(dy, dx)
    spoke = abs(((ang / (2 * math.pi / 12)) + 0.5) % 1 - 0.5)
    if 74 < d < 108 and spoke < 0.13 * (108 - d) / 34 + 0.02:
        c = RAY

    # Sun disc with a soft radial gradient.
    if d <= 66:
        k = d / 66
        c = tuple(SUN_IN[i] * (1 - k) + SUN_OUT[i] * k for i in range(3))

        # Two pause bars.
        for bx in (cx - 21, cx + 9):
            if rounded_rect(x, y, bx, cy - 30, bx + 12, cy + 30, 4):
                c = BAR

    return (c[0], c[1], c[2], 255)


def render():
    rows = []
    n = SS * SS
    for py in range(SIZE):
        row = bytearray([0])  # PNG filter: none
        for px in range(SIZE):
            acc = [0.0, 0.0, 0.0, 0.0]
            for sy in range(SS):
                for sx in range(SS):
                    r, g, b, a = color_at(px + (sx + 0.5) / SS, py + (sy + 0.5) / SS)
                    acc[0] += r * a
                    acc[1] += g * a
                    acc[2] += b * a
                    acc[3] += a
            alpha = acc[3] / n
            if acc[3] > 0:
                rgb = [acc[i] / acc[3] for i in range(3)]
            else:
                rgb = [0, 0, 0]
            row += bytes([round(rgb[0]), round(rgb[1]), round(rgb[2]), round(alpha)])
        rows.append(bytes(row))
    return b"".join(rows)


def write_png(path, raw):
    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    ihdr = struct.pack(">IIBBBBB", SIZE, SIZE, 8, 6, 0, 0, 0)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")
    with open(path, "wb") as f:
        f.write(png)


if __name__ == "__main__":
    out = os.path.join(os.path.dirname(__file__), "..", "resources", "modicon.png")
    write_png(os.path.normpath(out), render())
    print("wrote", os.path.normpath(out))
