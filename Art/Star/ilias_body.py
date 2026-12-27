"""Ilias, first step: the body and face, shaped from the CC0 stylized base of Blender Studio, with the moves of the face as shape keys.
Everything is said in the measures of the base mesh (B). shape() then turns any B into the old lamplighter, so a move of the face is
written once in plain measures and lands correctly on the shaped face."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *
import numpy as np
OUT = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else 'Artifacts/star'
os.makedirs(OUT, exist_ok=True)
clear(); o = append(['GEO-body_male_stylized', 'GEO-body_male_stylized.eye.L', 'GEO-body_male_stylized.eye.R'])
body = o['GEO-body_male_stylized']; eyes = [o['GEO-body_male_stylized.eye.L'], o['GEO-body_male_stylized.eye.R']]; me = body.data; bpy.context.view_layer.update()
B = np.array([v.co for v in me.vertices]); N = len(B); edges = np.array([e.vertices[:] for e in me.edges])
fs = np.zeros(len(me.polygons), int); me.attributes['.sculpt_face_set'].data.foreach_get('value', fs)
region = {}
for i, p in enumerate(me.polygons):
    for v in p.vertices: region.setdefault(int(fs[i]), set()).add(v)
def of(*ks): m = np.zeros(N); m[list(set().union(*(region[k] for k in ks)))] = 1; return m
deg = np.bincount(edges.ravel(), minlength=N).astype(float)
def smooth(w, n):
    w = w.astype(float)
    for _ in range(n):
        s = np.zeros_like(w); np.add.at(s, edges[:, 0], w[edges[:, 1]]); np.add.at(s, edges[:, 1], w[edges[:, 0]]); w = .5 * w + .5 * (s.T / deg).T
    return w
def step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
EYE = np.array([.040658, -.084327, 1.630014]); FLIP = np.array([-1, 1, 1])
HEAD = [27, 28, 29, 37, 44, 45, 46, 47, 48, 49]
Whead = smooth(np.maximum(of(*HEAD), of(6) * step(1.43, 1.53, B[:, 2])), 6)
Wear = smooth(of(29), 2); Wmouthin = of(47, 48, 49); Wnose = smooth(of(45), 1); Whand = smooth(of(262, *range(272, 287), 359) * step(.955, .90, B[:, 2]), 3)
Wleg = smooth(of(256, 257, 258) * step(.86, .70, B[:, 2]), 4); Wfoot = smooth(of(316, 317, 318, 319, 320, 321, 322), 2); Warm = smooth(of(260, 262, 263), 4)

def ball(P, c, r, power=1.): d = np.linalg.norm((B - np.array(c)) / np.array(r), axis=1); return np.clip(1 - d * d, 0, 1) ** (2 * power)
def both(f, c, r):
    """A soft weight on the left and its mirror on the right."""
    c = np.array(c, float); return ball(B, c, r), ball(B, c * FLIP, r)

def shape(P):
    P = P.copy()
    def pull(c, r, d, only=None):
        nonlocal P; c = np.array(c, float); d = np.array(d, float)
        if abs(c[0]) < 1e-6: w = ball(B, c, r); P += (w if only is None else w * only)[:, None] * d; return
        for s in (np.ones(3), FLIP): w = ball(B, c * s, r); P += (w if only is None else w * only)[:, None] * (d * s)
    def grow(c, r, k, only=None):
        nonlocal P; c = np.array(c, float); k = np.array(k, float) - 1
        for s in ([np.ones(3)] if abs(c[0]) < 1e-6 else [np.ones(3), FLIP]): w = ball(B, c * s, r); P += (w if only is None else w * only)[:, None] * (P - c * s) * k
    # the skull: a long face, narrow at the temples, wide at the cheekbones
    skull = of(44); pull((0, .02, 1.77), (.12, .13, .10), (0, .012, .006)); grow((.095, -.02, 1.70), (.05, .09, .07), (.94, 1, 1))
    pull((.062, -.115, 1.588), (.032, .036, .024), (.005, -.011, .002))         # round cheeks, high up
    pull((.068, -.090, 1.548), (.032, .05, .026), (-.008, .006, 0))             # a little hollow under them
    pull((.050, -.095, 1.500), (.032, .05, .028), (.007, -.002, -.007))         # jowl
    pull((0, -.145, 1.484), (.050, .05, .034), (0, -.004, -.004)); grow((0, -.140, 1.486), (.05, .05, .034), (1.18, 1, 1))  # a short round chin
    pull((0, -.150, 1.684), (.09, .05, .028), (0, -.007, -.004))                # heavy brow
    pull((.036, -.140, 1.668), (.030, .04, .016), (.001, -.006, -.002))
    # the nose carries the face: a big soft potato, red from the cold
    pull((0, -.160, 1.606), (.020, .035, .022), (0, -.006, 0), np.clip(Wnose + .3, 0, 1))
    pull((0, -.172, 1.586), (.036, .04, .034), (0, -.014, -.001), Wnose); grow((0, -.158, 1.586), (.044, .046, .040), (1.62, 1.30, 1.62), Wnose)
    # ears: a size too large, and they stand out
    P += Wear[:, None] * np.stack([np.sign(B[:, 0]) * (np.abs(B[:, 0]) - .10) * .30, (B[:, 1] - 0) * .16, (B[:, 2] - 1.612) * .20], 1)
    P += Wear[:, None] * np.stack([np.sign(B[:, 0]) * np.clip(B[:, 1] + .02, 0, 1) * .25, 0 * B[:, 0], 0 * B[:, 0]], 1)
    # tired eyes: the outer corner sinks, a bag under each
    pull((.066, -.105, 1.640), (.030, .05, .030), (0, 0, -.006)); pull((.045, -.128, 1.593), (.028, .03, .012), (0, -.006, -.001))
    # the mouth: thinner lips, a little wide
    lips = np.clip((B[:, 2] - 1.531) / .02, -1, 1); m = ball(B, (0, -.158, 1.531), (.055, .03, .026)) * (1 - Wmouthin * .0); P[:, 2] -= m * (B[:, 2] - 1.531) * .30; P[:, 0] += m * B[:, 0] * .10; P[:, 1] += m * .004
    # eyes a size larger, with everything around them
    for s in (np.ones(3), FLIP):
        c = EYE * s; w = np.clip(1.35 - np.linalg.norm(B - c, axis=1) / .062, 0, 1); w = step(0, .5, w); P += w[:, None] * (P - c) * .20
    # the head is large for the body
    c = np.array([0, -.005, 1.462]); P += Whead[:, None] * (P - c) * .34
    # body: thin legs, narrow shoulders, a small belly, big hands and feet
    z = B[:, 2]; P += (step(1.05, 1.25, z) * (1 - Whead) * (1 - Warm * .0))[:, None] * np.stack([-B[:, 0] * .10, 0 * z, 0 * z], 1)
    P[:, 1] -= np.clip(1 - ((z - 1.06) / .16) ** 2, 0, 1) * np.clip(-B[:, 1] / .10, 0, 1) * (np.abs(B[:, 0]) < .19) * .030
    for s in (1, -1):
        side = B[:, 0] * s > 0
        axis = np.where(z > .47, .095 + (.47 - .47), .105); P[side, 0] += (Wleg * (1 - Wfoot) * -.24 * (B[:, 0] - axis * s))[side]; P[side, 1] += (Wleg * (1 - Wfoot) * -.24 * (B[:, 1] - .01))[side]
        c = np.array([.405 * s, .0, .90]); P[side] += (Whand[:, None] * (P - c) * .20)[side]
    return P

# ---- moves of the face, in the measures of the base
def polar(s):
    r = B - EYE * np.array([s, 1, 1]); return r, np.degrees(np.arctan2(r[:, 2], -r[:, 1])), np.linalg.norm(r, axis=1), np.hypot(r[:, 1], r[:, 2])
rim = of(28); lidzone = np.maximum(rim, of(27))
def turn(P, s, up, down):
    """Rolls the lids over the ball of the eye, in degrees: up for the upper one, down for the lower."""
    r, ang, dist, rad = polar(s); near = np.clip(1.25 - np.abs(r[:, 0]) / .040, 0, 1); near = step(0, .55, near) * (B[:, 0] * s > 0); fall = np.where(rim > 0, 1., step(.066, .043, dist)) * lidzone
    inside = of(37) * (np.abs(ang) < 62) * (dist > .030); fall = np.maximum(fall, inside * step(62, 25, np.abs(ang)))
    a = np.radians(np.where(ang > -4, up, down) * fall * near); a0 = np.radians(ang)
    Q = P.copy(); Q[:, 1] += -(np.cos(a0 + a) - np.cos(a0)) * rad; Q[:, 2] += (np.sin(a0 + a) - np.sin(a0)) * rad; Q[:, 1] -= .0016 * np.abs(np.sin(a)) * 2; return Q
def move(P, c, r, d, only=None):
    c = np.array(c, float); d = np.array(d, float); w = ball(B, c, r); return P + (w if only is None else w * only)[:, None] * d
lower = np.clip(of(46, 48) * 1.0, 0, 1); low = smooth(np.where(of(48) > 0, 1., np.where(of(46) > 0, step(1.60, 1.525, B[:, 2]) * step(-.015, -.06, B[:, 1]), 0.)), 3)
low = np.where(of(48) > 0, 1, low); low = np.where((of(44, 45, 47) > 0) & (of(46, 48) == 0), low * .25, low)
def jaw(P, a):
    h = np.array([0, -.02, 1.565]); a = np.radians(a); r = P - h; Q = np.stack([P[:, 0], h[1] + r[:, 1] * math.cos(a) - r[:, 2] * -math.sin(a) * -1, h[2] + r[:, 2] * math.cos(a) + r[:, 1] * math.sin(a)], 1); return P + low[:, None] * (Q - P)
KEYS = {}
def key(name, f): KEYS[name] = f
for n, s in (('L', 1), ('R', -1)):
    key('blink' + n, lambda P, s=s: turn(P, s, -43, 9)); key('wide' + n, lambda P, s=s: turn(P, s, 12, -6)); key('squint' + n, lambda P, s=s: move(turn(P, s, -10, 15), (.055 * s, -.125, 1.592), (.035, .035, .025), (0, -.004, .007)))
    key('browUp' + n, lambda P, s=s: move(P, (.045 * s, -.135, 1.676), (.055, .05, .036), (0, -.001, .016))); key('browDown' + n, lambda P, s=s: move(move(P, (.030 * s, -.140, 1.668), (.040, .05, .030), (-.005 * s, -.003, -.011)), (.045 * s, -.12, 1.650), (.035, .04, .012), (0, 0, -.004), 1 - rim))
    key('smile' + n, lambda P, s=s: move(move(P, (.046 * s, -.135, 1.532), (.034, .045, .030), (.013 * s, .008, .014)), (.060 * s, -.115, 1.575), (.036, .045, .030), (.003 * s, -.007, .008)))
    key('frown' + n, lambda P, s=s: move(P, (.044 * s, -.135, 1.528), (.030, .045, .028), (.003 * s, .003, -.014)))
key('browSad', lambda P: move(move(move(move(P, (.018, -.142, 1.672), (.030, .05, .034), (-.003, -.002, .017)), (-.018, -.142, 1.672), (.030, .05, .034), (.003, -.002, .017)), (.068, -.115, 1.668), (.03, .05, .03), (0, 0, -.008)), (-.068, -.115, 1.668), (.03, .05, .03), (0, 0, -.008)))
key('jawOpen', lambda P: jaw(P, 17))
def round_(P): w = ball(B, (0, -.155, 1.531), (.062, .05, .036)); Q = P.copy(); Q[:, 0] -= w * B[:, 0] * .38; Q[:, 1] -= w * .012; return Q
key('round', round_)
key('press', lambda P: move(P, (0, -.155, 1.531), (.05, .04, .03), (0, .005, 0)) + (ball(B, (0, -.155, 1.531), (.05, .04, .022)) * -(B[:, 2] - 1.531) * .35)[:, None] * np.array([0, 0, 1]))
key('puff', lambda P: move(move(P, (.055, -.11, 1.542), (.040, .05, .034), (.014, -.006, 0)), (-.055, -.11, 1.542), (.040, .05, .034), (-.014, -.006, 0)))

S = shape(B); me.vertices.foreach_set('co', S.ravel()); body.shape_key_add(name='Basis')
for name, f in KEYS.items(): k = body.shape_key_add(name=name, from_mix=False); k.data.foreach_set('co', shape(f(B)).ravel()); k.slider_min = -1; k.slider_max = 1.5
body.location = (0, 0, 0); body.name = 'Body'; me.name = 'Body'
for p in me.polygons: p.use_smooth = True
c0 = np.array([0, -.005, 1.462])
for e, s, n in zip(eyes, (1, -1), 'LR'):
    c = EYE * np.array([s, 1, 1]); at = c + (c - c0) * .34; e.parent = None; e.matrix_world = Matrix.Translation(at) @ Matrix.Scale(1.20 * 1.34 * .985, 4); e.name = 'Eye' + n
    for p in e.data.polygons: p.use_smooth = True
bpy.context.view_layer.update(); print('EYES', [tuple(round(v, 4) for v in e.matrix_world.translation) for e in eyes], 'TOP', S[:, 2].max())
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(OUT + '/ilias_1_body.blend'))
