# Pictures of a figure without Unity: python look.py <file.fig> <out.png> [poses.json]
# A poses file is a list of {"name", "bones": [12 numbers per bone, the skin matrix row by row]}.
import json, struct, sys
import numpy as np
from PIL import Image, ImageDraw

TINT = {'hide': (1, 1, 1), 'bone': (1, 1, 1), 'glow': (1.0, .85, .35), 'heart': (.85, .16, .10), 'brass': (.62, .47, .18),
        'leather': (.33, .19, .11), 'rope': (.55, .45, .28), 'iron': (.22, .23, .25), 'cloth': (1, 1, 1)}

def read(path):
    f = open(path, 'rb'); assert f.read(4) == b'FIG1'
    def i(): return struct.unpack('<i', f.read(4))[0]
    def text(): return f.read(i()).decode()
    def arr(kind, shape): return np.frombuffer(f.read(int(np.prod(shape)) * np.dtype(kind).itemsize), kind).reshape(shape)
    bones = []
    for _ in range(i()):
        name = text(); parent = i(); bones.append((name, parent, struct.unpack('<3f', f.read(12))))
    parts = []
    for _ in range(i()):
        mat = text(); nv = i(); nt = i()
        parts.append((mat, arr('<f4', (nv, 3)), arr('<f4', (nv, 3)), arr('u1', (nv, 4)) / 255, arr('u1', (nv, 4)), arr('<f4', (nv, 4)), arr('<i4', (nt, 3))))
    return bones, parts

def posed(parts, matrices):
    for mat, p, n, col, which, weight, tri in parts:
        if matrices is None: yield mat, p, n, col, tri; continue
        m = (matrices[which] * weight[:, :, None, None]).sum(1)
        q = np.einsum('nij,nj->ni', m[:, :, :3], p) + m[:, :, 3]
        nn = np.einsum('nij,nj->ni', m[:, :, :3], n)
        yield mat, q, nn / np.maximum(np.linalg.norm(nn, axis=1, keepdims=True), 1e-9), col, tri

def draw(meshes, yaw, size=(420, 480), scale=170, black=False):
    W, H = size; img = np.full((H, W, 3), (.80, .78, .74)); depth = np.full((H, W), 1e9)
    c, s = np.cos(np.radians(yaw)), np.sin(np.radians(yaw))
    R = np.array([[c, 0, -s], [0, 1, 0], [s, 0, c]])
    ground = H - 40
    img[ground:ground + 2] = (.45, .42, .40)
    light = np.array((-.45, .7, -.55)); light = light / np.linalg.norm(light)
    for mat, p, n, col, tri in meshes:
        q = p @ R.T; nn = n @ R.T
        x = W / 2 + q[:, 0] * scale; y = ground - q[:, 1] * scale; z = q[:, 2]
        base = col[:, :3] * TINT.get(mat, (1, 1, 1))
        lit = np.clip(nn @ light, 0, 1)[:, None] * .85 + .38
        shade = base if mat in ('glow', 'heart') else base * lit
        if black: shade = np.zeros_like(shade)
        for a, b, d in tri:
            xs = x[[a, b, d]]; ys = y[[a, b, d]]
            x0, x1 = max(int(xs.min()), 0), min(int(xs.max()) + 1, W - 1); y0, y1 = max(int(ys.min()), 0), min(int(ys.max()) + 1, H - 1)
            if x1 < x0 or y1 < y0: continue
            den = (ys[1] - ys[2]) * (xs[0] - xs[2]) + (xs[2] - xs[1]) * (ys[0] - ys[2])
            if abs(den) < 1e-9: continue
            gx, gy = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
            u = ((ys[1] - ys[2]) * (gx - xs[2]) + (xs[2] - xs[1]) * (gy - ys[2])) / den
            v = ((ys[2] - ys[0]) * (gx - xs[2]) + (xs[0] - xs[2]) * (gy - ys[2])) / den
            w = 1 - u - v; on = (u >= -1e-4) & (v >= -1e-4) & (w >= -1e-4)
            zz = u * z[a] + v * z[b] + w * z[d]
            on &= zz < depth[gy, gx]
            depth[gy[on], gx[on]] = zz[on]
            img[gy[on], gx[on]] = u[on][:, None] * shade[a] + v[on][:, None] * shade[b] + w[on][:, None] * shade[d]
    return Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8))

if __name__ == '__main__':
    bones, parts = read(sys.argv[1])
    if len(sys.argv) > 3:
        shots = []
        for pose in json.load(open(sys.argv[3], encoding='utf-8')):
            m = np.array(pose['bones'], np.float32).reshape(-1, 3, 4)
            pic = draw(list(posed(parts, m)), pose.get('yaw', 70), black=pose.get('black', False))
            ImageDraw.Draw(pic).text((8, 8), pose['name'], fill=(20, 20, 20))
            shots.append(pic)
    else:
        shots = [draw(list(posed(parts, None)), yaw, black=b) for yaw, b in ((180, False), (135, False), (90, False), (0, False), (180, True), (90, True))]
    cols = min(len(shots), 4 if len(shots) > 6 else 3); rows = (len(shots) + cols - 1) // cols
    W, H = shots[0].size; sheet = Image.new('RGB', (W * cols, H * rows), (204, 199, 189))
    for k, pic in enumerate(shots): sheet.paste(pic, ((k % cols) * W, (k // cols) * H))
    sheet.save(sys.argv[2])
