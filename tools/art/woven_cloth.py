#!/usr/bin/env python3
"""Two tileable cloths, drawn thread by thread: the waxed cotton of Daniel's coat and the jute of the sandbags.

Writes <name>_color.jpg, _normal.jpg and _mask.png into Assets/_Project/Art/Textures/Cloth/. Then run the menu
TheLightHouse > Characters > Tailor Daniel's Sleeves, which makes the materials and the sleeve meshes.
"""
import os
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

ROOT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "_Project", "Art", "Textures", "Cloth")
N = 1024


def noise(rng, size, power=1.0):
    """Smooth tileable noise between 0 and 1."""
    field = gaussian_filter(rng.standard_normal((N, N)), size, mode="wrap")
    field = (field - field.min()) / np.ptp(field)
    return field ** power


def weave(rng, threads, twill, slack):
    """Height of a cloth of the given number of threads each way. twill is how many threads one passes over."""
    y, x = np.mgrid[0:N, 0:N] / N
    wander = slack / threads
    u = (x + wander * (noise(rng, 26) - .5)) * threads
    v = (y + wander * (noise(rng, 26) - .5)) * threads
    i, j = np.floor(u).astype(int) % threads, np.floor(v).astype(int) % threads
    fu, fv = u - np.floor(u) - .5, v - np.floor(v) - .5
    over = ((i + j) % (twill + 1)) < twill if twill > 1 else (i + j) % 2 == 0
    thick = .8 + .4 * rng.random(threads)
    warp = np.sqrt(np.clip(1 - (2.1 * fu / thick[i]) ** 2, 0, 1)) * (.7 + .3 * np.cos(np.pi * fv))
    weft = np.sqrt(np.clip(1 - (2.1 * fv / thick[j]) ** 2, 0, 1)) * (.7 + .3 * np.cos(np.pi * fu))
    top = np.where(over, warp, weft)
    under = np.where(over, weft, warp) * .45
    twist = .12 * np.sin(np.where(over, v, u) * np.pi * 6 + np.where(over, u, v) * 5)
    return np.maximum(top * (1 + twist), under), i, j, over


def creases(rng, count, width):
    """Cracked wax: thin lines where smooth noise crosses its middle."""
    total = np.zeros((N, N))
    for _ in range(count):
        field = gaussian_filter(rng.standard_normal((N, N)), rng.uniform(34, 70), mode="wrap")
        field /= field.std()
        total = np.maximum(total, np.exp(-(field / width) ** 2) * noise(rng, 60, 1.4))
    return total


def save(name, height, color, gloss, depth):
    os.makedirs(ROOT, exist_ok=True)
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * depth
    dy = (np.roll(height, 1, 0) - np.roll(height, -1, 0)) * depth
    normal = np.stack([-dx, -dy, np.ones_like(dx)], -1)
    normal /= np.linalg.norm(normal, axis=-1, keepdims=True)
    Image.fromarray(((normal * .5 + .5) * 255).astype("uint8")).save(f"{ROOT}/{name}_normal.jpg", quality=94)
    Image.fromarray((np.clip(color, 0, 1) * 255).astype("uint8")).save(f"{ROOT}/{name}_color.jpg", quality=93)
    shade = np.clip(.45 + .55 * height / height.max(), 0, 1)
    mask = np.stack([np.zeros_like(shade), shade, np.zeros_like(shade), np.clip(gloss, 0, 1)], -1)
    Image.fromarray((mask * 255).astype("uint8"), "RGBA").save(f"{ROOT}/{name}_mask.png")


def waxed(rng):
    cloth, i, _, _ = weave(rng, 128, 2, .9)
    lines = creases(rng, 5, .035)
    stain, rub = noise(rng, 70), noise(rng, 18)
    height = gaussian_filter(cloth, .7, mode="wrap") * .5 + .5 * noise(rng, 9) - .8 * lines
    tone = .82 + .22 * cloth + .18 * (rub - .5) + .05 * rng.standard_normal(128)[i]
    base = np.array([.335, .345, .300])[None, None] * tone[..., None]
    worn = np.clip(lines * 1.1 + np.clip(rub - .62, 0, 1) * 1.1, 0, 1)[..., None]
    base = base * (1 - .5 * worn) + np.array([.50, .47, .39]) * .5 * worn
    salt = np.clip((stain - .64) * 4, 0, 1)[..., None] * .22
    base = base * (1 - salt) + np.array([.56, .56, .52]) * salt
    save("waxed_cotton", height, base, .42 - .22 * worn[..., 0] - .25 * salt[..., 0], 2.1)


def jute(rng):
    cloth, i, j, over = weave(rng, 44, 1, 1.5)
    hair = gaussian_filter(rng.standard_normal((N, N)), (.6, 2.6), mode="wrap") + gaussian_filter(rng.standard_normal((N, N)), (2.6, .6), mode="wrap")
    hair /= np.abs(hair).max()
    height = gaussian_filter(cloth, 1.1, mode="wrap") + .22 * hair
    dye = np.where(over, rng.normal(0, .07, 44)[i], rng.normal(0, .07, 44)[j])
    tone = .34 + .72 * np.clip(cloth, 0, 1) + dye + .25 * hair
    base = np.array([.66, .545, .375])[None, None] * tone[..., None]
    mud = np.clip((noise(rng, 64) - .5) * 2.6, 0, 1)[..., None] * .5
    base = base * (1 - mud) + np.array([.23, .18, .13]) * mud
    save("sack_jute", height, base, .16 + .12 * mud[..., 0], 3.2)


if __name__ == "__main__":
    waxed(np.random.default_rng(1911))
    jute(np.random.default_rng(1912))
