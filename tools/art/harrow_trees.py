"""Trees of Harrow Rock.

Paints full boughs for the pine and fir cards out of the single photographed twigs, paints the banyan's leaf spray,
and grows the keeper's banyan itself: fused stems, buttress roots, limbs, hanging roots and leaf cards.
Run from the project root, then use TheLightHouse > Environment > Rebuild Keeper Banyan.
"""
import math, struct
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import distance_transform_edt, map_coordinates, gaussian_filter
from skimage.measure import marching_cubes

SOURCE = 'Assets/_Project/Art/External/Harrow/'
OUT = 'Assets/_Project/Art/Environment/Textures/Vegetation/'
rng = np.random.default_rng(1857)


def bleed(im):
    """Fill the empty pixels with the nearest painted colour, so no pale fringe appears as the card shrinks."""
    a = np.array(im)
    index = distance_transform_edt(a[..., 3] < 60, return_distances=False, return_indices=True)
    a[..., :3] = a[index[0], index[1], :3]
    return Image.fromarray(a)


def bough(source, crop, name, tone):
    twig = Image.open(SOURCE + source).convert('RGBA')
    twig = twig.crop([int(crop[i] * twig.size[i % 2]) for i in range(4)])
    W, H = 1024, 1024
    im = Image.new('RGBA', (W, H))
    d = ImageDraw.Draw(im)
    spine = [(W * .5 + 26 * math.sin(t * 3.1), H * (1 - .93 * t)) for t in np.linspace(0, 1, 40)]
    for i in range(39):
        d.line([spine[i], spine[i + 1]], fill=(52, 42, 33, 255), width=int(15 * (1 - i / 44)))

    def put(x, y, angle, length):
        s = length / twig.size[1]
        t = twig.resize((max(2, int(twig.size[0] * s)), int(length)), Image.LANCZOS)
        shade = rng.uniform(.62, 1.05)
        t = Image.merge('RGBA', [c.point(lambda v, k=k: int(min(255, v * shade * k))) for c, k in zip(t.split()[:3], tone)] + [t.split()[3]])
        # turn about the foot of the twig
        side = int(length * 2.2)
        sheet = Image.new('RGBA', (side, side))
        sheet.paste(t, (side // 2 - t.size[0] // 2, side // 2 - t.size[1]))
        sheet = sheet.rotate(angle, Image.BICUBIC)
        canvas = Image.new('RGBA', (W, H))
        canvas.paste(sheet, (int(x - side / 2), int(y - side / 2)))
        return canvas

    for k in range(19):
        t = .10 + .88 * k / 19
        x, y = spine[int(t * 39)]
        for side in (-1, 1):
            if rng.random() < .16:
                continue
            # Side shoots, each carrying its own small twigs.
            reach = (1 - t) ** .75 * W * .43 * rng.uniform(.75, 1.05) + 26
            angle = side * rng.uniform(48, 66)
            way = (math.sin(math.radians(angle)), -math.cos(math.radians(angle)))
            steps = max(1, int(reach / 52))
            d = ImageDraw.Draw(im)
            d.line([(x, y), (x + way[0] * reach * .9, y + way[1] * reach * .9)], fill=(56, 45, 34, 255), width=4)
            for s in range(steps):
                px, py = x + way[0] * reach * s / steps, y + way[1] * reach * s / steps
                for turn in ((-30, 0, 30) if s == steps - 1 else (-34, 34)):
                    im.alpha_composite(put(px, py, -(angle + turn + rng.uniform(-9, 9)), rng.uniform(84, 128)))
    im.alpha_composite(put(*spine[-3], 0, 110))
    bleed(im).save(OUT + name)


def leaves():
    S = 2048
    im = Image.new('RGBA', (S, S))

    def leaf(x, y, angle, size):
        n = 26
        t = np.linspace(0, 1, n)
        half = size * .27 * np.sin(np.pi * t ** .8) ** .85
        a = math.radians(angle)
        u, v = np.array([math.sin(a), -math.cos(a)]), np.array([math.cos(a), math.sin(a)])
        mid = np.array([x, y]) + np.outer(t * size, u) + np.outer(np.sin(t * 2) * size * .05, v)
        left, right = mid + v * half[:, None], mid - v * half[:, None]
        dry = rng.random()
        base = np.array([64, 78, 40]) * rng.uniform(.6, 1.12) if dry < .72 else np.array([112, 84, 46]) * rng.uniform(.6, 1.05)
        d = ImageDraw.Draw(im)
        d.polygon([tuple(p) for p in np.vstack([left, mid[::-1]])], fill=(*map(int, base * 1.12), 255))
        d.polygon([tuple(p) for p in np.vstack([right, mid[::-1]])], fill=(*map(int, base * .82), 255))
        d.line([tuple(p) for p in mid], fill=(*map(int, base * 1.5), 255), width=4)
        for i in range(4, n - 4, 3):
            for edge in (left, right):
                d.line([tuple(mid[i]), tuple(mid[i] + (edge[min(n - 1, i + 3)] - mid[i]) * .85)], fill=(*map(int, base * 1.25), 255), width=2)

    for branch in range(9):
        a = -52 + branch * 13 + rng.uniform(-6, 6)
        p = np.array([S / 2, S * .985])
        length = S * rng.uniform(.62, .9) * (1 - .0032 * abs(a))
        for s in range(16):
            a += rng.uniform(-5, 5) - a * .012
            q = p + length / 16 * np.array([math.sin(math.radians(a)), -math.cos(math.radians(a))])
            ImageDraw.Draw(im).line([tuple(p), tuple(q)], fill=(58, 48, 38, 255), width=int(13 - s * .6))
            p = q
            if s > 3:
                for side in (-1, 1):
                    if rng.random() < .86:
                        leaf(*p, a + side * rng.uniform(32, 74), rng.uniform(120, 205))
        leaf(*p, a, 190)
    bleed(im.resize((1024, 1024), Image.LANCZOS)).save(OUT + 'BanyanSpray.png')


# ---------------------------------------------------------------- the banyan

def unit(v):
    return v / (np.linalg.norm(v) + 1e-9)


def walk(start, way, length, r0, r1, steps, wander, pull=np.zeros(3)):
    p, d = np.array(start, float), unit(np.array(way, float))
    line = [(p.copy(), r0)]
    for i in range(steps):
        d = unit(d + rng.normal(0, wander, 3) + pull)
        p = p + d * length / steps
        line.append((p.copy(), r0 + (r1 - r0) * (i + 1) / steps))
    return line


def skeleton():
    thick, thin, tips = [], [], []
    # Many stems that grew down as roots and closed on each other.
    for k in range(13):
        a = k * 2.399
        r = .35 + 1.15 * math.sqrt(k / 13)
        top = 5.2 + rng.uniform(-.6, 1.1)
        line = []
        for t in np.linspace(0, 1, 12):
            turn = a + .8 * t + .25 * math.sin(4 * t + k)
            q = r * (1.18 - .42 * math.sin(t * 2.6))
            line.append((np.array([q * math.cos(turn), -.5 + (top + .5) * t, q * math.sin(turn)]), (.52 - .14 * t) * rng.uniform(.82, 1.12)))
        thick.append(line)
    # Buttress roots.
    for k in range(17):
        a = k * 2 * math.pi / 17 + rng.uniform(-.13, .13)
        far = rng.uniform(3.0, 5.0)
        line = []
        bend, phase = rng.uniform(-.5, .5), rng.uniform(0, 6)
        for t in np.linspace(0, 1, 14):
            q = 1.1 + (far - 1.1) * t
            turn = a + bend * t * t + .07 * math.sin(7 * t + phase)
            y = 1.75 * (1 - t) ** 2.3 - .17 * t + .05 * math.sin(9 * t + phase)
            line.append((np.array([q * math.cos(turn), y, q * math.sin(turn)]), .33 * (1 - t) ** .8 + .075))
        thick.append(line)
    # Limbs, then branches, then twigs that carry the leaves.
    for k in range(12):
        a = k * 2.399 + .4
        rise = rng.uniform(.32, 1.15)
        start = np.array([1.0 * math.cos(a), rng.uniform(3.9, 6.0), 1.0 * math.sin(a)])
        limb = walk(start, (math.cos(a), rise, math.sin(a)), rng.uniform(6.2, 8.6), rng.uniform(.36, .48), .13, 12, .16, np.array([0, .035, 0]))
        thick.append(limb)
        for i in range(3, 13, 2):
            p, r = limb[i]
            way = unit(limb[i][0] - limb[i - 1][0])
            side = unit(np.cross(way, (0, 1, 0))) * (1 if i // 2 % 2 else -1)
            branch = walk(p, way * .5 + side * .9 + np.array([0, .45, 0]), rng.uniform(2.0, 3.5), r * .55, .05, 8, .22, np.array([0, .05, 0]))
            (thick if r * .55 > .12 else thin).append(branch)
            for j in (3, 5, 7, 8):
                q, s = branch[j]
                w = unit(branch[j][0] - branch[j - 1][0])
                twig = walk(q, w * .6 + rng.normal(0, .6, 3) + np.array([0, .3, 0]), rng.uniform(.7, 1.4), max(.028, s * .5), .012, 5, .3)
                thin.append(twig)
                tips += [(twig[3][0], unit(twig[3][0] - twig[1][0])), (twig[5][0], unit(twig[5][0] - twig[3][0]))]
        # Hanging roots. Over the paths they stop above a man's head.
        for i in range(3, 11):
            if rng.random() < .62:
                p, r = limb[i]
                p = p + np.array([rng.uniform(-.1, .1), -r * .5, rng.uniform(-.1, .1)])
                out = math.hypot(p[0], p[2])
                floor = -.3 if out < 3.4 else rng.uniform(2.5, max(2.7, p[1] - .8))
                size = rng.uniform(.045, .13) if out < 3.4 else rng.uniform(.018, .045)
                root = walk(p, (0, -1, 0), max(.3, p[1] - floor), size, size * (1.2 if out < 3.4 else .25), 10, .035, np.array([0, -.12, 0]))
                thin.append(root)
                if out >= 3.4:
                    for _ in range(3):
                        e = root[rng.integers(5, 10)][0]
                        thin.append(walk(e, (rng.normal(0, .3), -1, rng.normal(0, .3)), rng.uniform(.3, .8), .011, .004, 4, .15))
    return thick, thin, tips


def wood(lines, step):
    low, high = np.array([-10.5, -.9, -10.5]), np.array([10.5, 15.5, 10.5])
    size = np.ceil((high - low) / step).astype(int)
    field = np.zeros(size, np.float32)
    sharp = 9.0
    for line in lines:
        for (a, ra), (b, rb) in zip(line, line[1:]):
            pad = max(ra, rb) + .55
            i0 = np.maximum(0, np.floor((np.minimum(a, b) - pad - low) / step).astype(int))
            i1 = np.minimum(size, np.ceil((np.maximum(a, b) + pad - low) / step).astype(int))
            if (i1 <= i0).any():
                continue
            g = np.stack(np.meshgrid(*[np.arange(i0[k], i1[k]) * step + low[k] for k in range(3)], indexing='ij'), -1)
            ab = b - a
            t = np.clip(((g - a) @ ab) / (ab @ ab), 0, 1)
            d = np.linalg.norm(g - a - t[..., None] * ab, axis=-1) - (ra + (rb - ra) * t)
            block = field[i0[0]:i1[0], i0[1]:i1[1], i0[2]:i1[2]]
            np.maximum(block, 0, out=block)
            block += np.exp(-sharp * np.clip(d, -1.2, 4)).astype(np.float32) * (d < .55)
    level = np.log(np.maximum(field, 1e-6)) / sharp
    p, f, n, _ = marching_cubes(level, 0, spacing=(step,) * 3, allow_degenerate=False)
    p += low
    # Cords and hollows that run with the grain.
    noise = gaussian_filter(rng.normal(size=(64, 64, 64)), (1.2,) * 3, mode='wrap')
    noise /= np.abs(noise).max()
    look = lambda q: map_coordinates(noise, (q.T % 64), order=1, mode='wrap')
    p += n * (.085 * look(p * np.array([5.2, .9, 5.2])) + .05 * look(p * np.array([10, 2.4, 10]) + 9))[:, None] * -1
    return p.astype(np.float32), f.astype(np.int32)


def tubes(lines, sides, least=0):
    P, F = [], []
    count = 0
    for line in lines:
        if line[0][1] < least:
            continue
        for i, (p, r) in enumerate(line):
            d = unit(line[min(i + 1, len(line) - 1)][0] - line[max(i - 1, 0)][0])
            u = unit(np.cross(d, (.31, .2, .93)))
            v = np.cross(d, u)
            for s in range(sides):
                a = 2 * math.pi * s / sides
                P.append(p + r * (math.cos(a) * u + math.sin(a) * v))
                if i:
                    q, e = count + i * sides + s, count + i * sides + (s + 1) % sides
                    F += [(q - sides, q, e), (q - sides, e, e - sides)]
        count += len(line) * sides
    return np.array(P, np.float32), np.array(F, np.int32)


def cards(tips, every):
    P, N, U, F = [], [], [], []
    heart = np.array([0, 7.2, 0])
    for k, (p, way) in enumerate(tips[::every]):
        # The seaward side has lost most of its leaves.
        if rng.random() < .30 + .38 * float(np.clip(p[0] / 8, 0, 1)):
            continue
        size = rng.uniform(.8, 1.45) * (1.5 if every > 1 else 1)
        for blade in range(2):
            up = unit(way + rng.normal(0, .45, 3))
            side = unit(np.cross(up, rng.normal(0, 1, 3)))
            base = p - up * size * .18
            n = unit(unit(p - heart) + np.array([0, .35, 0]))
            b = len(P)
            for x, y in ((-.5, 0), (.5, 0), (-.5, 1), (.5, 1)):
                P.append(base + side * x * size + up * y * size + np.cross(side, up) * (.16 * size * (y - .5) ** 2))
                N.append(n)
                U.append((x + .5, y))
            F += [(b, b + 2, b + 1), (b + 1, b + 2, b + 3)]
    return np.array(P, np.float32), np.array(N, np.float32), np.array(U, np.float32), np.array(F, np.int32)


def write(path, solid, leafy):
    with open(path, 'wb') as f:
        f.write(struct.pack('<4i', len(solid[0]), len(solid[1]), len(leafy[0]), len(leafy[3])))
        for block in (*solid, *leafy):
            f.write(block.tobytes())


def join(a, b):
    return np.vstack([a[0], b[0]]), np.vstack([a[1], b[1] + len(a[0])])


if __name__ == '__main__':
    import os
    os.makedirs('Temp/HarrowTrees', exist_ok=True)
    bough('fir_tree_01_color.png', (0, 0, 1, .92), 'FirBough.png', (1, 1, 1))
    bough('pine_tree_01_color.png', (0, .06, 1, .74), 'PineBough.png', (.95, 1, .9))
    leaves()
    thick, thin, tips = skeleton()
    for name, step, sides, least, every in (('Banyan', .10, 6, 0, 1), ('Distant', .24, 3, .03, 3)):
        body = wood(thick, step)
        full = join(body, tubes(thin, sides, least))
        leaf = cards(tips, every)
        write(f'Temp/HarrowTrees/{name}.bin', full, leaf)
        print(name, len(full[0]), 'points', len(full[1]), 'wood', len(leaf[3]), 'leaf triangles')
