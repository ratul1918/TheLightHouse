"""Run from the project root with Python, NumPy and Pillow.

python3 tools/environment-pbr/pack.py /path/to/cache [--fetch]
The optional fetch populates missing original 1K maps outside the game tree.
"""
from pathlib import Path
import csv
import hashlib
import shutil
import subprocess
import sys

import numpy as np
from PIL import Image

cache = Path(sys.argv[1])
art = Path("Assets/_Project/Art")
library = art / "Environment/Textures"
manifest = Path("docs/reference-previews/environment-pbr-final/sources.csv")
sets = {}
with manifest.open() as stream:
    for row in csv.DictReader(stream):
        sets.setdefault(row["role"], {})[row["channel"]] = row


def source(key):
    row = files[key]
    path = Path(row["sourceLocation"])
    if path.parent == Path("."):
        path = cache / path
        if "--fetch" in sys.argv and not path.exists():
            cache.mkdir(parents=True, exist_ok=True)
            subprocess.run(["curl", "-fsSL", "--retry", "2", "-o", str(path), row["fileURL"]], check=True)
    if hashlib.md5(path.read_bytes()).hexdigest() != row["sourceMD5"]:
        raise ValueError(f"Source digest mismatch for {path}")
    return path


def channels(key):
    return np.asarray(Image.open(source(key)).convert("RGB"), dtype=np.float32)


def spray():
    # Each triangular crown face uses (0,0), (0,1), (1,0). Fan real twig samples
    # from the common apex, keeping the stem dense where neighbouring faces meet.
    diffuse, normal, arm, alpha = [channels("twig_" + t) for t in ("diff", "nor_gl", "arm", "alpha")]
    y, x = np.mgrid[0:512, 0:512]
    v = 1 - y / 511
    u = x / 511
    best = np.zeros_like(u)
    base = np.zeros((512, 512, 4), dtype=np.uint8)
    bump = np.zeros((512, 512, 3), dtype=np.uint8)
    mask = np.zeros_like(base)
    for j in range(4):
        dx = (v - (1 - u) * (j / 3)) * 3.35
        dy = u * (1.02 + .05 * (j % 3)) - (.025 + .046 * (j % 2))
        a = np.clip((124 + dx * 92).astype(int), 8, 214)
        b = np.clip((48 + dy * 394).astype(int), 45, 438)
        weight = alpha[b, a, 0] * np.clip(2.1 - 2.1 * abs(dx), 0, 1) * np.clip((dy + .055) * 12, 0, 1)
        use = weight > best
        best = np.maximum(best, weight)
        base[use, :3] = diffuse[b, a][use]
        n = normal[b, a][use]
        bump[use] = np.stack((255-n[:, 1], n[:, 0], n[:, 2]), axis=1)
        mask[use, 1] = arm[b, a, 0][use]
        mask[use, 3] = 255 - arm[b, a, 1][use]
    base[:, :, 3] = best
    bump[best < 15] = [128, 128, 255]
    for data, label in [(base,"Base"), (bump,"Normal"), (mask,"Mask")]:
        Image.fromarray(data).save(f"{out}_{label}.png")


for role, files in sets.items():
    out = library / role
    out.parent.mkdir(parents=True, exist_ok=True)
    name = out.name
    if name == "Spray":
        spray()
        continue
    for key, label in [("Diffuse","Base"), ("nor_gl","Normal")]:
        path = source(key)
        if not path.is_relative_to(art):
            shutil.copyfile(path, f"{out}_{label}.jpg")
    if "AO" in files:
        ao, rough = channels("AO")[:,:,0], channels("Rough")[:,:,0]
    else:
        arm = channels("arm")
        ao, rough = arm[:,:,0], arm[:,:,1]
        if name == "Trail":  # The 1K ARM file has an empty green channel.
            rough = channels("Rough")[:,:,0]
    if rough.std() < 1:
        raise ValueError(f"Empty roughness for {role}")
    mask = np.zeros((*ao.shape, 4), dtype=np.uint8)
    if name in ("Iron", "Sheet"):
        # Exclude red/brown oxide and dark deposits from exposed neutral metal.
        rgb = channels("Diffuse")
        bare = np.clip((32 - np.ptp(rgb, axis=2)) / 24, 0, 1)
        mask[:,:,0] = 215 * bare * np.clip((rgb.min(axis=2) - 70) / 80, 0, 1)
    mask[:,:,1] = ao
    mask[:,:,3] = 255 - rough
    # Average channels independently. Alpha encodes smoothness, not opacity.
    packed = Image.merge("RGBA", [Image.fromarray(c).resize((512,512), Image.Resampling.BOX)
                                  for c in mask.transpose(2,0,1)])
    packed.save(f"{out}_Mask.png")
