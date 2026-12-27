"""Shapes made of points: swept tubes, turned things, boards, windings, lamps. Shared by the people and the places."""
from common import *
import numpy as np, bmesh, random
def mat(name, c, r=.8, metal=0., glow=None):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Roughness'].default_value = r; b.inputs['Metallic'].default_value = metal
    if glow: b.inputs['Emission Color'].default_value = (*glow, 1); b.inputs['Emission Strength'].default_value = 6
    return m
class Shape:
    """Points and faces, with a grid of uv along and around for whatever is swept."""
    def __init__(s): s.v, s.f, s.uv, s.root = [], [], [], []
    def grid(s, rows, closed=True, caps=True, root=None, u=1., v=1.):
        """rows: list of rings with the same count"""
        n = len(rows[0]); b = len(s.v)
        for r in rows: s.v += [Vector(p) for p in r]
        s.root += [root] * (len(rows) * n); m = n if closed else n - 1; L = len(rows) - 1
        for i in range(L):
            for j in range(m):
                k = (j + 1) % n; s.f.append((b + i * n + j, b + i * n + k, b + (i + 1) * n + k, b + (i + 1) * n + j)); s.uv.append([(j / m * u, i / L * v), ((j + 1) / m * u, i / L * v), ((j + 1) / m * u, (i + 1) / L * v), (j / m * u, (i + 1) / L * v)])
        if caps and closed:
            for i, flip in ((0, True), (L, False)):
                c = sum((Vector(p) for p in rows[i]), Vector()) / n; q = len(s.v); s.v.append(c); s.root.append(root)
                for j in range(n): k = (j + 1) % n; a, d = b + i * n + j, b + i * n + k; s.f.append((d, a, q) if flip else (a, d, q)); s.uv.append([(.5, .5), (.6, .5), (.5, .6)])
    def tube(s, path, radius, sides=8, flat=1., root=None, up=Vector((0, 0, 1)), twist=0., u=1., v=1., caps=True):
        path = [Vector(p) for p in path]; rows = []; prev = None
        for i, p in enumerate(path):
            t = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized(); x = prev - t * prev.dot(t) if prev is not None else up.cross(t)
            if x.length < 1e-4: x = Vector((1, 0, 0)).cross(t)
            x.normalize(); prev = x; y = t.cross(x); r = radius(i / (len(path) - 1)) if callable(radius) else radius; rows.append([p + (x * math.cos(a) + y * math.sin(a) * flat) * r for a in (2 * math.pi * j / sides + twist * i for j in range(sides))])
        s.grid(rows, True, caps, root, u, v)
    def box(s, c, size, rot=None, bevel=0):
        c = Vector(c); h = [x / 2 for x in size]; R = rot or Matrix.Identity(3); q = [c + R @ Vector((x * h[0], y * h[1], z * h[2])) for z in (-1, 1) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; b = len(s.v); s.v += q; s.root += [None] * 8
        for f in ((3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)): s.f.append(tuple(b + i for i in f)); s.uv.append([(0, 0), (1, 0), (1, 1), (0, 1)])
    def turn(s, c, prof, sides=24, axis=Matrix.Identity(3), u=1., v=1.):
        """Turned on a wheel: prof is (radius, height)."""
        c = Vector(c); s.grid([[c + axis @ Vector((r * math.cos(a), r * math.sin(a), h)) for a in (2 * math.pi * j / sides for j in range(sides))] for r, h in prof], True, False, None, u, v)
    def make(s, name, m, bevel=0, sub=0, smooth=True):
        me = bpy.data.meshes.new(name); me.from_pydata([v[:] for v in s.v], [], s.f); uv = me.uv_layers.new(name='UVMap'); i = 0
        for f in s.uv:
            for q in f: uv.data[i].uv = q; i += 1
        me.materials.append(m); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6) if s.root.count(None) == len(s.root) else None; bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
        for p in me.polygons: p.use_smooth = smooth
        active(o)
        if bevel: b = o.modifiers.new('b', 'BEVEL'); b.width = bevel; b.segments = 2; b.limit_method = 'ANGLE'; b.harden_normals = True; bpy.ops.object.modifier_apply(modifier='b')
        if sub: b = o.modifiers.new('s', 'SUBSURF'); b.levels = sub; bpy.ops.object.modifier_apply(modifier='s')
        return o
def ss(a, b, x): t = min(1, max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t)
def spline(pts, n):
    out = []; q = [pts[0] * 2 - pts[1]] + pts + [pts[-1] * 2 - pts[-2]]
    for i in range(n):
        t = i / (n - 1) * (len(pts) - 1); k = min(int(t), len(pts) - 2); f = t - k; a, b, c, d = q[k:k + 4]; out.append(.5 * ((2 * b) + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f ** 3))
    return out
def wind(s, c, axis, r, turns, th=.0055):
    axis = Vector(axis).normalized(); x = axis.orthogonal().normalized(); y = axis.cross(x); s.tube([Vector(c) + (x * math.cos(a) + y * math.sin(a)) * r + axis * (a / (2 * math.pi) - turns / 2) * th * 1.9 for a in np.linspace(0, 2 * math.pi * turns, int(turns * 12))], th, 6, v=turns * 6)
def materials():
    """To be called once the file is open: what was made before is lost with the old file."""
    global WOOD, ROPE, BRASS, IRON, GLASS, LEATHER
    WOOD, ROPE, BRASS, IRON, GLASS, LEATHER = t = mat('Wood', (.20, .12, .07), .7), mat('Rope', (.36, .27, .16), .95), mat('Brass', (.55, .36, .13), .35, 1.), mat('Iron', (.06, .065, .07), .5, 1.), mat('Glass', (1., .62, .25), .2, 0, (1., .55, .18)), mat('Leather', (.13, .07, .04), .6)
    return t
def lamp(name, at, kind):
    f, g = Shape(), Shape()
    if kind == 'round':   # a storm lamp
        f.tube([Vector((.0, .0, -.0)), Vector((0, 0, -.05))], .003, 6); f.tube([Vector((math.sin(a) * .05, 0, -.10 + math.cos(a) * .05)) for a in np.linspace(-1.9, 1.9, 15)], .0032, 6); f.turn((0, 0, -.13), [(.0, .035), (.012, .034), (.016, .020), (.034, .010), (.036, .0), (.020, -.006)]); f.turn((0, 0, -.25), [(.026, .018), (.048, .012), (.052, .0), (.050, -.028), (.040, -.034), (0, -.034)])
        for a in range(4): f.tube([Vector((math.cos(a * 1.5708 + .78) * r, math.sin(a * 1.5708 + .78) * r, z)) for r, z in ((.030, -.135), (.050, -.165), (.053, -.20), (.046, -.238))], .0028, 6)
        g.turn((0, 0, -.19), [(.020, .052), (.036, .034), (.044, .0), (.036, -.034), (.024, -.050)])
    elif kind == 'house':  # a small house with windows, like the ones on the cliff
        f.tube([Vector((0, 0, 0)), Vector((0, 0, -.045))], .003, 6); f.box((0, 0, -.225), (.105, .105, .012)); f.box((0, 0, -.125), (.105, .105, .010)); [f.box((x * .046, y * .046, -.175), (.010, .010, .10)) for x in (-1, 1) for y in (-1, 1)]; [f.box((x, y, -.175), sz) for x, y, sz in ((.047, 0, (.005, .006, .10)), (-.047, 0, (.005, .006, .10)), (0, .047, (.006, .005, .10)), (0, -.047, (.006, .005, .10)))]; [f.box((x, y, -.172), sz) for x, y, sz in ((.047, 0, (.005, .09, .006)), (-.047, 0, (.005, .09, .006)), (0, .047, (.09, .005, .006)), (0, -.047, (.09, .005, .006)))]
        f.grid([[Vector((x * r, y * r, z)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for r, z in ((.066, -.122), (.066, -.116), (.012, -.050), (.012, -.042))]); f.box((.03, .0, -.075), (.016, .016, .04)); g.box((0, 0, -.175), (.082, .082, .094))
    elif kind == 'jar':  # a jam jar in a net
        f.tube([Vector((0, 0, 0)), Vector((0, 0, -.04))], .003, 6); f.turn((0, 0, -.075), [(0, .012), (.032, .012), (.034, .008), (.034, -.010), (.030, -.012)]); [f.tube([Vector((math.cos(a + z * k * 9) * r, math.sin(a + z * k * 9) * r, z)) for r, z in ((.006, -.036), (.036, -.075), (.047, -.12), (.047, -.17), (.030, -.198), (.004, -.200))], .0022, 5) for a in np.linspace(0, 6.283, 7)[:-1] for k in (1, -1)]
        g.turn((0, 0, -.14), [(.028, .056), (.034, .045), (.043, .030), (.044, -.035), (.036, -.052), (0, -.054)])
    elif kind == 'bell':  # an old ship's lamp with a wide hat
        f.tube([Vector((0, 0, 0)), Vector((0, 0, -.06))], .004, 6); f.turn((0, 0, -.12), [(0, .062), (.014, .060), (.018, .040), (.030, .028), (.085, .0), (.088, -.006), (.030, -.004)], 32); f.turn((0, 0, -.27), [(.040, .012), (.046, .004), (.046, -.012), (.030, -.022), (0, -.022)]); [f.tube([Vector((math.cos(a) * .046, math.sin(a) * .046, z)) for z in (-.125, -.265)], .003, 6) for a in np.linspace(0, 6.283, 7)[:-1]]; [f.turn((0, 0, z), [(.045, .003), (.049, 0), (.045, -.003)]) for z in (-.17, -.22)]; g.turn((0, 0, -.195), [(.028, .068), (.038, .050), (.040, .0), (.038, -.050), (.028, -.066)])
    o = f.make('Lamp ' + name, BRASS if kind != 'house' else IRON); gl = g.make('Light ' + name, GLASS); gl.parent = o; o.location = at
    return o
