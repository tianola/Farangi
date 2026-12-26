# Fewer triangles for the same shape: edges are collapsed, cheapest first, by how far the surface would move (quadric error).
import heapq
import numpy as np

def thin(points, tri, keep):
    """Returns new points, triangles and, for each new point, which old point lends it colour and bone weights."""
    p = [np.array(x, np.float64) for x in points]; faces = [list(map(int, t)) for t in tri]; alive = [True] * len(faces)
    of = [set() for _ in p]
    Q = np.zeros((len(p), 4, 4))
    f = np.asarray(tri); P = np.asarray(points, np.float64)
    n = np.cross(P[f[:, 1]] - P[f[:, 0]], P[f[:, 2]] - P[f[:, 0]]); area = np.linalg.norm(n, axis=1); n = n / np.maximum(area, 1e-18)[:, None]
    plane = np.concatenate([n, -(n * P[f[:, 0]]).sum(1)[:, None]], 1)
    K = plane[:, :, None] * plane[:, None, :] * area[:, None, None]
    for i in range(3): np.add.at(Q, f[:, i], K)
    for k, t in enumerate(faces):
        for v in t: of[v].add(k)
    version = [0] * len(p); left = len(faces); goal = max(int(len(faces) * keep), 12)

    def cost(a, b):
        q = Q[a] + Q[b]; best = None
        for x in (p[a], p[b], (p[a] + p[b]) * .5):
            h = np.array((x[0], x[1], x[2], 1.)); e = float(h @ q @ h)
            if best is None or e < best[0]: best = (e, x)
        return best

    def around(v): return {u for k in of[v] for u in faces[k]} - {v}

    heap = []
    def push(a, b):
        e, _ = cost(a, b); d = p[a] - p[b]
        heapq.heappush(heap, (e + 1e-9 * float(d @ d), a, b, version[a], version[b]))
    seen = set()
    for t in faces:
        for i in range(3):
            a, b = sorted((t[i], t[(i + 1) % 3]))
            if (a, b) not in seen: seen.add((a, b)); push(a, b)

    def turns_over(v, other, x):
        for k in of[v]:
            t = faces[k]
            if other in t: continue
            old = [p[u] for u in t]; new = [x if u == v else p[u] for u in t]
            a = np.cross(old[1] - old[0], old[2] - old[0]); b = np.cross(new[1] - new[0], new[2] - new[0])
            if a @ b < .2 * np.linalg.norm(a) * np.linalg.norm(b): return True
        return False

    while left > goal and heap:
        _, a, b, va, vb = heapq.heappop(heap)
        if va != version[a] or vb != version[b]: continue
        shared = of[a] & of[b]
        if len(shared) != 2 or len(around(a) & around(b)) != 2: continue
        _, x = cost(a, b)
        if turns_over(a, b, x) or turns_over(b, a, x): continue
        for k in shared:
            alive[k] = False; left -= 1
            for v in faces[k]: of[v].discard(k)
        for k in of[b]:
            faces[k] = [a if u == b else u for u in faces[k]]; of[a].add(k)
        of[b] = set(); p[a] = x; Q[a] = Q[a] + Q[b]; version[a] += 1; version[b] += 1
        for u in around(a): push(a, u)

    t = np.array([faces[k] for k in range(len(faces)) if alive[k]], np.int64)
    used, back = np.unique(t, return_inverse=True)
    new = np.array([p[v] for v in used], np.float32)
    from_ = np.array([int(v) for v in used])
    moved = np.linalg.norm(new - np.asarray(points, np.float32)[from_], axis=1) > 1e-6
    for i in np.nonzero(moved)[0]:
        from_[i] = int(np.argmin(((np.asarray(points, np.float32) - new[i]) ** 2).sum(1)))
    return new, back.reshape(-1, 3), from_
