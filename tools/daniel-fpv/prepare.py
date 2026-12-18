"""Convert the supplied Tripo FBX to the Unity editor rig recipe. Pass the Sculta checkout."""

import json, sys, subprocess, tempfile, os
from pathlib import Path
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from scipy.spatial import cKDTree

tools = Path(__file__).resolve().parent
source = (
    tools.parents[1]
    / "Assets/_Project/Art/Characters/DanielHale_FPV/Models/DanielHale_FPV.fbx"
)
engine = Path(sys.argv[1]).resolve()
tmp = tempfile.TemporaryDirectory()
os.chdir(tmp.name)
subprocess.run([sys.executable, tools / "fbx_arrays.py", source], check=True)
v = np.load("Vertices.npy").reshape(-1, 3)
uv = np.load("UV.npy").reshape(-1, 2)
tex = np.load("UVIndex.npy")
raw = np.load("PolygonVertexIndex.npy")
ids = np.where(raw < 0, ~raw, raw)
faces = np.split(np.arange(len(ids)), np.where(raw < 0)[0] + 1)[:-1]
adj = np.roll(ids, -1)
adj[raw < 0] = ids[np.r_[0, np.where(raw < 0)[0][:-1] + 1]]
edges = coo_matrix((np.ones(len(ids)), (ids, adj)), shape=(len(v),) * 2)
_, labels = connected_components(edges, directed=False)
keep = np.bincount(labels)[labels] >= 10
sides = {}
for side, sign in [("L", -1), ("R", 1)]:
    subset = np.flatnonzero(keep & (v[:, 0] * sign > 0))
    rev = np.full(len(v), -1)
    rev[subset] = np.arange(len(subset))
    polys = [f for f in faces if rev[ids[f[0]]] >= 0]
    if any((rev[ids[f]] < 0).any() for f in polys):
        raise ValueError("Unexpected cross-arm face in the supplied model")
    sides[side] = sign, subset, rev, polys
    with open(side + ".obj", "w") as f:
        np.savetxt(f, v[subset] * [sign, 1, 1], fmt="v %.9f %.9f %.9f")
        for poly in polys:
            assert min(rev[ids[poly]]) >= 0
            print("f", *(rev[ids[poly[::sign]]] + 1), file=f)
subprocess.run(["node", tools / "fit.mjs", engine], check=True)

# Joint centres sampled in Sculta's aligned frame, in thousandths before the .44 scale.
fingers = [
    [(-116, 22, 203), (-171, 9, 261), (-198, -6, 314), (-209, -12, 363)],
    [(-102, 51, 343), (-96, 41, 416), (-77, -8, 455), (-51, -64, 481)],
    [(-43, 55, 348), (-12, 28, 429), (12, -20, 466), (40, -71, 494)],
    [(10, 40, 329), (42, 5, 389), (64, -44, 419), (88, -86, 438)],
    [(57, 11, 297), (90, -30, 329), (115, -67, 346), (140, -99, 359)],
]
joints = np.array(
    [(-100, -12, -171), (-82, 25, -30), (-69, 42, 138), (-52, 38, 197), (-39, -8, 345)]
    + [q for finger in fingers for q in finger[:3]],
    float,
)
names = ["Sleeve", "Forearm", "Wrist", "Hand", "PalmGuide"] + [
    f"{f}_{i:02}"
    for f in ("Thumb", "Index", "Middle", "Ring", "Little")
    for i in (1, 2, 3)
]


def weights(p, adj):
    # Segment proximity seeds bounded diffusion on mesh edges, keeping adjacent fingers separate.
    dist = np.full((len(p), 20), 1e6)
    for j, chain in enumerate(fingers):
        for i in range(3):
            a, b = np.array(chain[i : i + 2])
            axis = b - a
            t = np.clip(((p - a) @ axis) / (axis @ axis), 0, 1)
            dist[:, 5 + 3 * j + i] = np.linalg.norm(p - a - t[:, None] * axis, axis=1)
    z = p[:, 2]
    knuckle = np.interp(
        p[:, 0], [-175, -130, -95, -43, 10, 57], [211, 218, 344, 345, 330, 299]
    )
    dist[:, 3] = np.maximum(z - knuckle + 18, 0)
    dist[(z < knuckle - 20), 5:] = 1e6
    w = np.exp(-(((dist - dist.min(axis=1, keepdims=True)) / 15) ** 2))
    w /= w.sum(axis=1, keepdims=True)
    for i, t, width in [(2, 168, 32), (1, 103, 37), (0, -29, 95)]:
        a = np.clip(0.5 + (t - z) / width, 0, 1)
        w *= 1 - a[:, None]
        w[:, i] += a
    a = (adj + adj.T).tocsr()
    for _ in range(2):
        w = 0.62 * w + 0.38 * (a @ w) / np.maximum(1, np.asarray(a.sum(axis=1)))
    ix = np.argsort(-w, axis=1)[:, :4]
    wt = np.take_along_axis(w, ix, axis=1)
    return ix, wt / wt.sum(1, keepdims=True)


def vec(a):
    return np.round(a, 7).ravel().tolist()


out = []
for side, (sign, subset, rev, polys) in sides.items():
    s = np.array(
        [
            list(map(float, l.split()[1:]))
            for l in open(side + ".fit.obj")
            if l.startswith("v ")
        ]
    )
    x, y, z = (v[subset] * [sign, 1, 1]).T
    a = np.deg2rad(31.7989)
    u = x * np.cos(a) + y * np.sin(a) - 0.48
    expected = (
        np.array(
            [0.8 * u - 0.6 * z, y * np.cos(a) - x * np.sin(a), 0.6 * u + 0.8 * z]
        ).T
        * 0.44
    )
    delta, index = cKDTree(s).query(expected)
    assert max(delta) < 0.00001 and len(np.unique(index)) == len(subset)
    p = s[index][:, [0, 2, 1]] / 0.00044
    ix, w = weights(p, edges.tocsr()[subset][:, subset])
    # Lightly stretch only the rear jacket to keep its cut end below the camera.
    p[:, 2] += np.minimum(0, p[:, 2] - 70) * 0.52

    def pose(x):
        x = (x - joints[2]) * 0.00044
        x[:, 0] *= sign
        return x

    # Preserve FBX corner UV seams while sharing normals and weights at the control points.
    positions = pose(p)
    normals = np.zeros_like(p)
    corners = {}
    tris = [[], []]
    for poly in polys:
        poly = poly[::-1]
        for j in range(1, len(poly) - 1):
            t = poly[[0, j, j + 1]]
            ind = rev[ids[t]]
            x, y, z = positions[ind]
            normals[ind] += np.cross(y - x, z - x)
            for i, k in zip(ind, tex[t]):
                tris[int(p[ind, 2].mean() < 110)].append(
                    corners.setdefault((int(i), int(k)), len(corners))
                )
    x, y, z = positions[
        np.array(list(corners))[:, 0][np.array(tris[0] + tris[1]).reshape(-1, 3)]
    ].transpose(1, 0, 2)
    if np.sum(x * np.cross(y, z)) <= 0:
        raise ValueError(f"Inward winding on {side}")
    if not np.allclose(w.sum(axis=1), 1) or np.any(w < 0):
        raise ValueError(f"Invalid skin weights on {side}")
    normals /= np.maximum(1e-12, np.linalg.norm(normals, axis=1, keepdims=True))
    vs, ts = np.array(list(corners)).T
    bind = joints.copy()
    bind[:2, 2] += np.minimum(0, bind[:2, 2] - 70) * 0.52
    out.append(
        dict(
            side=side,
            names=names,
            joints=vec(pose(bind)),
            vertices=vec(positions[vs]),
            normals=vec(normals[vs]),
            uv=vec(uv[ts]),
            indices=vec(ix[vs]),
            weights=vec(w[vs]),
            hand=tris[0],
            sleeve=tris[1],
        )
    )
    print(side, len(vs), [len(t) // 3 for t in tris], np.bincount(ix[:, 0]))
(tools / "arms.json").write_text(
    json.dumps(dict(arms=out), separators=(",", ":")) + "\n"
)
