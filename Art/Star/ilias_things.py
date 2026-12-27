"""Ilias, third step: hair, cap, scarf, boots, gloves and the lamp rack on his back."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *
from shapes import *
import numpy as np, bmesh, random
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
OUT = sys.argv[sys.argv.index('--') + 1]; bpy.ops.wm.open_mainfile(filepath=os.path.abspath(OUT + '/ilias_2_dress.blend')); random.seed(7); WOOD, ROPE, BRASS, IRON, GLASS, LEATHER = materials(); rng = np.random.default_rng(7)
body = bpy.data.objects['Body']; coat = bpy.data.objects['Coat']; rig = bpy.data.objects['Rig']; keys = body.data.shape_keys.key_blocks; P = np.array([k.co for k in keys['Basis'].data]); D = {k.name: np.array([x.co for x in k.data]) - P for k in keys if k.name != 'Basis'}
faces = [list(p.vertices) for p in body.data.polygons]; skin = BVHTree.FromPolygons([Vector(p) for p in P], faces); kd = KDTree(len(P)); [kd.insert(p, i) for i, p in enumerate(P)]; kd.balance()
cv = [v.co.copy() for v in coat.data.vertices]; cloth = BVHTree.FromPolygons(cv, [list(p.vertices) for p in coat.data.polygons])
def hold(o, weights):
    """weights: one bone name, or a function from a point to {bone: weight}"""
    o.parent = rig; groups = {}
    for v in o.data.vertices:
        for b, w in ({weights: 1.} if isinstance(weights, str) else weights(v.co)).items():
            if w > .003: groups.setdefault(b, o.vertex_groups.new(name=b) if b not in groups else None); groups[b].add([v.index], w, 'REPLACE')
    m = o.modifiers.new('Armature', 'ARMATURE'); m.object = rig; return o
def follow(o, roots):
    """Hair that grows on the face goes where the skin under its root goes."""
    o.shape_key_add(name='Basis'); C = np.array([v.co for v in o.data.vertices]); near = {}
    for r in set(roots): q = kd.find_n(Vector(r), 5); w = np.array([1 / (d + .002) for _, _, d in q]); near[r] = ([i for _, i, _ in q], w / w.sum())
    for n, d in D.items():
        move = {r: (d[i] * w[:, None]).sum(0) for r, (i, w) in near.items()}
        if max(np.linalg.norm(m) for m in move.values()) < 4e-4: continue
        k = o.shape_key_add(name=n, from_mix=False); k.data.foreach_set('co', (C + np.array([move[r] for r in roots])).ravel()); k.slider_min = -1; k.slider_max = 1.5
def on_face(x, z, out=.0):
    h = skin.ray_cast(Vector((x, -.6, z)), Vector((0, 1, 0))); return h[0] + h[1] * out, h[1]
WHITE = mat('Hair', (.62, .60, .55), .75)

# ---- moustache: thick wet locks that fall over the mouth
s = Shape()
def lock(s, a, n, d1, d2, length, r, bend, sides=6, steps=8, flat=.62):
    """One lock: leaves the skin along n and d1, ends along d2."""
    a = Vector(a); root = tuple(a); path = [a - n * r * .6]; p = a.copy(); 
    for i in range(1, steps + 1):
        t = i / steps; d = (n * (1 - t) ** 3 * .9 + d1 * (1 - t) + d2 * t + bend * math.sin(t * math.pi)).normalized(); p = p + d * length / steps; path.append(p.copy())
    s.tube(path, lambda t: r * (.55 + .75 * math.sin(min(1, t * 1.5 + .22) * math.pi * .62)) * (1 - t ** 2.2) + .0004, sides, flat, root, up=n)
top = 1.588
for side in (1, -1):
    for layer in range(3):
        for i in range(11):
            u = (i + .5 * (layer % 2)) / 10.5; x = side * (.004 + .050 * u); z = top - .004 - .010 * u - .0065 * (2 - layer); a, n = on_face(x, z, -.001); down = Vector((side * (.25 + .65 * u), -.15, -1.0 + .25 * u)).normalized(); out = Vector((side * (.8 + .5 * u), -.35, -.35)).normalized()
            lock(s, a, n, out * .8, down, (.052 + .040 * u ** 1.4) * random.uniform(.88, 1.12), .0100 * random.uniform(.85, 1.15) * (1 - .25 * u), Vector((side * .25 * u, -.25, .15 * u)))
hair = s.make('Moustache', WHITE); follow(hair, s.root); hold(hair, 'Head')
# ---- brows
s = Shape()
for side in (1, -1):
    for layer in range(2):
        for i in range(10):
            u = i / 9; x = side * (.016 + .074 * u); z = 1.738 + .012 * math.sin(u * 2.6) - .018 * u + .007 * layer; a, n = on_face(x, z, -.001); d = Vector((side * 1., -.25, .55 - 1.25 * u)).normalized(); lock(s, a, n, d * .9, Vector((side * .8, -.25, .1 - 1.1 * u)).normalized(), .046 * random.uniform(.85, 1.25), .0092, Vector((0, -.15, .2)))
hair = s.make('Brows', WHITE); follow(hair, s.root); hold(hair, 'Head')
# ---- what is left of his hair: tufts over the ears and at the neck
s = Shape(); band = 1.80; tilt = lambda y: band + .10 * (y + .02) * -1
for k in range(190):
    a = math.radians(random.uniform(50, 310)); d = Vector((math.sin(a), -math.cos(a), 0)); z = random.uniform(1.655, 1.80); h = skin.ray_cast(Vector((0, .0, z)) + d * .6, -d)
    if h[0] is None: continue
    if abs(h[0].x) > .148 or .12 < abs(h[0].x) and z < 1.735 and -.05 < h[0].y < .035: continue
    n = h[1]; back = Vector((d.x * .5, .5, -.75)).normalized(); lock(s, h[0], n, (n * .5 + back).normalized(), (back + Vector((0, 0, -.2)) + n * random.uniform(.0, .5)).normalized(), random.uniform(.045, .085), random.uniform(.008, .013), n * .2 + Vector((0, 0, random.uniform(-.1, .25))))
hold(s.make('Tufts', WHITE), 'Head')

# ---- cap: eight panels, wide and heavy, fallen to one side
ring = []
for j in range(48):
    a = 2 * math.pi * j / 48; d = Vector((math.sin(a), -math.cos(a), 0)); z = 1.822 - .22 * (math.cos(a) * -.15) - .012; h = skin.ray_cast(Vector((0, -.01, z)) + d * .6, -d); ring.append(h[0] + d * .010)
cen = sum(ring, Vector()) / 48; prof = [(.97, -.034), (1.015, -.030), (1.025, .012), (1.06, .022), (1.24, .034), (1.36, .056), (1.36, .080), (1.24, .104), (1.0, .122), (.72, .134), (.40, .141), (.14, .143), (.02, .142)]
rows = []
for k, (r, h) in enumerate(prof):
    row = []
    for j, p in enumerate(ring):
        a = 2 * math.pi * j / 48; q = cen + (p - cen) * r; seam = abs(math.sin(a * 4)) ** .5; w = min(1, max(0, (h - .02) / .05)); q.z += h * (1 - .22 * w * (-math.cos(a) * .5 + .5) * 1.3) - .030 * w * math.sin(a) * r - .004 * (1 - seam) * w; q += (p - cen).normalized() * (-.006 * (1 - seam) * w + .010 * w * math.sin(a * 3 + 1.1) * (r > .6) + .006 * w * math.sin(a * 7 + .4) * (r > 1.1)); q.x -= .028 * w; q.y += .014 * w
        if h <= .012: g_ = Vector((p.x - cen.x, p.y - cen.y, 0)).normalized(); t_ = skin.ray_cast(Vector((cen.x, cen.y, q.z)) + g_ * .6, -g_); q = Vector((t_[0].x, t_[0].y, q.z)) + g_ * (.011 + .004 * (k > 0)) if t_[0] else q
        row.append(q)
    rows.append(row)
s = Shape(); s.grid(rows, True, False); s.tube([rows[-1][0].lerp(rows[-1][24], .5) + Vector((0, 0, z)) for z in (-.004, .004, .010, .013)], lambda t: .016 * math.sqrt(max(0, 1 - (t * .98) ** 3)), 12)
cap = s.make('Cap', mat('Cap', (.15, .12, .10), .9), sub=1); hold(cap, 'Head')
s = Shape(); rows = []
for k in range(7):
    t = k / 6; row = []
    for j in range(25):
        a = math.radians(-62 + 124 * j / 24); p = ring[0]; d = Vector((math.sin(a), -math.cos(a), 0)); z0 = 1.822 - .030 * abs(math.sin(a)) ** 2; h = skin.ray_cast(Vector((0, -.01, z0)) + d * .6, -d); reach = .078 * math.cos(math.radians(-62 + 124 * j / 24) * 1.35) ** .7 if j not in (0, 24) else 0; q = h[0] + d * (.006 + reach * t); q.z = 1.822 - .026 * t * t - .030 * abs(math.sin(a)) ** 2 * (1 + .3 * t); row.append(q)
    rows.append(row)
s.grid(rows, False, False); brim = s.make('Brim', mat('Cap', (.15, .12, .10), .9)); m = brim.modifiers.new('so', 'SOLIDIFY'); m.thickness = .008; active(brim); bpy.ops.object.modifier_apply(modifier='so'); m = brim.modifiers.new('sb', 'SUBSURF'); m.levels = 1; bpy.ops.object.modifier_apply(modifier='sb'); hold(brim, 'Head')

# ---- scarf: twice around the neck, one end in front and one down his back
s = Shape(); path = []; nk = Vector((0, .012, 1.455))
for i in range(66):
    t = i / 65; a = math.radians(-150 + 700 * t); r = .098 + .018 * math.sin(t * 9) + .012 * t; path.append(nk + Vector((math.sin(a) * r * 1.02, -math.cos(a) * r * 1.02 - .012, -.022 + .044 * abs(((t * 2 + .2) % 2) - 1) + .008 * math.sin(a * 2.0) - .016 * -math.cos(a) * -1)))
s.tube(path, lambda t: .034 + .004 * math.sin(t * 40), 14, .72, up=Vector((0, 0, 1)), u=1, v=14)
def tail(x, y0, side, length, back):
    pts = []
    for i in range(16):
        t = i / 15; z = 1.445 - length * t; o_ = Vector((x + side * .035 * t, .9 if back else -.9, z)); h = cloth.ray_cast(o_, Vector((0, -1 if back else 1, 0))); hb = skin.ray_cast(o_, Vector((0, -1 if back else 1, 0))); y = [q[0].y for q in (h, hb) if q[0]]; y = (max(y) if back else min(y)) if y else y0; pts.append(Vector((o_.x, y + (.020 if back else -.020), z)))
    for _ in range(3): pts = [pts[0]] + [(pts[i - 1] + pts[i] * 2 + pts[i + 1]) / 4 for i in range(1, 15)] + [pts[15]]
    return pts
front, rear = tail(.050, -.15, 1, .40, False), tail(-.045, .12, -1, .62, True)
for pts, up in ((front, Vector((0, 1, 0))), (rear, Vector((0, 1, 0)))):
    s.tube(pts, lambda t: .046 + .006 * t + .003 * math.sin(t * 17), 12, .26, up=up, u=1, v=10)
    e = pts[-1]
    for j in range(9): x = (j / 8 - .5) * .092; s.tube([e + Vector((x, 0, .006)), e + Vector((x * 1.1 + random.uniform(-.004, .004), 0, -.018)), e + Vector((x * 1.2 + random.uniform(-.01, .01), random.uniform(-.004, .004), -.044))], lambda t: .0042 * (1 - .4 * t), 5)
scarf = s.make('Scarf', mat('Scarf', (.52, .16, .05), .95))
active(rig); bpy.ops.object.mode_set(mode='EDIT'); eb = rig.data.edit_bones
def chain(n, pts, par, cuts):
    for k in range(len(cuts) - 1): e = eb.new(f'{n}{k + 1}'); e.head = pts[cuts[k]]; e.tail = pts[cuts[k + 1]]; e.parent = eb[par]; par = f'{n}{k + 1}'
chain('ScarfF', front, 'Chest', (1, 8, 15)); chain('ScarfB', rear, 'Chest', (1, 6, 11, 15))
# the rack: a yoke of ash wood that bends over his head and carries the lamps
back = Vector((0, .20, 1.10)); RX = [Vector((0, .215, 1.02)), Vector((0, .235, 1.42)), Vector((0, .25, 1.80)), Vector((0, .16, 2.14)), Vector((0, -.12, 2.33)), Vector((0, -.42, 2.30)), Vector((0, -.60, 2.17))]
e = eb.new('Rack1'); e.head = RX[0]; e.tail = RX[2]; e.parent = eb['Chest']; e = eb.new('Rack2'); e.head = RX[2]; e.tail = RX[4]; e.parent = eb['Rack1']; e = eb.new('Rack3'); e.head = RX[4]; e.tail = RX[6]; e.parent = eb['Rack2']
bpy.ops.object.mode_set(mode='OBJECT')
def scarf_w(p):
    if p.z > 1.425 or (abs(p.x) > .16): h = .45 * ss(1.43, 1.50, p.z); return {'Neck': 1 - h, 'Head': h}
    top = ss(1.36, 1.43, p.z)
    if p.y < 0: k = ss(1.30, 1.18, p.z); return {'Neck': top, 'ScarfF1': (1 - top) * (1 - k), 'ScarfF2': (1 - top) * k}
    k = ss(1.28, 1.17, p.z); k2 = ss(1.07, .97, p.z); return {'Neck': top, 'ScarfB1': (1 - top) * (1 - k), 'ScarfB2': (1 - top) * k * (1 - k2), 'ScarfB3': (1 - top) * k * k2}
hold(scarf, scarf_w)
bow = spline(RX, 44); s = Shape(); s.tube([p + Vector((.004 * math.sin(i * .9), 0, .003 * math.sin(i * 1.7))) for i, p in enumerate(bow)], lambda t: .021 - .011 * t + .002 * math.sin(t * 31), 10, v=6)
# frame on the back
for x in (-.13, .13): s.tube([Vector((x * (1 + .1 * math.sin(t * 3)), .205 + .01 * math.sin(t * 5), .92 + .55 * t)) for t in np.linspace(0, 1, 9)], lambda t: .015 - .003 * abs(t - .5), 9, v=4)
for z, w in ((.99, .19), (1.20, .18), (1.44, .17)): s.tube([Vector((x * w, .215 + .006 * math.cos(x * 3), z + .008 * math.sin(x * 4))) for x in np.linspace(-1, 1, 9)], .0125, 8, v=3)
ARMS = {'A': (Vector((0, .25, 1.78)), Vector((-.20, .24, 1.95)), Vector((-.40, .20, 1.93))), 'B': (Vector((0, .225, 1.98)), Vector((.18, .20, 2.12)), Vector((.40, .14, 2.10))), 'C': (Vector((0, .02, 2.27)), Vector((-.14, -.02, 2.36)), Vector((-.31, -.08, 2.33)))}
for a in ARMS.values(): s.tube(spline(list(a), 14), lambda t: .013 - .006 * t, 8, v=3)
rack_w = lambda p: (lambda k, j: {'Rack1': 1 - k, 'Rack2': k * (1 - j), 'Rack3': k * j})(ss(1.75, 2.05, p.z) if p.y > -.05 else 1., ss(.05, -.25, p.y) if p.z > 2 else 0.)
rack = s.make('Rack', WOOD); hold(rack, rack_w)
s = Shape()
for z, w in ((.99, .13), (1.20, .13), (1.44, .13)):
    for x in (-w, w): wind(s, (x, .21, z), (1, 0, .8), .024, 4)
for p, ax in ((RX[1], (0, .1, 1)), (Vector((0, .25, 1.78)), (0, 0, 1)), (Vector((0, .225, 1.98)), (0, -.4, 1)), (Vector((0, .02, 2.27)), (0, -1, .5)), (RX[6] + Vector((0, .03, .02)), (0, -1, -.7))): wind(s, p, ax, .021, 5)
hold(s.make('Lashings', ROPE), rack_w)
# straps of the pack over the coat
s = Shape()
for sd in (1, -1):
    pts = []
    for t in np.linspace(0, 1, 26):
        a = math.pi * (-.12 + 1.42 * t); o_ = Vector((sd * (.120 + .055 * max(0, -math.sin(a)) + .03 * max(0, t - .55)), .02, 1.27)); d = Vector((sd * .55 * max(0, -math.sin(a)) , math.cos(a), math.sin(a))).normalized(); hs = [q[0] for q in (cloth.ray_cast(o_, d), skin.ray_cast(o_, d)) if q[0] is not None and (q[0] - o_).length < .3]; pts.append((max(hs, key=lambda q: (q - o_).length) if hs else o_ + d * .15) + d * .016)
    for _ in range(4): pts = [pts[0]] + [(pts[i - 1] + pts[i] * 2 + pts[i + 1]) / 4 for i in range(1, len(pts) - 1)] + [pts[-1]]
    s.tube(pts, .022, 8, .28, up=Vector((0, 1, 0)), v=8)
strap = s.make('Straps', LEATHER); hold(strap, 'Chest')

# ---- what a coat gathers in forty years: piping, buttons, pockets, patches
ckd = KDTree(len(cv)); [ckd.insert(p, i) for i, p in enumerate(cv)]; ckd.balance(); cw = [{coat.vertex_groups[g.group].name: g.weight for g in v.groups} for v in coat.data.vertices]
def coat_w(p):
    out = {}; q = ckd.find_n(p, 3); t = sum(1 / (d + .003) for *_, d in q)
    for _, i, d in q:
        for b, w in cw[i].items(): out[b] = out.get(b, 0) + w / (d + .003) / t
    return out
bm = bmesh.new(); bm.from_mesh(coat.data); left = {e for e in bm.edges if e.is_boundary}; s = Shape(); edge_front = []
while left:
    e = left.pop(); a = [e.verts[0], e.verts[1]]
    for back_ in (False, True):
        while True:
            n = next((x for x in a[-1].link_edges if x in left), None)
            if n is None: break
            left.discard(n); a.append(n.other_vert(a[-1]))
        a.reverse()
    pts = [v.co.copy() for v in a][::2]
    if len(pts) > 6: s.tube(pts, .0052, 6, caps=False, v=len(pts)); edge_front.append(pts)
bm.free(); TRIM = mat('Trim', (.05, .06, .065), .9); hold(s.make('Piping', TRIM), coat_w)
s = Shape(); long = max(edge_front, key=len)
for sd in (1, -1):
    for z in (1.27, 1.16, 1.05, .94):
        c = [p for p in long if p.x * sd > 0 and abs(p.z - z) < .03 and p.y < -.05 and p.z < 1.33]
        if not c: continue
        p = min(c, key=lambda p: abs(p.z - z)) + Vector((sd * .020, 0, 0)); h = cloth.find_nearest(p); n = h[1] if h[1].y < 0 else -h[1]; R = n.to_track_quat('Z', 'Y').to_matrix(); s.turn(h[0] + n * .003, [(.0, .0045), (.005, .0035), (.007, .006), (.0125, .006), (.0135, .002), (.012, -.003)], 14, R)
hold(s.make('Buttons', BRASS), coat_w)
def sheet(s, st, c, d, w, h_, off, nx=9, ny=9, warp=.0, stitch=True):
    """A piece of cloth laid on the coat: seen from the direction d, w wide and h_ high."""
    d = Vector(d).normalized(); x = Vector((0, 0, 1)).cross(d).normalized(); y = d.cross(x); G = []
    for j in range(ny):
        row = []
        for i in range(nx):
            u, v = i / (nx - 1) * 2 - 1, j / (ny - 1) * 2 - 1; k = 1 + warp * math.sin(u * 3 + v * 2.2); q = Vector(c) + x * u * w / 2 * k + y * v * h_ / 2 * (1 + warp * math.cos(v * 2.7 - u)); r = cloth.ray_cast(q + d * .35, -d); hit = r[0] if r[0] is not None and (r[0] - q).length < .12 else (row[-1] if row else q); e_ = max(abs(u), abs(v)); row.append(hit + d * (off * (1 - e_ ** 10 * .75)))
        G.append(row)
    s.grid(G, False, False, u=w * 10, v=h_ * 10)
    if stitch:
        rim_ = G[0][:-1] + [r[-1] for r in G[:-1]] + G[-1][:0:-1] + [r[0] for r in G[:0:-1]]
        for a, b in zip(rim_, rim_[1:] + rim_[:1]):
            m_ = (a + b) / 2; t = (sum(rim_, Vector()) / len(rim_) - m_).normalized(); st.tube([m_ - t * .007 + d * .0005, m_ + d * .0035, m_ + t * .009 + d * .0035], .0016, 5)
s, st, fl = Shape(), Shape(), Shape()
for sd in (1, -1): sheet(s, st, (sd * .17, -.10, .80), (sd * .75, -1, 0), .125, .135, .010); sheet(fl, st, (sd * .17, -.10, .872), (sd * .75, -1, 0), .138, .045, .017, stitch=False)
hold(s.make('Pockets', bpy.data.materials['Coat']), coat_w); hold(fl.make('Flaps', TRIM), coat_w)
A, B_ = Shape(), Shape(); sheet(A, st, (.285, .10, 1.17), (.55, 1, .15), .085, .095, .006, warp=.10); sheet(B_, st, (-.13, -.14, .62), (-.55, -1, 0), .11, .10, .006, warp=.13); sheet(A, st, (-.10, .20, .66), (-.35, 1, 0), .12, .13, .006, warp=.09)
hold(A.make('Patch A', mat('PatchA', (.42, .30, .13), .95)), coat_w); hold(B_.make('Patch B', mat('PatchB', (.30, .09, .07), .95)), coat_w); hold(st.make('Stitches', mat('Thread', (.62, .52, .34), .9)), coat_w)

# ---- boots: laced, too large, the toes turned up
s, so, la = Shape(), Shape(), Shape()
for sd in (1, -1):
    ank = Vector((.103 * sd, .012, .10)); yaw = math.radians(14) * sd
    F = lambda x, y, z: Vector((ank.x + x * math.cos(yaw) - y * math.sin(yaw), ank.y + x * math.sin(yaw) + y * math.cos(yaw), z))
    shaft = [(.076, .080, .275, 0), (.080, .084, .262, 0), (.070, .074, .245, 0), (.062, .066, .20, .004), (.058, .064, .155, .002), (.058, .072, .120, -.006)]
    rows = [[F(rx * math.sin(a), cy - ry * math.cos(a), z - (.012 * math.cos(a) if k < 2 else 0)) for a in np.linspace(0, 2 * math.pi, 24, endpoint=False)] for k, (rx, ry, z, cy) in enumerate(shaft)]
    foot = [(.062, .098, .095, -.030), (.068, .130, .070, -.058), (.074, .150, .046, -.074), (.075, .154, .024, -.078)]
    for rx, ry, z, cy in foot: rows.append([F((rx * (1.0 + .10 * math.cos(a) * (1 if math.cos(a) > 0 else .9))) * math.sin(a), cy - ry * math.cos(a), z + (.030 * max(0, math.cos(a)) ** 2 * (1 if z > .06 else .65)) ) for a in np.linspace(0, 2 * math.pi, 24, endpoint=False)])
    s.grid(rows, True, False, u=1, v=1); q = rows[-1]; c = sum(q, Vector()) / 24
    so.grid([[c + (p - c) * k + Vector((0, 0, dz)) for p in q] for k, dz in ((1.0, .006), (1.07, .004), (1.08, -.006), (1.07, -.017), (.98, -.020))]); so.grid([[F(.056 * k * math.sin(a), .014 - .054 * k * math.cos(a), z) for a in np.linspace(0, 2 * math.pi, 24, endpoint=False)] for k, z in ((1., .012), (1.02, -.004), (1.0, -.030))])
    for k in range(5):
        z = .115 + .027 * k; y = -.075 - .016 * max(0, 2 - k) ; la.tube([F(-.026, y + .008, z), F(0, y - .007, z + .010), F(.026, y + .008, z + .020)], .0042, 6); la.tube([F(.026, y + .008, z), F(0, y - .009, z + .010), F(-.026, y + .008, z + .020)], .0042, 6)
    for k in (-1, 1): la.tube([F(0, -.082, .250), F(.03 * k, -.100, .262), F(.044 * k, -.106, .240), F(.018 * k, -.092, .238)], .0042, 6); la.tube([F(0, -.084, .250), F(.018 * k, -.10, .22), F(.024 * k, -.10, .185)], .0040, 6)
def boot_w(p): n = 'L' if p.x > 0 else 'R'; k = ss(.14, .10, p.z); t = ss(-.10, -.15, p.y) * k; return {'LowerLeg' + n: 1 - k, 'Foot' + n: k * (1 - t), 'Toe' + n: k * t}
o = s.make('Boots', mat('Boot', (.10, .058, .035), .5), sub=1); hold(o, boot_w); hold(so.make('Soles', IRON, bevel=.003), boot_w); hold(la.make('Laces', ROPE), boot_w)

# ---- fingerless gloves, from the skin of the hand
fs = np.zeros(len(faces), int); body.data.attributes['.sculpt_face_set'].data.foreach_get('value', fs); me = body.data
bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table(); dv = bm.verts.layers.deform.verify(); gone = [f for i, f in enumerate(bm.faces) if fs[i] not in (273, 277, 278, 280, 281, 285, 359) and not (fs[i] == 262 and P[faces[i]][:, 2].mean() < .99)]; bmesh.ops.delete(bm, geom=gone, context='FACES'); bm.normal_update()
for v in bm.verts: v.co += v.normal * .0045
m2 = bpy.data.meshes.new('Gloves'); bm.to_mesh(m2); bm.free(); g = bpy.data.objects.new('Gloves', m2); bpy.context.scene.collection.objects.link(g)
for vg in body.vertex_groups: g.vertex_groups.new(name=vg.name)
m2.materials.clear(); m2.materials.append(mat('Glove', (.20, .19, .15), .95)); active(g); m = g.modifiers.new('so', 'SOLIDIFY'); m.thickness = .005; m.offset = -.4; bpy.ops.object.modifier_apply(modifier='so'); g.parent = rig; m = g.modifiers.new('Armature', 'ARMATURE'); m.object = rig
# ---- only the head and hands of the skin are ever seen
bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table(); keep = set(np.where((P[:, 2] > 1.385) & (P[:, 2] < 1.868 - .22 * (P[:, 1] + .02)) & (np.abs(P[:, 0]) < .16) | (np.abs(P[:, 0]) > .33) & (P[:, 2] < 1.0))[0]); bmesh.ops.delete(bm, geom=[f for i, f in enumerate(bm.faces) if not all(v in keep for v in faces[i])], context='FACES'); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS'); bm.to_mesh(me); bm.free()

# ---- eyes with an iris
for n in 'LR':
    e = bpy.data.objects['Eye' + n]; em = e.data; em.materials.clear(); [em.materials.append(x) for x in (mat('EyeWhite', (.80, .74, .66), .15), mat('Iris', (.16, .26, .27), .1), mat('Pupil', (.004, .004, .004), .05))]
    for p in em.polygons: c = p.center; r = math.hypot(c.x, c.z); p.material_index = 0 if c.y > 0 or r > .0185 else 1 if r > .0078 else 2

# ---- lamps: each its own object, hanging from a point (its origin)
def end(k): return ARMS[k][2] - Vector((0, 0, .012))
lamp('1', RX[6] + Vector((0, 0, -.012)), 'bell'); lamp('2', end('C'), 'jar'); lamp('3', end('B'), 'house'); lamp('4', end('A'), 'round'); lamp('5', ARMS['B'][1] + Vector((.02, 0, -.012)), 'jar')
# ---- the pole
s = Shape(); s.tube([Vector((.004 * math.sin(z * 5), .003 * math.sin(z * 7), z)) for z in np.linspace(-1.05, 1.15, 26)], lambda t: .0155 - .003 * t, 10, v=16); pole = s.make('Pole', WOOD); s = Shape(); s.turn((0, 0, 1.13), [(.013, -.05), (.019, -.045), (.019, .0), (.012, .02), (.010, .06), (.0, .064)]); s.tube([Vector((0, 0, 1.17)), Vector((.03, 0, 1.24)), Vector((.075, 0, 1.25)), Vector((.095, 0, 1.21)), Vector((.08, 0, 1.18))], lambda t: .008 - .004 * t, 8); s.turn((0, 0, -1.05), [(.017, .08), (.021, .07), (.020, .0), (.006, -.03), (0, -.032)]); h = s.make('Pole end', BRASS); h.parent = pole; pole.location = (.62, -.05, 1.05)
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(OUT + '/ilias_3_things.blend')); print('TRIS', sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bpy.data.objects if o.type == 'MESH'), {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bpy.data.objects if o.type == 'MESH'})
