"""
Background layers behind the farm hill (Assets/Art/Background): distant hills, city, valley.
The sky stays the placeholder from PlaceholderMapBuilder. Run from anywhere:
    python Tools/mapgen/backdrop.py          only previews (Tools/mapgen/backdrop_preview_*.png)
    python Tools/mapgen/backdrop.py write    also overwrites the .aseprite files
Then in Unity: Baa-ricade > Aktualizovat sprity z Aseprite.
"""
import math, random, sys
from pathlib import Path
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT / "Tools"))

def hexc(h): return np.array([int(h[i:i+2], 16) for i in (0, 2, 4)] + [255], np.uint8)

class Layer:
    def __init__(s, w, h): s.w, s.h = w, h; s.a = np.zeros((h, w, 4), np.uint8)
    def put(s, x, y, col):  # y from bottom
        if 0 <= x < s.w and 0 <= y < s.h: s.a[s.h - 1 - y, x] = hexc(col)
    def sil(s, top, col, rim=None):
        c = hexc(col); r = hexc(rim) if rim else None
        for x in range(s.w):
            t = max(0, min(s.h, int(round(top[x]))))
            if t: s.a[s.h - t:, x] = c
            if r is not None and t: s.a[s.h - t, x] = r
    def blob(s, cx, cy, rx, ry, col):
        for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
            for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
                if ((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2 <= 1: s.put(x, y, col)
    def rect(s, x0, y0, x1, y1, col):
        s.a[s.h - 1 - y1:s.h - y0, x0:x1 + 1] = hexc(col)
    def img(s): return Image.fromarray(s.a)

W = 1024
rng = random.Random(21)

def noise1d(n, cell, seed):
    r = random.Random(seed); g = [r.random() for _ in range(n // cell + 3)]
    out = []
    for x in range(n):
        i, f = divmod(x / cell, 1); i = int(i); f = f * f * (3 - 2 * f)
        out.append(g[i] + (g[i + 1] - g[i]) * f)
    return np.array(out)

def canopy(n, seed, size=(3, 7), amp=(2, 5)):
    """Irregular treeline: overlapping round crowns of random size, not a regular pattern."""
    r = random.Random(seed); top = np.zeros(n); x = -8
    while x < n + 8:
        w = r.uniform(*size); h = r.uniform(*amp)
        for xx in range(int(x - w), int(x + w) + 1):
            if 0 <= xx < n:
                d = (xx - x) / w
                if abs(d) < 1: top[xx] = max(top[xx], h * math.sqrt(1 - d * d))
        x += w * r.uniform(0.9, 1.5)
    return top

xs = np.arange(W)
hump = lambda cx, h, w: h * np.clip(1 - ((xs - cx) / w) ** 2, 0, None) ** 0.7

# far hills: back ridge pale, front ridge a bit greener with tree clumps; warm rim from the low sun
far = Layer(W, 112)
back = 20 + 4 * np.sin(xs * 0.011) + np.maximum.reduce([hump(150, 34, 150), hump(430, 26, 130), hump(760, 38, 170), hump(980, 24, 110)])
front = 12 + 3 * np.sin(xs * 0.017 + 2) + np.maximum.reduce([hump(300, 20, 140), hump(620, 18, 130), hump(880, 22, 130)])
far.sil(back, "b8bf9a", "e6d6a0")
far.sil(back - 1 - 3 * noise1d(W, 40, 3), "b0b894")
far.sil(front, "9fae86", "d8cf98")
for _ in range(90):  # tree clumps on the front ridge
    x = rng.randrange(W); y = front[x] - rng.uniform(3, 9)
    far.blob(x, y, rng.uniform(2, 4.5), rng.uniform(1.2, 2.2), "93a47c")

# city: further right so it is in view near the base, hazy, sitting on the front ridge
city = Layer(W, 80)
r = random.Random(8)
base = 22 + 2 * np.sin(xs * 0.02)
x = 545
while x < 680:
    bw, bh = r.randint(5, 11), r.randint(6, 20)
    b = int(base[x])
    city.rect(x, 0, x + bw - 1, b + bh, "8d9b89")
    city.rect(x, b + bh, x + bw - 1, b + bh, "a3ad97")  # lit roof edge
    for wx in range(x + 1, x + bw - 1, 3):
        for wy in range(b + 3, b + bh - 1, 4):
            if r.random() < 0.18: city.rect(wx, wy, wx, wy, "e9cf8e")
    x += bw + r.randint(0, 2)
city.sil(base, "9fae86")

# valley: rolling green hills with fields, irregular treelines
val = Layer(W, 64)
mid = 44 + 4 * np.sin(xs * 0.013 + 1) + 2 * np.sin(xs * 0.037)
val.sil(mid + canopy(W, 5, (2, 5), (1, 2.5)), "86a268", "a3b47a")
val.sil(mid - 6 + 2 * np.sin(xs * 0.05), "7b985f")       # field strip
val.sil(mid - 9 + 2 * np.sin(xs * 0.05 + 1), "84a065")
near = 31 + 3 * np.sin(xs * 0.019 + 4)
val.sil(near + canopy(W, 9, (3, 7), (2, 5.5)), "5a7f45", "6f9152")
val.sil(near - 4 + canopy(W, 11, (2, 5), (1, 3)), "4d723d")
val.sil(14 + 2 * np.sin(xs * 0.03), "3c5c34")

if len(sys.argv) > 1 and sys.argv[1] == "write":
    import aseprite_io as A
    A.write(ROOT / "Assets/Art/Background/mountains.aseprite", [far.img()], tag="mountains")
    A.write(ROOT / "Assets/Art/Background/city.aseprite", [city.img()], tag="city")
    A.write(ROOT / "Assets/Art/Background/valley.aseprite", [val.img()], tag="valley")

# mock of the camera view (20 x 11 units) at camera x, with the same parallax as Parallax.cs
sky = Image.open(ROOT / "Assets/Art/Placeholder/Background/Sky.png").convert("RGBA")
def view(camx, out):
    H = 12 * 16; Wv = 20 * 16; y0 = 41 - 12
    img = Image.new("RGBA", (Wv, H), (0, 0, 0, 255))
    for im, follow, bottom in ((sky, 0.9, 30.5), (far.img(), 0.7, 30.5), (city.img(), 0.5, 30.5), (val.img(), 0.3, 29)):
        left = 32 + (camx - 32) * follow - 32  # layer left edge in world units
        px = int(round((left - (camx - 10)) * 16))
        img.alpha_composite(im, (px, H - int((bottom - y0) * 16) - im.height)) if px > -im.width else None
    g = np.array(img)
    for xx in range(Wv):
        c = 30.25 + 0.2 * math.sin((xx + camx * 16) * 0.02); ty = H - int((c - y0) * 16)
        g[ty:, xx] = (74, 140, 40, 255); g[ty, xx] = (40, 80, 20, 255)
    Image.fromarray(g).resize((Wv * 3, H * 3), Image.NEAREST).save(out)
view(52, HERE / "backdrop_preview_base.png"); view(30, HERE / "backdrop_preview_mid.png")
