"""Writes the keepers' loose pages: one sheet, four across and two down, each page in the hand of the person who left it."""
import re, sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from scipy.ndimage import gaussian_filter as blur, zoom

ROOT = Path(__file__).resolve().parents[2]
W, H = 512, 704
FONT = str(ROOT / "Assets/_Project/Fonts/CormorantGaramond-Italic.ttf")
PAGES = ROOT / "Assets/_Project/LogbookPages"
# The order is read by StoryPaper.Order. Add to the end only.
ORDER = ["marguerite-wreck", "lighthouse-leash", "wrecker-tally", "crane-observation", "keeper-selection", "crane-final-entry", "the-caller", "scrap"]

def body(ident):
    for f in PAGES.glob("*.asset"):
        text = f.read_text()
        if re.search(rf"^  id: {ident}$", text, re.M):
            raw = re.search(r"^  body: (.*?)\n  \w+:", text, re.M | re.S).group(1)
            raw = re.sub(r"\n\s+", " ", raw).strip("'\"").replace("''", "'").replace("\\u2014", " - ")
            return re.sub(r"\\\s*|\\n", " ", raw)
    return "Wind the clock. Trim the wick. Count the steps, and count them again coming down."

def noise(rng, cells):
    g = rng.random((cells + 2, cells + 2))
    return zoom(g, (H / (cells + 1), W / (cells + 1)), order=3)[:H, :W].clip(0, 1)

def page(k, ident):
    rng = np.random.default_rng(1911 + k)
    fibre = blur(rng.random((H, W)), (.6, 2.2))
    fibre = (fibre - fibre.mean()) / fibre.std()
    paper = np.array([.66, .565, .40]) * (1 + .018 * fibre[..., None] + .16 * (noise(rng, 5) - .5)[..., None])
    yy, xx = np.mgrid[0:H, 0:W]
    edge = np.minimum.reduce([xx, W - 1 - xx, yy, H - 1 - yy]) + 16 * (noise(rng, 14) - .5)
    paper *= (.62 + .38 * (edge / 46).clip(0, 1) ** .6)[..., None]
    # A tide mark where the sea got in, and the folds it was carried by.
    d = np.hypot((xx - W * rng.uniform(.1, .9)) / 1.2, yy - H * rng.uniform(.75, 1.05)) + 40 * noise(rng, 7)
    r = rng.uniform(150, 230)
    paper *= (1 - .13 * (d < r) - .24 * np.exp(-((d - r) / 5) ** 2))[..., None]
    for at, axis in ((H * .5, yy), (W * .5, xx)):
        paper *= (1 - .20 * np.exp(-((axis - at) / 1.6) ** 2) + .07 * np.exp(-((axis - at - 4) / 2.5) ** 2))[..., None]

    ink = Image.new("L", (W * 2, H * 2), 0)
    font, x, y = ImageFont.truetype(FONT, 62), 84, 108
    words = body(ident).split()
    if ident == "wrecker-tally":
        draw = ImageDraw.Draw(ink)
        for row in range(6):
            for n in range(int(rng.integers(4, 13))):
                gx = 100 + n * 30 + (n // 5) * 22
                if n % 5 == 4: draw.line([(gx - 126, 610 + row * 96), (gx - 6, 560 + row * 96)], fill=225, width=6)
                else: draw.line([(gx, 552 + row * 96), (gx + rng.integers(-5, 6), 622 + row * 96)], fill=225, width=6)
    for word in words:
        cell = Image.new("L", (900, 130), 0)
        ImageDraw.Draw(cell).text((14, 14), word, font=font, fill=int(rng.integers(195, 250)), stroke_width=1, stroke_fill=150)
        width = int(font.getlength(word)) + 24
        if x + width > W * 2 - 70: x, y = 84 + int(rng.integers(-8, 14)), y + 82
        if y > H * 2 - 160 or ident == "wrecker-tally" and y > 480: break
        cell = cell.rotate(rng.normal(.8, .9), resample=Image.BICUBIC)
        ink.paste(255, (x, y + int(rng.integers(-5, 6))), cell)
        x += width
    if ident == "the-caller":
        # He crossed the same two lines until the nib went through.
        draw = ImageDraw.Draw(ink)
        for n in range(3): draw.line([(90, y + 150 + n * 13), (W * 2 - 100, y + 138 + n * 17)], fill=230, width=5)
    a = np.asarray(ink.resize((W, H), Image.LANCZOS), float) / 255
    a = (a * (.74 + .5 * noise(rng, 22))).clip(0, 1)
    a = np.maximum(a, blur(a, 2.2) * .35 * (d < r))
    return (paper * (1 - a[..., None]) + np.array([.055, .05, .07]) * a[..., None]).clip(0, 1)

cells = [page(k, ident) for k, ident in enumerate(ORDER)]
sheet = np.vstack([np.hstack(cells[:4]), np.hstack(cells[4:])])
out = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "Assets/_Project/Resources/HarrowDress/KeeperPages.png"
Image.fromarray((sheet ** .92 * 255).astype(np.uint8)).save(out)
