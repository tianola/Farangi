# Figures with a skeleton: solids hang on bones, are meshed smooth as one skin, and every point gets its bone weights.
# Same axes as the rim: x right, y forward, z up, metres, feet at z=0. Saved as x, up, forward for Unity.
import os, struct, sys
import numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'Rim'))
from clay import Clay, F, V, fbm, unit
from thin import thin

def capsule(a, b, ra, rb):
    a, b = V(a), V(b); e = b - a; long = max(float(e @ e), 1e-9)
    def f(p):
        q = p - a; t = np.clip(q @ e / long, 0, 1)
        return np.linalg.norm(q - e * t[..., None], axis=-1) - (ra + (rb - ra) * t)
    m = max(ra, rb); return f, np.minimum(a, b) - m, np.maximum(a, b) + m

def egg(c, r, turn=None):
    c = V(c); r = np.broadcast_to(np.asarray(r, F), (3,)); R = np.eye(3, dtype=F) if turn is None else turn
    def f(p):
        u = (p - c) @ R; a = np.linalg.norm(u / r, axis=-1); g = np.linalg.norm(u / r ** 2, axis=-1)
        return a * (a - 1) / np.maximum(g, 1e-6)
    m = float(r.max()); return f, c - m, c + m

def surface(clay):
    """Surface nets: one vertex in every crossed cell, one quad across every crossed grid edge."""
    d = clay.d.astype(np.float64); n = np.array(d.shape)
    for a in range(3):
        for e in (0, -1):
            j = [slice(None)] * 3; j[a] = e; d[tuple(j)] = np.maximum(d[tuple(j)], clay.h)
    inside = d < 0
    total = np.zeros(tuple(n - 1) + (3,)); hits = np.zeros(tuple(n - 1))
    edges = []
    for axis in range(3):
        lo = [slice(None)] * 3; hi = [slice(None)] * 3; lo[axis] = slice(0, -1); hi[axis] = slice(1, None)
        cross = inside[tuple(lo)] != inside[tuple(hi)]
        at = np.argwhere(cross)
        step = np.zeros(3, int); step[axis] = 1
        v0 = d[tuple(at.T)]; v1 = d[tuple((at + step).T)]
        t = v0 / (v0 - v1); p = at.astype(np.float64); p[:, axis] += t
        others = [a for a in range(3) if a != axis]
        for du in (0, 1):
            for dv in (0, 1):
                cell = at.copy(); cell[:, others[0]] -= du; cell[:, others[1]] -= dv
                ok = np.all((cell >= 0) & (cell < n - 1), axis=1)
                np.add.at(total, tuple(cell[ok].T), p[ok]); np.add.at(hits, tuple(cell[ok].T), 1)
        edges.append((at, others, inside[tuple(at.T)]))
    used = hits > 0
    index = -np.ones(used.shape, np.int64); index[used] = np.arange(used.sum())
    points = (total[used] / hits[used][:, None]).astype(F) * clay.h + clay.lo
    quads = []
    for axis, (at, others, leaving) in enumerate(edges):
        ok = np.all((at[:, others] >= 1) & (at[:, others] < n[others] - 1), axis=1)
        at, leaving = at[ok], leaving[ok]
        u = np.zeros(3, int); u[others[0]] = 1; v = np.zeros(3, int); v[others[1]] = 1
        q = np.stack([index[tuple((at - u - v).T)], index[tuple((at - v).T)], index[tuple(at.T)], index[tuple((at - u).T)]], 1)
        flip = leaving != (axis != 1)
        q[flip] = q[flip][:, ::-1]
        quads.append(q)
    q = np.concatenate(quads)
    tri = np.concatenate([q[:, [0, 1, 2]], q[:, [0, 2, 3]]])
    return points, tri

def normals(p, tri):
    n = np.zeros_like(p); f = np.cross(p[tri[:, 1]] - p[tri[:, 0]], p[tri[:, 2]] - p[tri[:, 0]])
    for i in range(3): np.add.at(n, tri[:, i], f)
    return unit(n)

class Figure:
    def __init__(s): s.names = []; s.parents = []; s.heads = []; s.solids = []; s.parts = []

    def bone(s, name, parent, head):
        s.names.append(name); s.parents.append(-1 if parent is None else s.names.index(parent)); s.heads.append(V(head)); return name

    def at(s, name): return s.heads[s.names.index(name)]

    def skin(s, mat, h, solids, k=.04, rough=0., tone=None, soft=.035, cuts=(), keep=.25):
        """One continuous skin from (bone, solid) pairs. cuts are solids taken out of it, keep is the share of triangles left."""
        lo = np.min([x[1][1] for x in solids], axis=0) - 3 * h - rough; hi = np.max([x[1][2] for x in solids], axis=0) + 3 * h + rough
        clay = Clay(lo, hi, h)
        for _, (f, a, b) in solids:
            clay.put(lambda X, Y, Z, f=f: f(np.stack(np.broadcast_arrays(X, Y, Z), -1)), k, a - k - 2 * h, b + k + 2 * h)
        for f, a, b in cuts:
            clay.put(lambda X, Y, Z, f=f: f(np.stack(np.broadcast_arrays(X, Y, Z), -1)), k * .5, a - k - 2 * h, b + k + 2 * h, cut=True)
        if rough: clay.shape(lambda p: -rough * fbm(p * 17, 5), rough * 4)
        p, tri = surface(clay)
        if keep < 1: p, tri, _ = thin(p, tri, keep)
        n = normals(p, tri)
        bones = sorted({b for b, _ in solids}, key=s.names.index)
        dist = np.stack([np.min([x[1][0](p) for x in solids if x[0] == b], axis=0) for b in bones], 1)
        w = np.exp(-(dist - dist.min(1, keepdims=True)) / soft)
        order = np.argsort(-w, axis=1)[:, :4]
        weight = np.take_along_axis(w, order, 1); weight[weight < .02] = 0; weight /= weight.sum(1, keepdims=True)
        which = np.array([s.names.index(b) for b in bones])[order]
        pad = 4 - which.shape[1]
        if pad > 0: which = np.pad(which, ((0, 0), (0, pad))); weight = np.pad(weight, ((0, 0), (0, pad)))
        col = np.ones((len(p), 4), F)
        if tone is not None: col[:, :3] = tone(p, n)
        s.parts.append((mat, p, n, col, which.astype(np.uint8), weight.astype(F), tri))

    def triangles(s): return sum(len(q[6]) for q in s.parts)

    def save(s, path):
        def text(x): b = x.encode(); return struct.pack('<i', len(b)) + b
        with open(path, 'wb') as f:
            f.write(b'FIG1' + struct.pack('<i', len(s.names)))
            for name, parent, head in zip(s.names, s.parents, s.heads):
                f.write(text(name) + struct.pack('<i3f', parent, head[0], head[2], head[1]))
            f.write(struct.pack('<i', len(s.parts)))
            for mat, p, n, col, which, weight, tri in s.parts:
                f.write(text(mat) + struct.pack('<ii', len(p), len(tri)))
                f.write(p[:, [0, 2, 1]].astype('<f4').tobytes()); f.write(n[:, [0, 2, 1]].astype('<f4').tobytes())
                f.write((np.clip(col, 0, 1) * 255 + .5).astype(np.uint8).tobytes()); f.write(which.tobytes())
                f.write(weight.astype('<f4').tobytes()); f.write(tri[:, ::-1].astype('<i4').tobytes())
