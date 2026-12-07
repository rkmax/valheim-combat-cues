"""Draws package/thunderstore/icon.png (256x256, the size Thunderstore asks for)."""
import math
from pathlib import Path

from PIL import Image, ImageDraw

S, K = 256, 4  # drawn at 4x and scaled down, for smooth edges
INK = (10, 12, 16, 255)
img = Image.new("RGBA", (S * K, S * K), (38, 44, 52, 255))
d = ImageDraw.Draw(img)


def xy(pts):
    return [(x * K, y * K) for x, y in pts]


def shape(pts, color):
    d.polygon(xy(pts), fill=color, outline=INK, width=5 * K)


def ring(cx, cy, rx, color, w, ry=None, start=0, end=360):
    """Ring of width w centred on the radius, over a dark border."""
    ry = rx if ry is None else ry
    for c, width in ((INK, w + 10), (color, w)):
        ax, ay = rx + width / 2, ry + width / 2
        d.arc(xy([(cx - ax, cy - ay), (cx + ax, cy + ay)]), start, end, fill=c, width=round(width * K))


# map grid
for i in range(0, S, 32):
    d.line(xy([(i, 0), (i, S)]), fill=(52, 60, 70, 255), width=2 * K)
    d.line(xy([(0, i), (S, i)]), fill=(52, 60, 70, 255), width=2 * K)

CYAN = (64, 200, 230, 255)
CYAN_DARK = (34, 128, 160, 255)
VIOLET = (168, 112, 240, 255)
cx = 106


def shield(scale):
    """Heater shield outline around (cx, 124), scaled from its middle."""
    side = [(cx + 58, 46), (cx + 58, 116)]
    for i in range(1, 13):
        t = i / 12
        x = (1 - t) ** 2 * (cx + 58) + 2 * (1 - t) * t * (cx + 58) + t * t * cx
        y = (1 - t) ** 2 * 116 + 2 * (1 - t) * t * 186 + t * t * 222
        side.append((x, y))
    pts = side + [(2 * cx - x, y) for x, y in reversed(side[:-1])]
    return [(cx + (x - cx) * scale, 124 + (y - 124) * scale) for x, y in pts]


# parry: shield
shape(shield(1.0), CYAN)
shape(shield(0.62), CYAN_DARK)

# roll: curved arrow sweeping round the shield
ocx, ocy, r = 112, 134, 106
ring(ocx, ocy, r, VIOLET, 16, start=-52, end=58)
a = math.radians(-52)
ex, ey = ocx + r * math.cos(a), ocy + r * math.sin(a)
fx, fy = math.sin(a), -math.cos(a)  # direction of travel at the end
nx, ny = -fy, fx
shape([(ex + fx * 30, ey + fy * 30), (ex - fx * 4 + nx * 24, ey - fy * 4 + ny * 24),
       (ex - fx * 4 - nx * 24, ey - fy * 4 - ny * 24)], VIOLET)

out = Path(__file__).resolve().parent.parent / "package" / "thunderstore" / "icon.png"
out.parent.mkdir(parents=True, exist_ok=True)
img.resize((S, S), Image.LANCZOS).save(out)
print(out)
