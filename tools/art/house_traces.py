"""Paints the marks the dead leave: hands, nails, dragged weight and damp. One transparent sheet, four cells."""
import numpy as np, subprocess, sys
from pathlib import Path
from scipy.ndimage import gaussian_filter as blur, zoom

N = 512
rng = np.random.default_rng(1911)
yy, xx = np.mgrid[0:N, 0:N] / N  # y runs down

def noise(scale, seed=None):
    r = np.random.default_rng(seed) if seed else rng
    n = max(2, int(N / scale)) + 2
    return zoom(r.random((n, n)), N / (n - 1), order=3)[:N, :N].clip(0, 1)

def capsule(a, b, ra, rb):
    a, b = np.array(a), np.array(b)
    d = b - a
    t = (((xx - a[0]) * d[0] + (yy - a[1]) * d[1]) / (d @ d)).clip(0, 1)
    return np.hypot(xx - a[0] - t * d[0], yy - a[1] - t * d[1]) - (ra + (rb - ra) * t)

def hand(cx, cy, s, flip):
    f = -1 if flip else 1
    P = lambda x, y: (cx + f * x * s, cy + y * s)
    d = capsule(P(-.03, .02), P(.03, .10), .085 * s, .075 * s)
    for x0, x1, top, r in ((-.085, -.13, -.20, .021), (-.035, -.05, -.27, .023), (.018, .03, -.26, .022), (.068, .115, -.18, .018)):
        # The joints leave gaps, as a pressed hand does.
        d = np.minimum(d, capsule(P(x0, -.045), P((x0 + x1) / 2, (top - .045) / 2), r * s, r * s))
        d = np.minimum(d, capsule(P((x0 + x1) / 2 * 1.02, (top - .045) / 2 - .02), P(x1, top), r * s, r * .8 * s))
    d = np.minimum(d, capsule(P(-.09, .08), P(-.20, -.03), .027 * s, .02 * s))
    return d

def cell_hands():
    a = np.zeros((N, N))
    for cx, cy, s, flip, slide in ((.31, .30, .92, False, .34), (.70, .37, .86, True, .22)):
        d = hand(cx, cy, s, flip)
        press = (1 / (1 + np.exp(d * 420))) * (.55 + .45 * noise(26))
        press *= (.3 + .9 * (noise(7) > .34))
        smear = np.zeros_like(a)
        for k in range(int(slide * N)):
            fade = (1 - k / (slide * N)) ** 1.6
            smear[k:] = np.maximum(smear[k:], press[:N - k] * fade)
        a = np.maximum(a, np.maximum(press, smear * (.25 + .5 * noise(9)[:1].repeat(N, 0))))
    return (blur(a, .8) * 1.25).clip(0, .96), (.038, .012, .009)

def cell_nails():
    a = np.zeros((N, N))
    for x0, lean, top, foot in ((.20, .05, .08, .80), (.31, .06, .04, .93), (.42, .055, .05, .90), (.53, .07, .10, .74), (.74, .04, .30, .97), (.83, .045, .27, .86)):
        t = ((yy - top) / (foot - top)).clip(0, 1)
        line = x0 + lean * t + .012 * np.sin(t * 9 + x0 * 40) + .006 * (noise(18)[:, :1] - .5)
        width = .0085 * np.sin(np.pi * t.clip(.02, 1)) ** .45 * (.7 + .6 * noise(12)[:, :1])
        a = np.maximum(a, ((yy > top) & (yy < foot)) * (1 / (1 + np.exp((np.abs(xx - line) - width) * 900))))
    return blur(a, .7) * .92, (.022, .018, .015)

def cell_drag():
    # Two heels and a body between them, tiling along its length.
    wob = .02 * np.sin(yy * 2 * np.pi) + .012 * np.sin(yy * 4 * np.pi + 1)
    x = xx - .5 - wob
    body = np.exp(-(x / .20) ** 4) * .52
    heels = sum(np.exp(-((x - s) / .028) ** 2) for s in (-.13, .14))
    grit = noise(5)
    tile = .5 - .5 * np.cos(2 * np.pi * yy)
    grit = grit * tile + np.roll(grit, N // 2, 0) * (1 - tile)
    broad = noise(60)
    broad = broad * tile + np.roll(broad, N // 2, 0) * (1 - tile)
    return (body * (.35 + .9 * broad) + heels * .6).clip(0, .9) * (.45 + .75 * grit) , (.045, .034, .028)

def cell_damp():
    a = np.zeros((N, N))
    for _ in range(46):
        x0, w = rng.uniform(.08, .92), rng.uniform(.004, .024)
        foot = rng.uniform(.3, .97) * (1 - .5 * abs(x0 - .5))
        line = x0 + .008 * np.sin(yy * rng.uniform(5, 14) + x0 * 50)
        a += rng.uniform(.2, .5) * np.exp(-((xx - line) / w) ** 2) * (1 - (yy / foot).clip(0, 1) ** 3)
    a += .85 * np.exp(-(yy / .13) ** 2) * (.5 + .7 * noise(40))
    edge = np.clip(np.minimum(xx, 1 - xx) / .16, 0, 1)
    return (a.clip(0, 1) * edge * edge * (3 - 2 * edge) * np.clip(yy / .06, 0, 1) * (.6 + .5 * noise(11))).clip(0, .86), (.028, .032, .026)

rows = []
for pair in ((cell_hands, cell_nails), (cell_drag, cell_damp)):
    tiles = []
    for make in pair:
        a, colour = make()
        rgb = np.ones((N, N, 3)) * colour * (.75 + .5 * noise(14))[..., None]
        tiles.append(np.dstack([rgb ** (1 / 2.2), a.clip(0, 1)]))
    rows.append(np.hstack(tiles))
sheet = (np.vstack(rows).clip(0, 1) * 255).astype(np.uint8)
out = Path(__file__).resolve().parents[2] / "Assets/_Project/Resources/HarrowDress/HouseTraces.png"
subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgba", "-s", f"{2*N}x{2*N}", "-i", "-", str(out)], input=sheet.tobytes(), check=True)

# A torn fishing net, cut out by its alpha.
M = 256
v, u = np.mgrid[0:M, 0:M] / M
k = 8
d1 = np.abs(((u + v) * k) % 1 - .5); d2 = np.abs(((u - v) * k) % 1 - .5)
cord = np.maximum(d1, d2)
net = ((cord > .425) * 1.0)
tone = .55 + .45 * np.random.default_rng(3).random((M, M))
rgba = np.dstack([np.ones((M, M, 3)) * (.20, .185, .145) * tone[..., None], net])
subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgba", "-s", f"{M}x{M}", "-i", "-", str(out.with_name("TornNet.png"))],
               input=((rgba ** (1, 1, 1, 1)) * 255).astype(np.uint8).tobytes(), check=True)

# A torn bank of mist. The cards had no picture at all and showed their corners.
K = 256
gy, gx = np.mgrid[-1:1:K * 1j, -1:1:K * 1j]
fall = np.clip(1 - np.hypot(gx, gy), 0, 1) ** 1.3
g = np.random.default_rng(12)
cloud = sum(zoom(g.random((n + 2, n + 2)), K / (n + 1), order=3)[:K, :K] * w for n, w in ((4, .5), (9, .3), (19, .2)))
cloud = np.clip((cloud - .28) / .5, 0, 1)
puff = np.clip(fall * (.35 + 1.05 * cloud), 0, 1)
rgba = np.dstack([np.ones((K, K, 3)), puff])
subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgba", "-s", f"{K}x{K}", "-i", "-", str(out.with_name("MistPuff.png"))],
               input=(rgba * 255).astype(np.uint8).tobytes(), check=True)
