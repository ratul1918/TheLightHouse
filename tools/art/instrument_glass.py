"""Paint the worn glass that lies over every mini-game: rust at the rim, scratches, salt and old water.

Run from the project root. Writes one texture and nothing else.
"""
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

W, H = 1200, 500
OUT = Path("Assets/_Project/Resources/Interface/InstrumentGlass.png")
rng = np.random.default_rng(1746)


def cloud(scale):
    n = ndimage.gaussian_filter(rng.standard_normal((H, W)), scale, mode="wrap")
    return (n - n.min()) / (n.max() - n.min())


y, x = np.mgrid[0:H, 0:W].astype(float)
edge = np.minimum(np.minimum(x, W - 1 - x), np.minimum(y, H - 1 - y))
corner = np.minimum(np.hypot(np.minimum(x, W - x), y), np.hypot(np.minimum(x, W - x), H - y))
rough = .55 * cloud(22) + .3 * cloud(7) + .15 * cloud(2)

colour = np.zeros((H, W, 3))
alpha = np.zeros((H, W))


def lay(rgb, a):
    global colour, alpha
    a = np.clip(a, 0, 1)
    total = a + alpha * (1 - a)
    keep = np.maximum(total, 1e-6)[..., None]
    colour = (np.asarray(rgb) * a[..., None] + colour * (alpha * (1 - a))[..., None]) / keep
    alpha = total


# Soot gathered along the rim, heaviest in the corners.
lay((.02, .025, .025), .62 * np.exp(-edge / 26) + .4 * np.exp(-corner / 90))
# Rust eating in from the frame, broken up so no edge is straight.
bite = np.clip((rough - .46) * 5 + 1.3 * np.exp(-edge / 15) - .55 + .5 * np.exp(-corner / 70), 0, 1) * np.exp(-edge / 34)
lay((.34, .15, .06), .85 * bite)
lay((.55, .27, .10), .7 * np.clip(bite - .5 - .4 * cloud(1.5), 0, 1))
# Rust runs below the top frame.
for _ in range(17):
    px, length, width = rng.uniform(30, W - 30), rng.uniform(40, 170), rng.uniform(1.2, 4)
    path = px + 4 * np.sin(y / 31 + px)
    lay((.36, .17, .07), .34 * np.exp(-((x - path) / width) ** 2) * np.clip(1 - y / length, 0, 1) * (.4 + rough))
# Dried salt rings.
for _ in range(13):
    cx, cy, r = rng.uniform(0, W), rng.uniform(0, H), rng.uniform(14, 58)
    d = np.hypot(x - cx, (y - cy) * rng.uniform(.9, 1.15)) + 7 * (rough - .5)
    lay((.80, .86, .82), .022 * np.exp(-((d - r) / 1.7) ** 2) + .006 * (d < r))
# Fine scratches, most of them with the same careless wipe of a sleeve.
for i in range(70):
    a = rng.normal(.35, .16) if i < 50 else rng.uniform(0, np.pi)
    cx, cy, half = rng.uniform(0, W), rng.uniform(0, H), rng.uniform(16, 120)
    along = (x - cx) * np.cos(a) + (y - cy) * np.sin(a)
    across = -(x - cx) * np.sin(a) + (y - cy) * np.cos(a) + 1.5 * np.sin(along / 60)
    lay((.92, .95, .9), rng.uniform(.02, .08) * np.exp(-(across / .7) ** 2) * (np.abs(along) < half))
# A film of dust.
lay((.72, .76, .68), .035 * np.clip(cloud(3) * 1.8 - .7, 0, 1))

image = np.dstack([colour, alpha])
Image.fromarray((np.clip(image, 0, 1) * 255).astype(np.uint8), "RGBA").save(OUT, optimize=True)
print(OUT, OUT.stat().st_size)
