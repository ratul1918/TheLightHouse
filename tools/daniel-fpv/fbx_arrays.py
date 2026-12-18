"""Extract geometry and corner UV arrays from the single-mesh FPV source."""

import numpy as np, struct, zlib, sys

f = open(sys.argv[1], "rb")
if (
    f.read(23) != b"Kaydara FBX Binary  \x00\x1a\x00"
    or struct.unpack("<I", f.read(4))[0] != 7400
):
    raise ValueError("Expected the binary FBX 7400 from the Tripo hand archive")


def get(fmt):
    fmt = "<" + fmt
    return struct.unpack(fmt, f.read(struct.calcsize(fmt)))


def prop():
    c = f.read(1).decode()
    if c in "RS":
        return f.read(get("I")[0])
    if c in "dfilbc":
        n, e, s = get("III")
        b = f.read(s)
        return np.frombuffer(
            zlib.decompress(b) if e else b,
            dtype=dict(d="d", f="f", i="i", l="q", b="B", c="B")[c],
        )
    return get(dict(Y="h", C="?", I="i", D="d", F="f", L="q")[c])[0]


def tree(depth=0, end=2**32):
    while f.tell() < end:
        off, n, sz, l = get("IIIB")
        if not off:
            return
        k = f.read(l).decode()
        a = [prop() for _ in range(n)]
        if k in ["Vertices", "PolygonVertexIndex", "UV", "UVIndex", "Normals"]:
            np.save(k, a[0])
        tree(depth + 1, off)


tree()
