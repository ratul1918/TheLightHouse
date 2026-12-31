"""Draws the two needled sprays the shore pines are hung with. Run from the repository root.

Each picture is one limb seen flat: stalk up the middle from the bottom edge, twigs left and right with sky between them.
The colour runs on under the clear parts so far mip levels do not pick up a dark rim.
"""
import math, random, sys
import cv2, numpy as np

SIZE, OVER = 1024, 2
OUT = sys.argv[1] if len(sys.argv) > 1 else "Assets/_Project/Resources/HarrowDress/"

def spray(name, seed, pine):
    n = SIZE * OVER
    rnd = random.Random(seed)
    rgb = np.zeros((n, n, 3), np.uint8); alpha = np.zeros((n, n), np.uint8)
    def line(a, b, w, c):
        p = [tuple(int(round(v * n * 16)) for v in (q[0], 1 - q[1])) for q in (a, b)]
        cv2.line(rgb, p[0], p[1], c, max(1, int(w * n)), cv2.LINE_8, 4)
        cv2.line(alpha, p[0], p[1], 255, max(1, int(w * n)), cv2.LINE_8, 4)
    def needles(p, way, size, shade):
        for _ in range(3 if pine else 2):
            side = rnd.choice((-1, 1)); lean = side * math.radians(rnd.uniform(14, 48) if pine else rnd.uniform(38, 66))
            l = size * rnd.uniform(.65, 1.1); a = way + lean
            g = shade * rnd.uniform(.62, 1.3); warm = rnd.random()
            c = (27 * g, (52 + 5 * warm) * g, (43 + 20 * warm) * g) if pine else (33 * g, 66 * g, (48 + 14 * warm) * g)
            if rnd.random() < .035: c = (26, 50, 74)
            line(p, (p[0] + math.cos(a) * l, p[1] + math.sin(a) * l), .0024 if pine else .0027, tuple(min(255, int(v * 1.25)) for v in c))
    def twig(p, way, length, depth, thick):
        steps = max(6, int(length / .006)); bend = rnd.uniform(-.5, .5) * .012
        q = p
        for i in range(steps):
            t = i / steps
            way += bend + rnd.uniform(-.02, .02)
            r = (q[0] + math.cos(way) * length / steps, q[1] + math.sin(way) * length / steps)
            line(q, r, thick * (1 - .6 * t), (34, 48, 62))
            q = r
            if depth < 2 and i and i % (9 if depth else 7) == 0 and t < .86:
                hand = 1 if (i // 7) % 2 else -1
                twig(q, way + hand * math.radians(rnd.uniform(34, 52)), length * (.42 - .24 * t) * rnd.uniform(.7, 1.15), depth + 1, thick * .55)
            # Pines keep needles near the ends. Firs keep them along the twig.
            if t > (.45 if pine and depth == 1 else .12):
                needles(q, way, (.040 if pine else .021) * (1 - .25 * t), .75 + .5 * t)
        if pine:
            for _ in range(10): needles(q, way, .042, 1.25)
    p = (.5, 0.0); way = math.pi / 2; count = 13 if pine else 17
    for i in range(count):
        t = i / count
        way = math.pi / 2 + .10 * math.sin(i * 1.3 + seed)
        q = (p[0] + math.cos(way) * .85 / count, p[1] + math.sin(way) * .85 / count)
        line(p, q, .011 * (1 - .8 * t), (30, 42, 56))
        for hand in (-1, 1):
            if i == 0 or rnd.random() < .10: continue
            reach = (.44 * min(1, .45 + t * 2.2) * (1 - t) ** .75 + .05) * rnd.uniform(.72, 1.08)
            twig(q, way - hand * math.radians(rnd.uniform(46, 64) - 18 * t), reach, 1, .0052 * (1 - .5 * t))
        if t > .3:
            for k in range(5): needles((p[0] + (q[0] - p[0]) * k / 5, p[1] + (q[1] - p[1]) * k / 5), way, .034 if pine else .02, 1)
        p = q
    twig(p, way, .075, 2, .004)
    a = cv2.resize(alpha, (SIZE, SIZE), interpolation=cv2.INTER_AREA)
    w = cv2.resize((alpha / 255.0).astype(np.float32), (SIZE, SIZE), interpolation=cv2.INTER_AREA)
    c = cv2.resize(rgb.astype(np.float32), (SIZE, SIZE), interpolation=cv2.INTER_AREA)
    # Spread colour outwards.
    blur = np.zeros_like(c); left = np.ones_like(w, bool)
    for k in (1, 5, 17, 65, 257):
        cw = cv2.blur(w, (k, k)); cc = cv2.blur(c, (k, k)); ok = left & (cw > .02)
        blur[ok] = cc[ok] / cw[ok][:, None]; left &= ~ok
    blur[left] = c[w > .5].mean(0)
    cv2.imwrite(OUT + name + ".png", np.dstack([np.clip(blur, 0, 255).astype(np.uint8), a]))
    print(name, "cover %.2f" % (a > 100).mean(), "colour", blur[w > .5].mean(0)[::-1].round())

spray("PineSpray", 5, True)
spray("FirSpray", 8, False)
