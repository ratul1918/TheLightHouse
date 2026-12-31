"""Blood thrown across the lens when Daniel is struck. Writes Resources/HitBlood1..3.png.

Run from the project root: python3 tools/art/hit_blood.py
"""
from pathlib import Path
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, map_coordinates

W, H = 1280, 720
OUT = Path("Assets/_Project/Resources")
yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)


def noise(rng, scale):
    n = gaussian_filter(rng.standard_normal((H, W)).astype(np.float32), scale)
    return n / np.abs(n).max()


def splash(seed):
    rng = np.random.default_rng(seed)
    field = np.zeros((H, W), np.float32)

    def drop(x, y, r, stretch=1.0, angle=0.0, tail=0.0):
        reach = r * (stretch + tail) * 3 + 4
        x0, x1 = int(max(0, x - reach)), int(min(W, x + reach))
        y0, y1 = int(max(0, y - reach)), int(min(H, y + reach))
        if x0 >= x1 or y0 >= y1:
            return
        dx, dy = xx[y0:y1, x0:x1] - x, yy[y0:y1, x0:x1] - y
        u = dx * np.cos(angle) + dy * np.sin(angle)
        v = -dx * np.sin(angle) + dy * np.cos(angle)
        # A thrown drop is round in front and drawn out behind.
        u = np.where(u < 0, u / (stretch + tail), u / stretch)
        field[y0:y1, x0:x1] += np.exp(-(u * u + v * v) / (r * r) * 1.4)

    # The blow lands beyond the right edge; everything flies in from there.
    origins = [(W * 1.02, H * rng.uniform(.28, .5)), (W * .86, H * 1.03), (W * .97, H * -.02)]
    for k, (ox, oy) in enumerate(origins):
        heavy = (1, .7, .55)[k]
        for _ in range(int(34 * heavy)):
            a = rng.uniform(0, 2 * np.pi)
            d = abs(rng.normal(0, 95)) * heavy
            drop(ox + np.cos(a) * d, oy + np.sin(a) * d, rng.uniform(24, 62) * heavy)
        aim = np.arctan2(H * .5 - oy, W * .42 - ox)
        for _ in range(int(210 * heavy)):
            a = aim + rng.normal(0, .55)
            d = 90 + rng.exponential(190)
            r = max(1.6, rng.exponential(7.5) * np.exp(-d / 900))
            drop(ox + np.cos(a) * d, oy + np.sin(a) * d, r, rng.uniform(1, 1.5), a, rng.uniform(0, 2.6))
    for _ in range(46):
        side = rng.random() < .3
        drop(rng.uniform(0, W * .16) if side else rng.uniform(W * .55, W), rng.uniform(0, H), rng.uniform(1.6, 6.5))
    # A few runs down the glass.
    for _ in range(9):
        x, y, r = rng.uniform(W * .74, W * .99), rng.uniform(H * .1, H * .55), rng.uniform(4, 8)
        for step in range(int(rng.uniform(18, 60))):
            x += rng.normal(0, .55)
            y += r * .8
            drop(x, y, r * (1 - step / 90))
        drop(x, y + r, r * 1.35)

    # Ragged liquid edges.
    wx, wy = noise(rng, 7) * 9 + noise(rng, 2.2) * 2, noise(rng, 7) * 9 + noise(rng, 2.2) * 2
    field = map_coordinates(field, [yy + wy, xx + wx], order=1, mode="nearest")
    alpha = np.clip((field - .36) / .085, 0, 1)
    thick = np.clip((field - .36) / 1.5, 0, 1)
    height = gaussian_filter(np.minimum(field, 1.6), 1.6) + noise(rng, 14) * .16
    gy, gx = np.gradient(height)
    light = np.clip((-gx * .55 - gy * .85) * 13, -1, 1)
    glint = np.clip(light - .5, 0, 1) ** 2 * 1.3

    thin, deep = np.array([.62, .022, .018]), np.array([.24, .004, .006])
    colour = thin + (deep - thin) * (thick[..., None] ** .6)
    colour = colour * (1 + light[..., None] * .26) + glint[..., None] * np.array([.75, .42, .38])
    opacity = alpha * (.80 + .17 * thick)
    rgba = np.dstack([np.clip(colour, 0, 1), opacity])
    # Bleed colour under the transparent edge so filtering never shows a dark rim.
    rgba[..., :3] = np.where(opacity[..., None] > .02, rgba[..., :3], thin)
    return Image.fromarray((rgba * 255).astype(np.uint8), "RGBA")


for i, seed in enumerate((11, 29, 47), 1):
    splash(seed).save(OUT / f"HitBlood{i}.png", optimize=True)
