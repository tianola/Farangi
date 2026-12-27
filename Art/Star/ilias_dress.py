"""Ilias, second step: bones, and clothes that hang by themselves. Every garment starts as the skin under it, let out, and falls as cloth over the body."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *
import numpy as np, bmesh, time
OUT = sys.argv[sys.argv.index('--') + 1]; bpy.ops.wm.open_mainfile(filepath=os.path.abspath(OUT + '/ilias_1_body.blend'))
FAST = '--fast' in sys.argv
body = bpy.data.objects['Body']; me = body.data; P = np.array([k.co for k in me.shape_keys.key_blocks['Basis'].data]); N = len(P)
fs = np.zeros(len(me.polygons), int); me.attributes['.sculpt_face_set'].data.foreach_get('value', fs); reg = {}
for i, p in enumerate(me.polygons):
    for v in p.vertices: reg.setdefault(int(fs[i]), set()).add(v)
L = lambda vs: [v for v in vs if P[v][0] > 0]
def between(a, b):
    A = set().union(*(reg[k] for k in a)); C = set().union(*(reg[k] for k in b)); return P[L(A & C)].mean(0)
def tip(k): q = P[L(reg[k])]; return q[np.argsort(q[:, 2])[:6]].mean(0)

# ---- bones
J = {}
J['hip'] = np.array([.088, .008, .905]); J['knee'] = between([256], [257]); J['ankle'] = between([257], [288]) if 257 in reg and reg[257] & reg[288] else np.array([.105, .02, .09]); J['ankle'][2] = max(J['ankle'][2], .085)
J['toe'] = P[L(reg[317])].mean(0); J['toe'][2] = .02; J['toeEnd'] = J['toe'] + np.array([.01, -.07, 0])
J['shoulder'] = np.array([.165, .022, 1.375]); J['elbow'] = between([263], [262]); J['wrist'] = between([262, 359], [273]); J['elbow'][1] += .006
arm = bpy.data.armatures.new('Ilias'); rig = bpy.data.objects.new('Rig', arm); bpy.context.scene.collection.objects.link(rig); active(rig); bpy.ops.object.mode_set(mode='EDIT'); eb = arm.edit_bones
def bone(n, a, b, par=None, deform=True, join=False):
    e = eb.new(n); e.head = Vector(a); e.tail = Vector(b); e.parent = eb[par] if par else None; e.use_deform = deform; return e
bone('Root', (0, 0, 0), (0, .15, 0), deform=False); bone('Hips', (0, .005, .93), (0, .005, 1.03), 'Root'); bone('Spine', (0, .008, 1.03), (0, .015, 1.17), 'Hips'); bone('Chest', (0, .015, 1.17), (0, .022, 1.40), 'Spine')
bone('Neck', (0, .022, 1.42), (0, .008, 1.515), 'Chest'); bone('Head', (0, .008, 1.515), (0, .008, 1.90), 'Neck')
FING = {'Index': (282, 283, 278), 'Middle': (272, 279, 277), 'Ring': (275, 274, 280), 'Pinky': (276, 286, 281)}
def mir(v, s): return Vector((v[0] * s, v[1], v[2]))
for s, n in ((1, 'L'), (-1, 'R')):
    m = lambda v: mir(v, s)
    bone('Eye' + n, m((.0545, -.1113, 1.6871)), m((.0545, -.1613, 1.6871)), 'Head')
    bone('Shoulder' + n, m((.03, .02, 1.385)), m(J['shoulder']), 'Chest'); bone('UpperArm' + n, m(J['shoulder']), m(J['elbow']), 'Shoulder' + n); bone('LowerArm' + n, m(J['elbow']), m(J['wrist']), 'UpperArm' + n)
    palm = P[L(reg[273])].mean(0); bone('Hand' + n, m(J['wrist']), m(palm), 'LowerArm' + n)
    for f, (c, b, a) in FING.items():
        k0 = between([a], [273]); k1 = between([a], [b]); k2 = between([b], [c]); k3 = tip(c)
        bone(f + '1' + n, m(k0), m(k1), 'Hand' + n); bone(f + '2' + n, m(k1), m(k2), f + '1' + n); bone(f + '3' + n, m(k2), m(k3), f + '2' + n)
    t1 = between([285], [284]); t2 = tip(284); t0 = P[L(reg[285])]; t0 = t0[np.argsort(-t0[:, 2])[:10]].mean(0); bone('Thumb1' + n, m(t0), m(t1), 'Hand' + n); bone('Thumb2' + n, m(t1), m((t1 + t2) / 2), 'Thumb1' + n); bone('Thumb3' + n, m((t1 + t2) / 2), m(t2), 'Thumb2' + n)
    bone('UpperLeg' + n, m(J['hip']), m(J['knee']), 'Hips'); bone('LowerLeg' + n, m(J['knee']), m(J['ankle']), 'UpperLeg' + n); bone('Foot' + n, m(J['ankle']), m(J['toe']), 'LowerLeg' + n); bone('Toe' + n, m(J['toe']), m(J['toeEnd']), 'Foot' + n)
SKIRT = [(-28, 'FL'), (28, 'FR'), (85, 'R'), (145, 'BR'), (-145, 'BL'), (-85, 'L')]  # degrees around him, 0 is the front, + is his right (x < 0)
def round_him(a, z): a = math.radians(a); k = (.95 - z); return (-math.sin(a) * (.175 + .20 * k), .01 - math.cos(a) * (.135 + .26 * k), z)
for a, n in SKIRT: bone('Skirt1' + n, round_him(a, .93), round_him(a, .68), 'Hips'); bone('Skirt2' + n, round_him(a, .68), round_him(a, .42), 'Skirt1' + n)
print('JOINTS', {k: v.round(3).tolist() for k, v in J.items()})
bpy.ops.object.mode_set(mode='OBJECT')
# weights: heat from the bones, then the head as one piece
bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); rig.select_set(True); bpy.context.view_layer.objects.active = rig; bpy.ops.object.parent_set(type='ARMATURE_AUTO')
W = np.zeros((N, len(body.vertex_groups)))
for v in me.vertices:
    for g in v.groups: W[v.index, g.group] = g.weight
edges = np.array([e.vertices[:] for e in me.edges]); deg = np.bincount(edges.ravel(), minlength=N).astype(float)
def smooth(w, n):
    for _ in range(n):
        s = np.zeros_like(w); np.add.at(s, edges[:, 0], w[edges[:, 1]]); np.add.at(s, edges[:, 1], w[edges[:, 0]]); w = .5 * w + .5 * (s.T / deg).T
    return w
head = np.zeros(N); head[list(set().union(*(reg[k] for k in (27, 28, 29, 37, 44, 45, 46, 47, 48, 49))))] = 1; t = np.clip((P[:, 2] - 1.47) / .07, 0, 1); head = np.maximum(head, (P[:, 2] > 1.47) * t * t * (3 - 2 * t)); head = np.clip(smooth(head, 4), 0, 1); names = [g.name for g in body.vertex_groups]
W[:, [i for i, n in enumerate(names) if n.startswith(('Eye', 'Skirt'))]] = 0; W *= (1 - head)[:, None]; W[:, names.index('Head')] += head; s = W.sum(1); print('EMPTY', (s < 1e-4).sum()); W /= np.maximum(s, 1e-6)[:, None]
def set_weights(o, W):
    o.vertex_groups.clear()
    for j, n in enumerate(names):
        g = o.vertex_groups.new(name=n)
        for i in np.where(W[:, j] > .004)[0]: g.add([int(i)], float(W[i, j]), 'REPLACE')
set_weights(body, W)

# ---- clothes
def skin(sets, keep=lambda c: True, soften=10, ease=lambda p, n: .02):
    """A copy of a part of the skin, with the muscles rubbed out and let out by ease."""
    Q = smooth(P.copy(), soften); bm = bmesh.new(); ids = {}
    from collections import defaultdict
    nrm = np.zeros((N, 3)); fcs = [p for i, p in enumerate(me.polygons) if fs[i] in sets and keep(P[list(p.vertices)].mean(0))]
    for p in fcs:
        v = Q[list(p.vertices)]; n = np.cross(v[2] - v[0], v[3 if len(v) > 3 else 1] - v[1]) * (1 if len(v) > 3 else -1); nrm[list(p.vertices)] += n
    nrm /= np.maximum(np.linalg.norm(nrm, axis=1), 1e-9)[:, None]; src = bm.verts.layers.int.new('src')
    for p in fcs:
        for v in p.vertices:
            if v not in ids: ids[v] = bm.verts.new(Q[v] + nrm[v] * ease(Q[v], nrm[v])); ids[v][src] = v
    for p in fcs: bm.faces.new([ids[v] for v in p.vertices])
    return bm, src
def loops(bm):
    """The open edges, as rings of points in order."""
    left = {e for e in bm.edges if e.is_boundary}; out = []
    while left:
        e = left.pop(); ring = [e.verts[0], e.verts[1]]
        while True:
            n = next((x for x in ring[-1].link_edges if x in left), None)
            if n is None: break
            left.discard(n); ring.append(n.other_vert(ring[-1]))
        if ring[0] == ring[-1]: ring.pop()
        out.append(ring)
    return out
def extend(bm, ring, src, rows, place, closed=True):
    """Adds rows of cloth to a ring. place(k, i, point) says where the point goes in row k."""
    prev = ring; start = [v.co.copy() for v in ring]; n = len(ring); flip = None; every = []
    e = bm.edges.get((ring[0], ring[1])); f = e.link_faces[0]; vs = list(f.verts); a, b = vs.index(ring[0]), vs.index(ring[1]); flip = (a + 1) % len(vs) == b
    for k in range(1, rows + 1):
        new = [bm.verts.new(place(k, i, start[i])) for i in range(n)]
        for v, o in zip(new, ring): v[src] = o[src]
        for i in range(n if closed else n - 1):
            j = (i + 1) % n; q = [prev[i], prev[j], new[j], new[i]]; bm.faces.new(q[::-1] if flip else q)
        prev = new; every.append(new)
    return every
def to_object(bm, name, src):
    bm.normal_update(); m = bpy.data.meshes.new(name); s = [v[src] for v in bm.verts]; bm.to_mesh(m); o = bpy.data.objects.new(name, m); bpy.context.scene.collection.objects.link(o)
    for p in m.polygons: p.use_smooth = True
    return o, np.array(s)
def drape(o, pin, frames=45, grow=.06, mass=.35, bend=1.2, tension=18, gap=.006, selfhit=False, levels=1):
    """Lets the cloth fall. grow: how much too large it is, which is where folds come from. Returns the fallen shape in the finer grid; the object keeps the coarse one."""
    t0 = time.time(); n0 = len(o.data.vertices); g = o.vertex_groups.new(name='pin')
    for i, w in enumerate(pin):
        if w > 0: g.add([i], float(w), 'REPLACE')
    d = o.modifiers.new('sub', 'SUBSURF'); d.levels = levels; d.subdivision_type = 'CATMULL_CLARK'; active(o); bpy.ops.object.modifier_apply(modifier='sub')
    c = o.modifiers.new('cloth', 'CLOTH'); s = c.settings; s.quality = 6; s.mass = mass; s.tension_stiffness = s.compression_stiffness = tension; s.shear_stiffness = tension * .6; s.bending_stiffness = bend; s.tension_damping = s.compression_damping = 8; s.shear_damping = 6; s.bending_damping = .6; s.air_damping = 2.5
    s.vertex_group_mass = 'pin'; s.pin_stiffness = 1.2; s.shrink_min = s.shrink_max = -grow
    c.collision_settings.distance_min = gap; c.collision_settings.collision_quality = 3; c.collision_settings.use_self_collision = selfhit; c.collision_settings.self_distance_min = .004; c.point_cache.frame_start = 1; c.point_cache.frame_end = frames
    for f in range(1, frames + 1): bpy.context.scene.frame_set(f)
    bpy.ops.object.modifier_apply(modifier='cloth'); bpy.context.scene.frame_set(1)
    print('DRAPED', o.name, len(o.data.vertices), 'points', round(time.time() - t0, 1), 's'); return n0
def wall(o, thick=.004):
    active(o); bpy.ops.object.modifier_add(type='COLLISION'); o.collision.thickness_outer = thick; o.collision.cloth_friction = 12; o.collision.use_culling = False
def wear(o, src_weights):
    """Weights from the nearest skin, softened, so that the cloth follows without copying every joint."""
    from mathutils.kdtree import KDTree
    kd = KDTree(N); [kd.insert(P[i], i) for i in range(N)]; kd.balance(); Q = np.array([v.co for v in o.data.vertices]); G = np.zeros((len(Q), W.shape[1]))
    for i, q in enumerate(Q):
        near = kd.find_n(q, 6); w = np.array([1 / (d + .004) ** 2 for _, _, d in near]); w /= w.sum(); G[i] = sum(a * src_weights[j] for a, (_, j, _) in zip(w, near))
    e = np.array([x.vertices[:] for x in o.data.edges]); dg = np.bincount(e.ravel(), minlength=len(Q)).astype(float)
    for _ in range(6):
        s_ = np.zeros_like(G); np.add.at(s_, e[:, 0], G[e[:, 1]]); np.add.at(s_, e[:, 1], G[e[:, 0]]); G = .5 * G + .5 * (s_.T / np.maximum(dg, 1)).T
    G /= np.maximum(G.sum(1), 1e-6)[:, None]; return G

wall(body, .002)
sm = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(min(1, max(0, (x - a) / (b - a))))
# trousers: wide, gathered over the boots
bm, src = skin({258, 256, 257}, lambda c: .17 < c[2] < 1.04, 8, lambda p, n: .012 + .024 * sm(.95, .6, p[2])); o_tr, _ = to_object(bm, 'Trousers', src)
z = np.array([v.co.z for v in o_tr.data.vertices]); drape(o_tr, np.where(z > .99, 1, np.where(z < .205, .8, 0)), 14 if FAST else 34, .10, .25, .5, 12, .004, levels=1); wall(o_tr, .002)
# the knitted pullover, only seen where the coat is open
bm, src = skin({259, 258, 260, 6, 263}, lambda c: 1.0 < c[2] < 1.445 and abs(c[0]) < .24, 12, lambda p, n: .013); ring = min((r for r in loops(bm) if abs(np.mean([v.co.x for v in r])) < .05), key=lambda r: np.mean([v.co.z for v in r])); extend(bm, ring, src, 7, lambda k, i, p: Vector((p.x * (1 + .012 * k + .02 * (k > 5)), p.y * (1 + .02 * k + .03 * (k > 5)) - .003 * k, p.z - .020 * k)))
o_pu, _ = to_object(bm, 'Pullover', src); wall(o_pu, .002)
# the coat: heavy, a size too large, open in front, to the knees
bm, src = skin({259, 258, 260, 263, 262, 6}, lambda c: (c[2] > .97 or abs(c[0]) > .22) and not (c[2] > 1.425) , 14, lambda p, n: .030 + .012 * sm(1.35, 1.0, p[2]) * (abs(p[0]) < .2) + .010 * (abs(p[0]) > .25))
rings = loops(bm); hem = min((r for r in rings if abs(np.mean([v.co.x for v in r])) < .05), key=lambda r: np.mean([v.co.z for v in r])); neck = max(rings, key=lambda r: np.mean([v.co.z for v in r])); cuffs = [r for r in rings if abs(np.mean([v.co.x for v in r])) > .2]
print('RINGS', [(len(r), np.mean([v.co[:] for v in r], 0).round(3).tolist()) for r in rings])
rows = 17; low = extend(bm, hem, src, rows, lambda k, i, p: Vector((p.x * (1 + .046 * k), .01 + (p.y - .01) * (1 + .064 * k), p.z - .031 * k)))
# collar: up the neck, then turned over and down on the shoulders
c0 = Vector(np.mean([v.co[:] for v in neck], 0)); path = [(.98, .022), (1.01, .050), (1.05, .080), (1.13, .100), (1.26, .104), (1.40, .090), (1.53, .062), (1.63, .028), (1.70, -.010)]
col = extend(bm, neck, src, len(path), lambda k, i, p: Vector((c0.x + (p.x - c0.x) * path[k - 1][0], c0.y + (p.y - c0.y) * path[k - 1][0], p.z + path[k - 1][1])))
turn = []
for r in cuffs:
    cc = Vector(np.mean([v.co[:] for v in r], 0)); s = 1 if cc.x > 0 else -1; ax = (Vector((J['wrist'][0] * s, J['wrist'][1], J['wrist'][2])) - Vector((J['elbow'][0] * s, J['elbow'][1], J['elbow'][2]))).normalized(); steps = [(1.04, .016), (1.10, .024), (1.20, .020), (1.25, .0), (1.27, -.024), (1.28, -.048)]
    turn += extend(bm, r, src, len(steps), lambda k, i, p: cc + (p - cc) * steps[k - 1][0] + ax * steps[k - 1][1])
bm.edges.ensure_lookup_table(); front = [e for e in bm.edges if all(abs(v.co.x) < .004 and v.co.y < -.01 for v in e.verts)]; print('FRONT', len(front)); bmesh.ops.split_edges(bm, edges=front)
bm.verts.ensure_lookup_table()
for v in bm.verts:  # the two sides stand apart: more at the hem and the collar than at the chest
    if v.is_boundary and abs(v.co.x) < .004 and v.co.y < -.01 or abs(v.co.x) < .10 and v.co.y < -.01:
        f = v.link_faces; side = np.sign(np.mean([x.calc_center_median().x for x in f])); w = 1 - min(1, abs(v.co.x) / .10); v.co.x += side * w * (.050 + .05 * sm(1.10, .60, v.co.z) + .03 * sm(1.30, 1.45, v.co.z))
isC = {v for r in col for v in r}; isT = {v for r in turn for v in r}; bm.verts.index_update(); pin = np.zeros(len(bm.verts))
for v in bm.verts:
    if v in isC: pin[v.index] = 1
    elif v in isT: pin[v.index] = .9
    elif v.co.z > 1.37: pin[v.index] = .8 * sm(1.37, 1.43, v.co.z)
o_co, _ = to_object(bm, 'Coat', src); drape(o_co, pin, 16 if FAST else 50, .055, .5, 2.2, 22, .007, levels=1)
def skirt(o, G):
    """Below the belt the coat belongs to its own chains, not to the legs."""
    for i, v in enumerate(o.data.vertices):
        z = v.co.z
        if z > .97 or abs(v.co.x) > .30 and z > .80 and v.co.x * v.co.x / .09 + v.co.y * v.co.y / .05 > 1.6: continue
        a = math.degrees(math.atan2(-v.co.x, -(v.co.y - .01))); far = np.array([abs((a - b + 180) % 360 - 180) for b, _ in SKIRT]); k = np.clip(1 - far / 62, 0, 1) ** 1.5; k /= max(k.sum(), 1e-6); down = sm(.97, .84, z); low = sm(.74, .60, z); G[i] *= 1 - down
        for w, (_, n) in zip(k, SKIRT): G[i, names.index('Skirt1' + n)] += w * down * (1 - low); G[i, names.index('Skirt2' + n)] += w * down * low
        G[i] /= max(G[i].sum(), 1e-6)
    return G
for o in (o_tr, o_pu, o_co):
    o.parent = rig; G = wear(o, W); G = skirt(o, G) if o is o_co else G; set_weights(o, G); m = o.modifiers.new('Armature', 'ARMATURE'); m.object = rig
for o in (body, o_tr, o_pu):
    for m in [m for m in o.modifiers if m.type == 'COLLISION']: o.modifiers.remove(m)
for n in 'LR': e = bpy.data.objects['Eye' + n]; mw = e.matrix_world.copy(); e.parent = rig; e.parent_type = 'BONE'; e.parent_bone = 'Eye' + n; e.matrix_world = mw
def paint(o, c, r=.8):
    m = bpy.data.materials.new(o.name); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Roughness'].default_value = r; o.data.materials.clear(); o.data.materials.append(m)
paint(o_co, (.075, .105, .115)); paint(o_tr, (.10, .075, .055)); paint(o_pu, (.42, .26, .10)); paint(body, (.62, .38, .28), .55)
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(OUT + '/ilias_2_dress.blend'))
