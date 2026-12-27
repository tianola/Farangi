"""Reads a recorded motion (.bvh) into plain arrays: for every joint its turn and place in the world, frame by frame. y up, centimetres, he faces +z."""
import numpy as np
def rot(axis, deg):
    a = np.radians(deg); c, s = np.cos(a), np.sin(a); M = np.zeros((len(a), 3, 3)); i, j, k = {'X': (0, 1, 2), 'Y': (1, 2, 0), 'Z': (2, 0, 1)}[axis]; M[:, i, i] = 1; M[:, j, j] = c; M[:, k, k] = c; M[:, j, k] = -s; M[:, k, j] = s; return M
class Motion:
    def __init__(s, path, first=0, last=None, step=1):
        L = open(path).read().split('\n'); s.names, s.parent, s.off, ch = [], [], [], []; stack = []; at = None; k = 0
        while not L[k].startswith('MOTION'):
            w = L[k].split(); k += 1
            if not w: continue
            if w[0] in ('ROOT', 'JOINT'): s.names.append(w[1]); s.parent.append(stack[-1] if stack else -1); s.off.append(None); ch.append([]); at = len(s.names) - 1
            elif w[0] == 'End': at = -9
            elif w[0] == '{': stack.append(at)
            elif w[0] == '}': stack.pop()
            elif w[0] == 'OFFSET' and at != -9: s.off[at] = np.array([float(x) for x in w[1:4]])
            elif w[0] == 'CHANNELS': ch[at] = w[2:]
        s.time = float(L[k + 2].split()[-1]) * step; D = np.array([[float(x) for x in l.split()] for l in L[k + 3:] if l.strip()])[first:last:step]; n = len(D); c = 0; s.turn = {}; s.place = {}
        for i, name in enumerate(s.names):
            R = np.repeat(np.eye(3)[None], n, 0); T = np.repeat(s.off[i][None], n, 0).copy()
            for q in ch[i]:
                if q.endswith('position'): T[:, 'XYZ'.index(q[0])] = D[:, c]
                else: R = R @ rot(q[0], D[:, c])
                c += 1
            if s.parent[i] >= 0: P = s.names[s.parent[i]]; T = s.place[P] + np.einsum('nij,nj->ni', s.turn[P], T); R = s.turn[P] @ R
            s.turn[name], s.place[name] = R, T
        s.n = n
