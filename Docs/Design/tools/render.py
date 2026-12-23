"""Block-out pictures of the sample, drawn from sample-layout data with the camera in the design.

Boxes stand in for the final models. The pictures compare two looks and check what the camera
sees; they are not art. Writes ../images/look-a-*.png and look-b-*.png.
Run: python render.py
"""
import math
import os
from multiprocessing import Pool

import numpy as np
from PIL import Image, ImageFilter

import layout as L

W, H, SS = 1280, 592, 2          # a 19.5:9 phone held sideways, drawn at twice the size

LOOKS = {
    # sun colour, shade colour, sky top, sky low, fog metres, palette
    "a": dict(sun=(1.16, .98, .74), shade=(.50, .53, .62), top=(0.55, .68, .74), low=(.98, .82, .60), fog=330, pal=dict(
        grass="#A9AE6B", field="#C7B06A", road="#8C857B", pave="#D8CBB2", line="#EFE5CC", wall="#E3C9A0", wall2="#D9A67C",
        wall3="#CDBE9E", key="#8FA58E", roof="#B0593C", flat="#A89880", door="#6B4A35", glass="#7E939A", truck="#5F8379",
        truck2="#E9DCC0", tyre="#3A3532", tree="#70834A", trunk="#7A5940", skin="#C98F68", shirt="#B9543A", trousers="#4B5A6B",
        hat="#D9B469", soil="#7A5439", crop="#8DA24E", water="#7FA3A6", hill="#9AA57C", hall="#C4703F", cop="#38506B",
        cop2="#F1EAD9", boxes="#6E8D8E", light="#B8463A")),
    "b": dict(sun=(1.12, .93, .80), shade=(.40, .36, .56), top=(.20, .33, .52), low=(1.0, .56, .36), fog=420, pal=dict(
        grass="#6F9A62", field="#E0B04C", road="#5C5A6B", pave="#CFC4BC", line="#FFF1D2", wall="#F2D3A2", wall2="#E98A5B",
        wall3="#F0E2C6", key="#3E8C86", roof="#C4423A", flat="#7A6F86", door="#3B2F45", glass="#4E7FA0", truck="#E0A526",
        truck2="#FFF1D2", tyre="#241F2E", tree="#3F7A55", trunk="#6B4436", skin="#D08C60", shirt="#D8453A", trousers="#2F4766",
        hat="#F0C04E", soil="#7B4632", crop="#7DB04A", water="#3E7F96", hill="#4F7D74", hall="#D9592F", cop="#26407A",
        cop2="#FFF6E2", boxes="#2F8F9A", light="#E23B3B")),
}


def rgb(h):
    return np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]) ** 2.2


class Scene:
    def __init__(self):
        self.tri, self.col = [], []

    def quad(self, a, b, c, d, col):
        self.tri += [(a, b, c), (a, c, d)]
        self.col += [col, col]

    def box(self, x, y, z, hx, hy, hz, col, yaw=0.0, top=None, pitch=0.0):
        """Centre and half sizes in metres; yaw in degrees, 0 faces north, clockwise."""
        s, c = math.sin(math.radians(yaw)), math.cos(math.radians(yaw))
        sp, cp = math.sin(math.radians(pitch)), math.cos(math.radians(pitch))

        def p(i, j, k):
            lx, ly, lz = i * hx, j * hy, k * hz
            ly, lz = ly * cp - lz * sp, ly * sp + lz * cp
            return (x + lx * c + lz * s, y + ly, z - lx * s + lz * c)
        v = {(i, j, k): p(i, j, k) for i in (-1, 1) for j in (-1, 1) for k in (-1, 1)}
        for f, cc in ((((-1, 1, -1), (-1, 1, 1), (1, 1, 1), (1, 1, -1)), col if top is None else top),
                      (((-1, -1, -1), (-1, 1, -1), (1, 1, -1), (1, -1, -1)), col),
                      (((1, -1, 1), (1, 1, 1), (-1, 1, 1), (-1, -1, 1)), col),
                      (((-1, -1, 1), (-1, 1, 1), (-1, 1, -1), (-1, -1, -1)), col),
                      (((1, -1, -1), (1, 1, -1), (1, 1, 1), (1, -1, 1)), col)):
            self.quad(*[v[q] for q in f], cc)

    def gable(self, x, y, z, hx, hz, rise, col, wall):
        along = hx >= hz
        ex, ez = hx + .5, hz + .5
        if along:
            a, b, c, d = (x - ex, y, z - ez), (x + ex, y, z - ez), (x + ex, y, z + ez), (x - ex, y, z + ez)
            r, q = (x - ex, y + rise, z), (x + ex, y + rise, z)
            self.quad(a, r, q, b, col)
            self.quad(c, q, r, d, col)
            self.tri += [(d, r, a), (b, q, c)]
        else:
            a, b, c, d = (x - ex, y, z - ez), (x + ex, y, z - ez), (x + ex, y, z + ez), (x - ex, y, z + ez)
            r, q = (x, y + rise, z - ez), (x, y + rise, z + ez)
            self.quad(d, q, r, a, col)
            self.quad(b, r, q, c, col)
            self.tri += [(a, r, b), (c, q, d)]
        self.col += [wall, wall]

    def ball(self, x, y, z, r, col, squash=1.0, n=7):
        ring = [[(x + r * math.sin(math.pi * i / n) * math.cos(2 * math.pi * j / 10),
                  y + r * squash * math.cos(math.pi * i / n),
                  z + r * math.sin(math.pi * i / n) * math.sin(2 * math.pi * j / 10)) for j in range(11)] for i in range(n + 1)]
        for i in range(n):
            for j in range(10):
                self.quad(ring[i][j], ring[i][j + 1], ring[i + 1][j + 1], ring[i + 1][j], col)


def strip(sc, a, b, width, y, col, step=8.0):
    m = math.hypot(b[0] - a[0], b[1] - a[1])
    ux, uz = (b[0] - a[0]) / m, (b[1] - a[1]) / m
    nx, nz = -uz * width / 2, ux * width / 2
    n = max(1, int(m / step))
    for i in range(n):
        s, e = m * i / n, m * (i + 1) / n
        p, q = (a[0] + ux * s, a[1] + uz * s), (a[0] + ux * e, a[1] + uz * e)
        sc.quad((p[0] - nx, y, p[1] - nz), (p[0] + nx, y, p[1] + nz), (q[0] + nx, y, q[1] + nz), (q[0] - nx, y, q[1] - nz), col)


def person(sc, x, z, yaw, P, scale=1.0, hat=True):
    s = math.sin(math.radians(yaw)); c = math.cos(math.radians(yaw))

    def at(lx, y, lz, hx, hy, hz, col, pitch=0):
        sc.box(x + (lx * c + lz * s) * scale, y * scale, z + (-lx * s + lz * c) * scale, hx * scale, hy * scale, hz * scale, col, yaw, pitch=pitch)
    at(-.11, .42, .06, .085, .42, .1, P["trousers"], 10); at(.11, .42, -.06, .085, .42, .1, P["trousers"], -10)
    at(0, 1.13, 0, .23, .31, .14, P["shirt"]); at(-.29, 1.12, -.05, .06, .3, .07, P["shirt"], -14)
    at(.29, 1.12, .05, .06, .3, .07, P["shirt"], 14)
    at(0, 1.47, 0, .06, .05, .06, P["skin"]); sc.ball(x, 1.62 * scale, z, .145 * scale, P["skin"], 1.15)
    if hat:
        at(0, 1.70, 0, .27, .015, .27, P["hat"]); at(0, 1.77, 0, .14, .07, .14, P["hat"])


def pickup(sc, x, z, yaw, P, body="truck", cop=False):
    s = math.sin(math.radians(yaw)); c = math.cos(math.radians(yaw))

    def at(lx, y, lz, hx, hy, hz, col, top=None):
        sc.box(x + lx * c + lz * s, y, z - lx * s + lz * c, hx, hy, hz, P[col], yaw, P[top] if top else None)
    for lx in (-.82, .82):
        for lz in (-1.45, 1.45):
            at(lx, .37, lz, .13, .37, .37, "tyre")
    at(0, .72, 0, .9, .27, 2.35, body)
    if cop:
        at(0, 1.28, -.2, .78, .34, 1.15, "glass", "cop2"); at(0, 1.66, -.2, .8, .05, 1.0, "cop2")
        at(0, 1.78, -.1, .5, .08, .14, "light"); at(0, .80, 0, .915, .10, 2.36, "cop2")
        at(0, .5, 2.36, .85, .1, .05, "tyre")
    else:
        at(0, 1.02, 1.75, .84, .06, .62, body); at(0, 1.36, .45, .8, .38, .72, "glass", body)
        at(0, 1.72, .45, .82, .05, .74, body)
        for lx in (-.86, .86):
            at(lx, 1.12, -1.3, .05, .16, 1.05, body)
        at(0, 1.12, -2.32, .88, .16, .05, body); at(0, 1.0, -1.3, .8, .03, 1.0, "door")
        for lx, lz in ((-.4, -.8), (.4, -.8), (-.4, -1.55), (.4, -1.55)):
            at(lx, 1.27, lz, .33, .24, .32, "hat")
        at(-.7, .85, -2.36, .12, .08, .03, "light"); at(.7, .85, -2.36, .12, .08, .03, "light")
        at(0, .62, -2.37, .3, .08, .03, "truck2")


def world(P):
    sc = Scene()
    rng = np.random.default_rng(4)
    # Ground in tiles so the near plane never has to cut one huge triangle.
    for gx in range(-1080, 180, 20):
        for gz in range(-240, 340, 20):
            city = -812 <= gx < -580 and -80 <= gz < 120
            far = gx < -820
            sc.quad((gx, 0, gz), (gx, 0, gz + 20), (gx + 20, 0, gz + 20), (gx + 20, 0, gz),
                    P["pave"] if city else P["water"] if far else P["field"] if (gx // 60 + gz // 80) % 3 == 0 and gx < -30 else P["grass"])
    for a, b, k in L.EDGES:
        p, q = L.NODES[a], L.NODES[b]
        if k in ("street", "highway"):
            strip(sc, p, q, 7.2 if k == "street" else 8, .02, P["road"])
            m = L.dist(p, q)
            for i in range(int(m / 7)):
                f, g = (i * 7 + 2) / m, (i * 7 + 5) / m
                strip(sc, (p[0] + (q[0] - p[0]) * f, p[1] + (q[1] - p[1]) * f), (p[0] + (q[0] - p[0]) * g, p[1] + (q[1] - p[1]) * g), .16, .035, P["line"])
        else:
            strip(sc, p, q, L.WIDTH[k], .015, P["flat"] if k == "alley" else P["soil"])
    walls = ["wall", "wall2", "wall3"]
    for i, b in enumerate(L.B):
        key = b["use"] in ("bank", "restaurant", "police post", "general shop", "courier depot", "garage")
        col = P["key"] if key else P["hall"] if b["use"] == "market hall" else P["boxes"] if b["use"] == "containers" else P[walls[i % 3]]
        h = b["height"]
        sc.box(b["x"], h / 2, b["z"], b["halfX"], h / 2, b["halfZ"], col, top=P["flat"])
        if b["roof"] == "gable":
            sc.gable(b["x"], h, b["z"], b["halfX"], b["halfZ"], min(b["halfX"], b["halfZ"]) * .55, P["roof"], col)
        else:
            sc.box(b["x"], h + .25, b["z"], b["halfX"] + .25, .25, b["halfZ"] + .25, P["truck2"], top=P["flat"])
        if b["use"] == "containers":
            continue
        for floor in range(max(1, int((h - 1) / 3))):
            y = 1.9 + floor * 3
            for side in (-1, 1):
                n = int(b["halfX"] * 2 / 3.4)
                for j in range(n):
                    x = b["x"] - b["halfX"] + (j + .5) * b["halfX"] * 2 / n
                    if floor == 0 and j % 3 == 1:
                        sc.box(x, 1.15, b["z"] + side * b["halfZ"], .6, 1.15, .08, P["door"])
                    else:
                        sc.box(x, y, b["z"] + side * b["halfZ"], .55, .75, .06, P["glass"])
                n = int(b["halfZ"] * 2 / 3.4)
                for j in range(n):
                    z = b["z"] - b["halfZ"] + (j + .5) * b["halfZ"] * 2 / n
                    sc.box(b["x"] + side * b["halfX"], y, z, .06, .75, .55, P["glass"])
        if b["use"] in ("shops", "general shop", "restaurant"):
            for side in (-1, 1):
                sc.box(b["x"], 2.9, b["z"] + side * (b["halfZ"] + .6), b["halfX"] - .5, .07, .6, P["shirt"])
    for x, z in [(-664.0 - 0, zz) for zz in range(-60, 105, 22)] + [(xx, -.2) for xx in range(-795, -600, 24)]:
        sc.box(x, 2.3, z, .06, 2.3, .06, P["door"]); sc.box(x, 4.6, z, .22, .2, .22, P["hat"])
    # Trees keep off roads and out of the city.
    for _ in range(420):
        x, z = rng.uniform(-575, 60), rng.uniform(-150, 200)
        near = min(L.seg_point((x, z), L.NODES[a], L.NODES[b])[0] for a, b, _ in L.EDGES)
        if near < 9 or (abs(x) < 34 and abs(z) < 26):
            continue
        r = rng.uniform(1.6, 2.8)
        sc.box(x, 1.2, z, .18, 1.2, .18, P["trunk"]); sc.ball(x, 2.4 + r * .8, z, r, P["tree"], .95, 5)
    # Farm: beds, cottage, fence.
    for i in range(3):
        for j in range(2):
            x, z = -3 + i * 3, -4 + j * 3
            sc.box(x, .12, z, 1.1, .12, 1.1, P["trunk"], top=P["soil"])
            for u in (-.6, 0, .6):
                for v in (-.6, 0, .6):
                    sc.ball(x + u, .42, z + v, .2, P["crop"] if (i + j) % 2 else P["hat"], 1.2, 4)
    sc.box(-9, 1.6, 7.5, 3.4, 1.6, 2.6, P["wall3"]); sc.gable(-9, 3.2, 7.5, 3.4, 2.6, 2.0, P["roof"], P["wall3"])
    sc.box(-8, 1.0, 4.88, .5, 1.0, .05, P["door"]); sc.box(-10.4, 1.6, 4.88, .5, .5, .05, P["glass"])
    for i in range(18):
        sc.box(-20, .55, -12 + i * 2, .07, .55, .07, P["trunk"])
    sc.box(-20, .8, 9, .04, .06, 15, P["trunk"]); sc.box(-20, .8, -10, .04, .06, 2, P["trunk"])
    for hx, hz, r, h in ((-330, 420, 170, 60), (-80, 430, 190, 75), (-620, 430, 200, 66), (-1000, 420, 180, 58), (140, 60, 90, 40), (-480, -380, 200, 55)):
        sc.ball(hx, -4, hz, r, P["hill"], h / r, 6)
    return sc


def raster(tris, cols, eye, look, fov, w, h):
    """z-buffered flat triangles; returns colour, depth, normal and world position images."""
    f = np.array(look, float) - eye
    f /= np.linalg.norm(f)
    r = np.cross([0, 1, 0], f); r /= np.linalg.norm(r)
    u = np.cross(f, r)
    T = np.asarray(tris, float)
    N = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])
    N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9)
    N[np.einsum("ij,ij->i", N, eye - T[:, 0]) < 0] *= -1
    rel = T - eye
    cam = np.stack([rel @ r, rel @ u, rel @ f], -1)
    foc = h / 2 / math.tan(math.radians(fov) / 2)
    zb = np.full((h, w), 1e9); idx = np.full((h, w), -1, np.int32)
    near = .25
    for t in range(len(T)):
        c = cam[t]
        if (c[:, 2] < near).all():
            continue
        poly = []
        for i in range(3):
            a, b = c[i], c[(i + 1) % 3]
            if a[2] >= near:
                poly.append(a)
            if (a[2] >= near) != (b[2] >= near):
                k = (near - a[2]) / (b[2] - a[2]); poly.append(a + (b - a) * k)
        P = [(w / 2 + p[0] / p[2] * foc, h / 2 - p[1] / p[2] * foc, 1 / p[2]) for p in poly]
        for i in range(1, len(P) - 1):
            (x0, y0, w0), (x1, y1, w1), (x2, y2, w2) = P[0], P[i], P[i + 1]
            ax, bx = max(0, int(min(x0, x1, x2))), min(w - 1, int(max(x0, x1, x2)) + 1)
            ay, by = max(0, int(min(y0, y1, y2))), min(h - 1, int(max(y0, y1, y2)) + 1)
            if ax > bx or ay > by:
                continue
            area = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0)
            if abs(area) < 1e-9:
                continue
            X, Y = np.meshgrid(np.arange(ax, bx + 1) + .5, np.arange(ay, by + 1) + .5)
            e1 = ((x2 - x1) * (Y - y1) - (y2 - y1) * (X - x1)) / area
            e2 = ((x0 - x2) * (Y - y2) - (y0 - y2) * (X - x2)) / area
            e3 = 1 - e1 - e2
            inside = (e1 >= -1e-6) & (e2 >= -1e-6) & (e3 >= -1e-6)
            if not inside.any():
                continue
            z = 1 / np.maximum(e1 * w0 + e2 * w1 + e3 * w2, 1e-9)
            sub = zb[ay:by + 1, ax:bx + 1]
            hit = inside & (z < sub)
            sub[hit] = z[hit]
            idx[ay:by + 1, ax:bx + 1][hit] = t
    yy, xx = np.mgrid[0:h, 0:w]
    ray = f + ((xx + .5 - w / 2) / foc)[..., None] * r + (-(yy + .5 - h / 2) / foc)[..., None] * u
    pos = eye + ray * zb[..., None]
    return idx, zb, N, pos, ray


def shadow(tris, pos, sun, centre, size=130.0, res=1500):
    """Orthographic depth from the sun around the subject; 1 where the sun reaches."""
    d = np.array(sun, float); d /= np.linalg.norm(d)
    r = np.cross([0, 1, 0], d); r /= np.linalg.norm(r)
    u = np.cross(d, r)
    T = np.asarray(tris, float) - centre
    s = np.stack([(T @ r / size + .5) * res, (T @ u / size + .5) * res, T @ d], -1)
    keep = (s[..., 0].max(1) > 0) & (s[..., 0].min(1) < res) & (s[..., 1].max(1) > 0) & (s[..., 1].min(1) < res)
    zb = np.full((res, res), -1e9)
    for a, b, c in s[keep]:
        ax, bx = max(0, int(min(a[0], b[0], c[0]))), min(res - 1, int(max(a[0], b[0], c[0])) + 1)
        ay, by = max(0, int(min(a[1], b[1], c[1]))), min(res - 1, int(max(a[1], b[1], c[1])) + 1)
        area = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if ax > bx or ay > by or abs(area) < 1e-6:
            continue
        X, Y = np.meshgrid(np.arange(ax, bx + 1) + .5, np.arange(ay, by + 1) + .5)
        e1 = ((c[0] - b[0]) * (Y - b[1]) - (c[1] - b[1]) * (X - b[0])) / area
        e2 = ((a[0] - c[0]) * (Y - c[1]) - (a[1] - c[1]) * (X - c[0])) / area
        e3 = 1 - e1 - e2
        ins = (e1 >= 0) & (e2 >= 0) & (e3 >= 0)
        z = np.where(ins, e1 * a[2] + e2 * b[2] + e3 * c[2], -1e9)
        sub = zb[ay:by + 1, ax:bx + 1]
        np.maximum(sub, z, out=sub)
    p = pos - centre
    x = np.nan_to_num((p @ r / size + .5) * res, nan=-1, posinf=-1, neginf=-1)
    y = np.nan_to_num((p @ u / size + .5) * res, nan=-1, posinf=-1, neginf=-1)
    ins = (x >= 0) & (x < res) & (y >= 0) & (y < res)
    xi, yi = np.clip(x, 0, res - 1).astype(int), np.clip(y, 0, res - 1).astype(int)
    return np.where(ins, (zb[yi, xi] < p @ d + .22), True).astype(float)


def shade(look, geo, tris, cols, eye, sun, centre):
    S = LOOKS[look]
    idx, zb, N, pos, ray = geo
    h, w = idx.shape
    d = np.array(sun, float); d /= np.linalg.norm(d)
    hit = idx >= 0
    n = np.where(hit[..., None], N[idx], 0)
    base = np.where(hit[..., None], np.asarray(cols)[idx], 0)
    lam = np.clip(n @ d, 0, 1) * shadow(tris, pos, sun, centre)
    rng = np.random.default_rng(1)
    if look == "a":
        lam = np.asarray(Image.fromarray((lam * 255).astype("uint8")).filter(ImageFilter.GaussianBlur(1.6 * SS)), float) / 255
        # Broad brush mottling in screen space stands in for hand-painted albedo.
        grain = np.zeros((h, w))
        for cell, amp in ((46, .5), (17, .32), (7, .18)):
            g = Image.fromarray((rng.random((h // cell + 2, (w // (cell * 2)) + 2)) * 255).astype("uint8"))
            grain += amp * np.asarray(g.resize((w, h), Image.BICUBIC), float) / 255
        base = base * (.80 + .42 * grain)[..., None]
        height = np.clip(np.nan_to_num(pos[..., 1]) / 9, 0, 1)
        base = base * (.90 + .16 * height)[..., None]
    else:
        lam = np.where(lam > .55, 1.0, np.where(lam > .12, .62, 0.0))
    light = np.array(S["shade"]) + lam[..., None] * (np.array(S["sun"]) * 1.18 - np.array(S["shade"]) * .35)
    col = base * light
    up = ray[..., 1] / np.linalg.norm(ray, axis=-1)
    k = np.clip(up / .42, 0, 1)[..., None] ** .75
    if look == "b":
        k = np.floor(k * 7) / 7
    sky = (np.array(S["low"]) ** 2.2) * (1 - k) + (np.array(S["top"]) ** 2.2) * k
    fog = np.where(hit, 1 - np.exp(-(np.minimum(zb, 1e4) / S["fog"]) ** 1.5), 1)[..., None]
    out = np.where(hit[..., None], col * (1 - fog) + (np.array(S["low"]) ** 2.2) * fog * .96, sky)
    if look == "b":
        lz = np.log(np.minimum(zb, 900))
        edge = np.zeros((h, w), bool)
        for ax, sh in ((0, 1), (1, 1)):
            edge |= (np.abs(np.roll(lz, sh, ax) - lz) > .045) & (np.minimum(np.roll(zb, sh, ax), zb) < 160)
            edge |= (np.linalg.norm(np.roll(n, sh, ax) - n, axis=-1) > .7) & (zb < 70)
            edge |= (np.abs(np.roll(base, sh, ax) - base).sum(-1) > .25) & (zb < 60)
        e = Image.fromarray((edge * 255).astype("uint8")).filter(ImageFilter.MaxFilter(3))
        e = np.asarray(e, float)[..., None] / 255 * .9
        out = out * (1 - e) + np.array([.018, .012, .035]) * e
    im = Image.fromarray((np.clip(out, 0, 1) ** (1 / 2.2) * 255).astype("uint8"))
    return im.resize((w // SS, h // SS), Image.LANCZOS)


def behind(x, z, yaw, back, up, pitch, side=0.0):
    s, c = math.sin(math.radians(yaw)), math.cos(math.radians(yaw))
    eye = np.array([x - s * back + c * side, up, z - c * back - s * side])
    d = np.array([s * math.cos(math.radians(pitch)), -math.sin(math.radians(pitch)), c * math.cos(math.radians(pitch))])
    return eye, eye + d


def shots(P):
    base = world(P)

    def scene(extra):
        sc = Scene(); sc.tri = list(base.tri); sc.col = list(base.col); extra(sc)
        return sc
    farm = scene(lambda s: (person(s, -2.2, -7.2, -58, P), pickup(s, -14.5, -3.5, -70, P)))
    yield "farm", farm, *behind(-2.2, -7.2, -50, 5.0, 2.75, 12, .7), 50, (-.62, .52, -.45), (-6, 0, 0)

    def ride(s):
        pickup(s, -711, -6.9, 90, P)
        pickup(s, -676, -3.1, 270, P, "cop", True)
        for x, z, y in ((-703, 2.6, 80), (-698, 2.9, 260), (-688, -10, 90), (-676, 2.7, 250)):
            person(s, x, z, y, P, hat=False)
    yield "city", scene(ride), *behind(-711, -6.9, 90, 7.4, 3.1, 9), 58, (-.74, .42, .50), (-700, 0, -3)


def one(job):
    look, want = job
    S = LOOKS[look]
    P = {k: rgb(v) for k, v in S["pal"].items()}
    for name, sc, eye, at, fov, sun, centre in shots(P):
        if name != want:
            continue
        geo = raster(sc.tri, sc.col, eye, at, fov, W * SS, H * SS)
        im = shade(look, geo, sc.tri, sc.col, eye, sun, np.array(centre, float))
        im.save(os.path.join(L.OUT, "images", f"look-{look}-{name}.png"), optimize=True)
        return f"{look} {name} {len(sc.tri)} triangles"


if __name__ == "__main__":
    with Pool(4) as pool:
        for line in pool.imap_unordered(one, [(k, n) for k in LOOKS for n in ("farm", "city")]):
            print(line)
