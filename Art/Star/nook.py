"""The lamplighter's nook: a deck on the cliff, a house that is half asleep, and forty years of lamps. -- out_folder
He stands in the middle at 0,0 and faces -y. The eye is in front of him. Metres."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *
from shapes import *
from mathutils import noise as mnoise
OUT = sys.argv[sys.argv.index('--') + 1]; clear(); random.seed(11); WOOD, ROPE, BRASS, IRON, GLASS, LEATHER = materials(); R = random.uniform; V = Vector
S = {}
def on(name): return S.setdefault(name, Shape())
def board(s, a, b, wide, thick, up=(0, 0, 1), warp=.012, cut=.03, seg=6, bow=0.):
    """A sawn board from a to b: never quite straight, never cut square, a little hollow across."""
    a, b, up = V(a), V(b), V(up).normalized(); d = (b - a); l = d.length; d.normalize(); x = d.cross(up).normalized(); up = x.cross(d); sd = R(0, 99); rows = []; e0, e1 = R(-cut, cut), R(-cut, cut); w0, w1 = wide * R(.92, 1.04), wide * R(.92, 1.04)
    for i in range(seg + 1):
        t = i / seg; w = w0 + (w1 - w0) * t; c = a + d * l * t + up * (warp * (mnoise.noise(V((t * 2.2, sd, 0)))) + bow * math.sin(t * math.pi)) + x * warp * .8 * mnoise.noise(V((t * 1.7, sd, 5))); tw = warp / wide * 1.6 * mnoise.noise(V((t * 1.3, sd, 9))); xx = (x + up * tw).normalized(); uu = d.cross(xx) * -1 if d.cross(xx).dot(up) < 0 else d.cross(xx)
        sl = (e0 if i == 0 else e1 if i == seg else 0); b_ = min(thick * .28, .008); h = thick / 2; hw = w / 2; ring = [(-hw, -h + b_), (-hw + b_, -h), (0, -h), (hw - b_, -h), (hw, -h + b_), (hw, h - b_), (hw - b_, h), (hw * .3, h - .0015), (-hw * .3, h - .0015), (-hw + b_, h), (-hw, h - b_)]
        rows.append([c + xx * px + uu * py + d * sl * (px / hw) for px, py in ring])
    s.grid(rows, True, True, None, 1., l)
def nail(p, n): n = V(n).normalized(); on('Iron').turn(V(p) - n * .001, [(.0, .0035), (.005, .003), (.0065, .0)], 7, n.to_track_quat('Z', 'Y').to_matrix())
def beam(a, b, r, name='PlankDark'): board(on(name), a, b, r * 2, r * 2, (0, 1, .1) if abs((V(b) - V(a)).normalized().z) > .9 else (0, 0, 1), .01, .02, 5)
def log(a, b, r0, r1=None, name='PlankDark', sides=10):
    a, b = V(a), V(b); r1 = r1 or r0; n = max(4, int((b - a).length / .25)); sd = R(0, 50); on(name).tube([a.lerp(b, i / n) + V((mnoise.noise(V((i * .5, sd, 1))), mnoise.noise(V((i * .5, sd, 2))), 0)) * .03 for i in range(n + 1)], lambda t: (r0 + (r1 - r0) * t) * (1 + .07 * mnoise.noise(V((t * 5, sd, 3)))), sides, v=(b - a).length)
def sag(a, b, drop, n=18): a, b = V(a), V(b); return [a.lerp(b, i / n) - V((0, 0, drop * 4 * (i / n) * (1 - i / n))) for i in range(n + 1)]
def rope(pts, r=.011, sides=7): on('Rope').tube(pts, r, sides, v=sum((V(q) - V(p)).length for p, q in zip(pts, pts[1:])) * 6)

# ---- the deck: boards across, on beams that stick out over nothing
FL = 0.0; y = -1.55; k = 0
while y < 2.35:
    w = R(.115, .20); x0, x1 = -2.55 + R(-.16, .10), 2.35 + R(-.25, .22); join = R(-1.2, 1.4) if k % 3 else None; z = FL - .021 + R(-.004, .004)
    for a, b in ([(x0, x1)] if join is None else [(x0, join - .006), (join + .006, x1)]):
        board(on('Plank' if R(0, 1) < .8 else 'PlankPale'), (a, y + w / 2, z), (b, y + w / 2, z + R(-.004, .004)), w, .036, warp=.010, cut=.02, seg=8)
        for x in (-2.2, -.75, .8, 2.05):
            if a < x < b: nail((x + R(-.01, .01), y + w * .25, z + .018), (0, 0, 1)); nail((x + R(-.01, .01), y + w * .75, z + .018), (0, 0, 1))
    y += w + R(.006, .016); k += 1
for x in (-2.2, -.75, .8, 2.05): beam((x, -1.75, -.12), (x, 2.6, -.12), .07)
for yy in (-1.35, .4, 1.9): beam((-2.75, yy, -.25), (2.6, yy, -.27), .075)
for x in (-2.2, -.75, .8, 2.05): log((x, -1.35, -.3), (x * .9, 2.6, -2.4), .06, .075)
# ---- posts and rope along the edge
PO = [(-2.42, -1.40, .98), (-1.74, -1.46, 1.02), (2.22, -1.42, 1.06), (2.30, .1, .95), (2.24, 1.7, 1.12)]
for x, yy, h in PO: log((x, yy, -.28), (x + R(-.07, .07), yy + R(-.05, .05), h), .050, .040, 'PlankPale'); [wind(on('Rope'), (x, yy, z), (R(-.1, .1), R(-.1, .1), 1), .052, 4, .008) for z in (h - .13, h - .52)]
for (a, b, dr) in ((0, 1, .10), (2, 3, .14), (3, 4, .12)):
    for z in (.13, .52): rope(sag((PO[a][0], PO[a][1], PO[a][2] - z), (PO[b][0], PO[b][1], PO[b][2] - z), dr + R(0, .05)))
rope(sag((PO[1][0], PO[1][1], PO[1][2] - .52), (PO[1][0] + .28, PO[1][1] - .08, .08), .06) , .011); rope([V((PO[2][0], PO[2][1], .93)), V((PO[2][0] - .05, PO[2][1] - .04, .6)), V((PO[2][0] - .03, PO[2][1] - .06, .12)), V((PO[2][0] - .10, PO[2][1] - .1, -.5))])

# ---- the house: two round windows with heavy lids, a door like a mouth that says "o"
HX, HW, HY = -.95, 1.62, 1.30; TOP = 2.62
lean = lambda x, z: V((x + .055 * z * (z / 2.6), HY + .02 * z, z))
EYES = [(-1.62, 1.72, .27), (-.36, 1.80, .24)]; DOOR = (-1.02, .0, .37, 1.52)
x = HX - HW
while x < HX + HW - .05:
    w = R(.13, .22); c = x + w / 2; cuts = [(0.02, TOP + .22 * (1 - abs(c - HX) / HW))]
    def hole(lo, hi):
        global cuts; out = []
        for a, b in cuts:
            if hi <= a or lo >= b: out.append((a, b)); continue
            if lo > a + .05: out.append((a, lo))
            if hi < b - .05: out.append((hi, b))
        cuts = out
    for ex, ez, er in EYES:
        if abs(c - ex) < er + w * .30: h = math.sqrt(max(.0, er * er - min(abs(c - ex), er) ** 2)); hole(ez - max(h, .05), ez + max(h, .05))
    if abs(c - DOOR[0]) < DOOR[2] + w * .25: hole(0, DOOR[3] - .10 * (abs(c - DOOR[0]) / DOOR[2]) ** 2)
    kind = random.choice(['Plank', 'PaintTeal', 'PaintTeal', 'PaintTeal', 'PlankPale'])
    for a, b in cuts: board(on(kind), lean(c, a), lean(c + R(-.01, .01), b), w - .006, .028, (0, -1, 0), .008, .015, 7); [nail(lean(c + dx, z) + V((0, -.016, 0)), (0, -1, 0)) for z in (a + .06, b - .06) for dx in (-w * .25, w * .25)]
    x += w + R(.002, .010)
beam(lean(HX - HW - .05, .04), lean(HX + HW + .05, .04) , .05)
for sx in (-1, 1): log(lean(HX + sx * HW, -.05) + V((0, -.03, 0)), lean(HX + sx * HW, TOP + .05) + V((0, -.03, 0)), .062, .055)
# side wall towards the open air
yy = HY
while yy < 2.6: w = R(.14, .2); board(on(random.choice(['PaintTeal', 'Plank'])), lean(HX + HW, .02) + V((.0, yy - HY + w / 2, 0)), lean(HX + HW, TOP) + V((0, yy - HY + w / 2, 0)), w, .028, (1, 0, 0), .008, .02, 6); yy += w + .008
# windows
for n, (ex, ez, er) in enumerate(EYES):
    c = lean(ex, ez) + V((0, -.030, 0)); ring = [c + V((math.cos(a) * er, 0, math.sin(a) * er)) for a in np.linspace(0, 2 * math.pi, 29)]; on('PaintRed').tube(ring, .030, 8, .8, up=V((0, 1, 0)), v=6, caps=False)
    on('PlankPale').tube([c + V((-er, .012, 0)), c + V((er, .012, 0))], .011, 6); on('PlankPale').tube([c + V((0, .012, -er)), c + V((0, .012, er))], .011, 6)
    g = Shape(); g.grid([[c + V((math.cos(a) * er * r, .035, math.sin(a) * er * r)) for a in np.linspace(0, 2 * math.pi, 28, endpoint=False)] for r in (1.0, .6, .02)], True, False); gl = g.make('Pane %d' % (n + 1), mat('Pane', (1, .7, .35), .3, 0, (1., .55, .2)))
    # the lid: half a barrel of tin slats, heavier on one eye
    drop = (.42, .16)[n]; lid = Shape(); q = []
    for j in range(9):
        t = j / 8; zz = er * 1.12 - (er * 2.24 * drop + .06) * t; half = math.sqrt(max(.0009, (er * 1.14) ** 2 - min(abs(zz), er * 1.13) ** 2)); bulge = -.045 - .055 * math.sin(min(1, t * 1.05) * math.pi * .62); q.append([c + V((half * s_, bulge * (1 - .5 * s_ * s_), zz + .012 * s_ * (1 if n else -1))) for s_ in np.linspace(-1, 1, 13)])
    lid.grid(q, False, False); o = lid.make('Lid %d' % (n + 1), mat('Tin', (.2, .2, .2), .5)); active(o); m = o.modifiers.new('t', 'SOLIDIFY'); m.thickness = .010; bpy.ops.object.modifier_apply(modifier='t'); on('Tin').tube([V(p) for p in q[-1]], .010, 6)
    # brow: a crooked gutter board over each eye
    board(on('PlankDark'), c + V((-er * 1.25, -.05, er * 1.22 + (.05 if n else -.02))), c + V((er * 1.25, -.05, er * 1.22 + (-.05 if n else .06))), .10, .035, (0, -1, .5), .02, .03)
# door: a round arch, open by a hand; light falls out of it
dx, _, dw, dh = DOOR; arch = [lean(dx + dw * s_, z) for s_, z in [(-1, .02), (-1.04, .5), (-1.02, 1.0)] + [(-math.cos(a), 1.12 + .40 * math.sin(a)) for a in np.linspace(.15, math.pi - .15, 13)] + [(1.02, 1.0), (1.04, .5), (1, .02)]]
on('PaintRed').tube([p + V((0, -.03, 0)) for p in arch], .042, 8, .8, up=V((0, 1, 0)), v=8)
mid = lean(dx, .8); on('PlankDark').grid([[p + V((0, .02, 0)) for p in arch], [p + V((0, .02, 0)) + V((p.x - mid.x, 0, max(0, p.z - 1.0))) * .42 for p in arch], [p + V((0, .06, 0)) + V((p.x - mid.x, 0, max(0, p.z - 1.0))) * .42 for p in arch], [p + V((0, .06, 0)) for p in arch]], False, False)
# the one room behind it: warm, narrow, and full of what he means to mend
for i in range(9): board(on('PlankPale' if i % 3 else 'Plank'), lean(dx - .72 + i * .18, .0) + V((0, 1.05, 0)), lean(dx - .72 + i * .18, 2.2) + V((0, 1.05, 0)), .172, .02, (0, -1, 0), .006, .01, 4)
for sx in (-1, 1): [board(on('Plank'), lean(dx + sx * .74, .0) + V((0, .12 + i * .2, 0)), lean(dx + sx * .74, 2.2) + V((0, .12 + i * .2, 0)), .19, .02, (-sx, 0, 0), .006, .01, 4) for i in range(5)]
for i in range(6): board(on('Plank'), (dx - .8, HY + .1 + i * .18, .0), (dx + .8, HY + .1 + i * .18, .0), .172, .03, warp=.006, cut=.0, seg=4)
for z in (.62, 1.02, 1.36):
    board(on('PlankDark'), lean(dx - .62, z) + V((0, .96, 0)), lean(dx + .62, z) + V((0, .96, .02)), .18, .025, warp=.012); x_ = -.55
    while x_ < .55:
        r_, h_ = R(.025, .05), R(.07, .20); on(random.choice(['Tin', 'Brass', 'PaintRed', 'PaintTeal', 'PaintOchre', 'Linen'])).turn(lean(dx + x_, z + .02) + V((0, .94 + R(-.03, .03), 0)), [(0, 0), (r_, 0), (r_, h_ * .8), (r_ * .6, h_ * .9), (r_ * .6, h_), (0, h_)], 10); x_ += r_ * 2 + R(.01, .07)
g = Shape(); g.turn(lean(dx + .16, 1.22) + V((0, .5, 0)), [(0, 0), (.035, .02), (.045, .06), (.02, .11), (0, .12)], 14); g.make('Bulb 900', mat('Bulb', (1, .7, .35), .3, 0, (1., .55, .2))); rope([lean(dx + .16, 1.33) + V((0, .5, 0)), lean(dx + .14, 2.2) + V((0, .5, 0))], .005, 5)
hinge = lean(dx - dw + .03, 0) + V((0, -.03, 0)); ang = math.radians(-62); dd = V((math.cos(ang), math.sin(ang), 0)); nn = V((-dd.y, dd.x, 0))
for i in range(4): u0 = i * .175 + .01; h = 1.44 - .16 * abs((u0 + .08) / .35 - 1) ** 2 * 1.2; board(on('PaintOchre'), hinge + dd * (u0 + .083) + V((0, 0, .04)), hinge + dd * (u0 + .083) + V((.02, 0, h)), .168, .03, nn, .006, .01, 6)
for z in (.35, 1.05): board(on('PlankDark'), hinge + dd * .03 + nn * .025 + V((0, 0, z)), hinge + dd * .68 + nn * .025 + V((0, 0, z + .03)), .09, .025, nn, .006, .02); board(on('Iron'), hinge + dd * -.01 - nn * .02 + V((0, 0, z + .02)), hinge + dd * .42 - nn * .02 + V((0, 0, z + .02)), .035, .008, nn, .002, .01)
kn = hinge + dd * .62 - nn * .02 + V((0, 0, .78)); on('Brass').turn(kn, [(.012, .0), (.012, .02), (.028, .03), (.032, .045), (.022, .058), (0, .062)], 14, (-nn).to_track_quat('Z', 'Y').to_matrix())
board(on('PlankPale'), lean(dx - .45, .0) + V((0, -.16, .06)), lean(dx + .47, .0) + V((0, -.16, .065)), .30, .045, warp=.02)

# ---- roof: shingles in rows, slipping
def roof_at(u, t):   # u along the ridge, t from the eave up
    x = HX - HW - .22 + (2 * HW + .44) * u; return V((x + .14, HY - .42 + 1.55 * t, TOP - .06 + .95 * t + .10 * math.sin(u * 3.1) - .10 * math.sin(u * math.pi) * (1 - t) + .10 * (u - .5)))
rn = V((0, -.95, 1.55)).normalized()
for j in range(9):
    t = j / 8.6; u = -.01 + (.03 if j % 2 else 0)
    while u < 1.0:
        w = R(.040, .062); p = roof_at(u + w / 2, t); q = roof_at(u + w / 2, t + .20); slip = R(-.02, .03) if R(0, 1) < .85 else R(.05, .10)
        if R(0, 1) > .03: board(on('Shingle' if R(0, 1) < .9 else 'Tin'), p - V((0, .5, .3)) * slip + rn * (.045 + R(0, .012)), q + rn * .008, w * 3.55, .016, rn + V((R(-.06, .06), 0, 0)), .012, .03, 3)
        u += w + .002
g = Shape(); g.grid([[roof_at(u, t) - rn * .03 for u in np.linspace(0, 1, 9)] for t in (0, .5, 1.02)], False, False); o = g.make('Under roof', mat('PlankDark', (.05, .04, .03))); S['PlankDark'].v += [v.co.copy() for v in o.data.vertices] if False else []
for sx in (-HW * .8, 0, HW * .8): beam(lean(HX + sx, TOP - .10) + V((0, -.42, -.02)), lean(HX + sx, TOP + .10) + V((0, .3, .24)), .035)
log(roof_at(-.02, 1.02), roof_at(1.02, 1.02), .06)
# the stovepipe, bent twice, with a hat
pipe = [V((.25, 2.35, 2.9)), V((.25, 2.33, 3.45)), V((.30, 2.28, 3.62)), V((.48, 2.2, 3.72)), V((.58, 2.18, 3.86)), V((.60, 2.18, 4.25))]; on('Tin').tube(spline(pipe, 26), .085, 14, v=4); [on('Iron').turn(p, [(.088, -.02), (.098, 0), (.088, .02)], 16) for p in (V((.25, 2.33, 3.3)), V((.60, 2.18, 4.12)))]; on('Tin').turn((.60, 2.18, 4.36), [(.17, -.02), (.175, -.01), (.02, .09), (0, .09)], 18); [on('Iron').tube([V((.60 + a, 2.18 + b, 4.22)), V((.60 + a * 1.3, 2.18 + b * 1.3, 4.36))], .005, 5) for a, b in ((.07, 0), (-.05, .06), (-.03, -.07))]

# ---- an awning of old sail over the bench on the right of the door
aw = Shape(); AX0, AX1 = -.02, 1.92
def awn(u, v): return V((AX0 + (AX1 - AX0) * u, HY - .02 - 1.12 * v, 2.36 - .34 * v - .12 * math.sin(u * math.pi) * (.35 + .65 * v) + .025 * math.sin(u * 14 + v * 2) * v))
aw.grid([[awn(u, v) for u in np.linspace(0, 1, 25)] for v in np.linspace(0, 1, 13)] + [[awn(u, 1) + V((0, -.02, -.05 - .06 * abs(math.sin(u * math.pi * 6)))) for u in np.linspace(0, 1, 25)]], False, False, u=2, v=1.2); S['Canvas'] = aw
ap0, ap1 = V((AX0 + .03, HY - 1.16, 0)), V((AX1 - .02, HY - 1.14, 0))
log(ap1 + V((.05, .02, -.05)), ap1 + V((.0, 0, 2.06)), .035, .030, 'PlankPale'); log(V((AX0 - .05, HY - 1.14, 2.03)), V((AX1 + .08, HY - 1.14, 2.02)), .024, .02, 'PlankPale'); log(lean(AX0 + .02, 1.35) + V((0, -.03, 0)), V((AX0, HY - 1.12, 2.0)), .022, .02, 'PlankPale'); log(V((AX1, HY, 0)), V((AX1 + .02, HY + .02, 2.4)), .045, .04)
for x in np.linspace(AX0 + .1, AX1 - .1, 8): wind(on('Rope'), awn((x - AX0) / (AX1 - AX0), 1) + V((0, -.005, .005)), (1, 0, 0), .030, 2, .005)
# back wall behind the bench, and the shelves with the lamps that are ill
x = .72
while x < AX1: w = R(.14, .20); board(on(random.choice(['Plank', 'PlankPale', 'PlankDark'])), (x + w / 2, HY + .05, .02), (x + w / 2 + R(-.01, .01), HY + .05, 2.36 + R(-.05, .05)), w, .026, (0, -1, 0), .010, .03); x += w + .008
for z, d in ((1.32, .26), (1.74, .24)): board(on('PlankPale'), (.70, HY - .09, z), (AX1 + .06, HY - .09, z + R(-.02, .02)), d, .030, warp=.016, bow=-.018); [on('Iron').tube([V((x, HY + .02, z - .16)), V((x, HY - .05, z - .10)), V((x, HY - .17, z - .018))], .007, 6) for x in (.85, 1.75)]
bz = .80; [board(on('Plank'), (.62, HY - .16 - .19 * i, bz + R(-.004, .004)), (AX1 + .02 + R(-.04, .04), HY - .16 - .19 * i, bz + R(-.004, .004)), .185, .040, warp=.010) for i in range(3)]; [log((x, yy, 0), (x, yy, bz - .02), .032, .036) for x in (.72, 1.80) for yy in (HY - .12, HY - .60)]; board(on('PlankDark'), (.70, HY - .62, .28), (1.84, HY - .60, .25), .12, .03, (0, -1, 0)); board(on('PlankPale'), (.66, HY - .36, .22), (1.86, HY - .36, .22), .46, .028)

# ---- the lamps, hung and stood everywhere
def stand(name, at, kind, k=1., turn=0., hang=False, lit=True):
    o = lamp(name, V(at), kind); H = {'round': .285, 'house': .232, 'jar': .20, 'bell': .293}[kind]; o.scale = (k,) * 3; o.rotation_euler = (R(-.05, .05), R(-.05, .05), turn); o.location = V(at) + V((0, 0, 0 if hang else H * k)); o['lit'] = lit; return o
n = 10
for at, kind, k, h, lit in [((.86, HY - .10, 1.335), 'round', .95, 0, 1), ((1.08, HY - .08, 1.335), 'jar', 1., 0, 0), ((1.30, HY - .11, 1.335), 'house', 1., 0, 1), ((1.54, HY - .09, 1.335), 'bell', .9, 0, 0), ((1.76, HY - .10, 1.335), 'jar', .9, 0, 1), ((.92, HY - .09, 1.755), 'jar', 1.1, 0, 1), ((1.18, HY - .09, 1.755), 'bell', .85, 0, 0), ((1.62, HY - .09, 1.755), 'round', 1., 0, 0),
                         ((1.60, HY - .40, .825), 'round', 1.15, 0, 1), ((-2.30, .98, .02), 'house', 1.5, 0, 1), ((-2.02, .86, .02), 'jar', 1.2, 0, 0), ((.40, HY - 1.12, 1.98), 'jar', 1.1, 1, 1), ((1.12, HY - 1.13, 1.94), 'round', 1.1, 1, 1), ((1.72, HY - 1.12, 1.98), 'house', .9, 1, 1), ((2.22, -1.42, .86), 'bell', 1.05, 1, 1), ((-2.42, -1.46, .80), 'round', 1.1, 1, 1)]:
    stand(str(n), at, kind, k, R(0, 3), bool(h), bool(lit)); n += 1
# the one that will not be counted: it has grown legs, and leaves while he looks up
run = stand('Run', (0, 0, 0), 'round', 1.0); run.location = (.98, -.62, .43); run.rotation_euler = (.10, -.12, .5); leg = Shape()
for i in range(5):
    a = i * 2 * math.pi / 5 + .3; d = V((math.cos(a), math.sin(a), 0)); lift = .07 if i in (1, 3) else 0; leg.tube(spline([d * .040 + V((0, 0, -.27)), d * .105 + V((0, 0, -.18)), d * .165 + V((0, 0, -.25)), d * .175 + V((0, 0, -.42 + lift)), d * .205 + V((0, 0, -.43 + lift))], 16), lambda t: .0065 - .002 * t, 7); leg.turn(d * .105 + V((0, 0, -.18)), [(.0, .011), (.009, .006), (.009, -.006), (0, -.011)], 8)
lg = leg.make('Run legs', BRASS); lg.parent = run

# ---- things
# oil can, funnel, rags, tools on the bench
def oil(c, k=1., ang=0.):
    c = V(c); on('Brass').turn(c, [(.0, .0), (.062 * k, .0), (.066 * k, .008), (.066 * k, .09 * k), (.058 * k, .105 * k), (.020 * k, .135 * k), (.016 * k, .16 * k), (0, .162 * k)], 20); d = V((math.cos(ang), math.sin(ang), 0)); on('Brass').tube([c + d * .055 * k + V((0, 0, .04 * k)), c + d * .13 * k + V((0, 0, .09 * k)), c + d * .20 * k + V((0, 0, .19 * k))], lambda t: .013 * k * (1 - .7 * t), 8); on('Brass').tube([c - d * .064 * k + V((0, 0, .02 * k)), c - d * .125 * k + V((0, 0, .05 * k)), c - d * .11 * k + V((0, 0, .12 * k)), c - d * .03 * k + V((0, 0, .13 * k))], .006 * k, 6)
oil((1.22, HY - .42, bz + .022), 1.1, 2.6); oil((-.05, .92, .0), 1.7, -.8); on('Tin').turn((.98, HY - .50, bz + .022), [(.055, .10), (.057, .098), (.012, .035), (.008, .0)], 16)
for at, tw in (((.80, HY - .46, bz + .02), .3), ((1.42, HY - .52, bz + .02), 1.2)): g = on('Linen'); c = V(at); g.grid([[c + V(((u - .5) * .20 + .02 * math.sin(v * 7), (v - .5) * .17, .012 + .030 * abs(mnoise.noise(V((u * 4 + tw, v * 4, tw)))) + .02 * math.exp(-((u - .5) ** 2 + (v - .5) ** 2) * 18))) for u in np.linspace(0, 1, 13)] for v in np.linspace(0, 1, 13)], False, False)
# jars where he keeps the light he has swept up
for i, (x, yy, z) in enumerate(((.78, HY - .40, .24), (.98, HY - .33, .24), (1.20, HY - .42, .24), (1.50, HY - .35, .24))):
    h = R(.16, .24); r = R(.055, .075); on('Tin').turn((x, yy, z + h), [(r * .85, -.004), (r * .85, .014), (0, .018)], 16); g = Shape(); g.turn((x, yy, z), [(0, .004), (r * .95, .004), (r, .02), (r, h * .86), (r * .8, h)], 18); g.make('Pot %d' % i, mat('Pot', (.25, .5, .45), .15, 0, (.25, .8, .62)))
# a barrel, a crate, rope, bucket, broom, ladder
def barrel(c, r, h):
    c = V(c); m = 15
    for i in range(m):
        a = 2 * math.pi * i / m; d = V((math.cos(a), math.sin(a), 0)); t = V((-d.y, d.x, 0)); w = 2 * math.pi * r / m * .5; rows = []
        for j in range(8): z = j / 7; rr = r * (.84 + .17 * math.sin(z * math.pi)); ww = w * rr / r * .98; e = R(-.004, .004) if j in (0, 7) else 0; rows.append([c + d * (rr + o_) + t * s_ * ww + V((0, 0, z * h + e)) for s_, o_ in ((-1, -.02), (1, -.02), (1, -.002), (.3, .002), (-.3, .002), (-1, -.002))])
        on('Plank' if i % 4 else 'PlankPale').grid(rows, True, True, None, .5, h)
    for z in (.10, .30, .70, .90): rr = r * (.84 + .17 * math.sin(z * math.pi)) + .006; on('Iron').turn(c + V((0, 0, z * h)), [(rr - .004, -.020), (rr + .001, -.018), (rr + .002, .018), (rr - .004, .020)], 30)
    on('PlankDark').grid([[c + V((math.cos(a) * r * k, math.sin(a) * r * k, h - .035)) for a in np.linspace(0, 6.283, 24, endpoint=False)] for k in (.86, .02)], True, False)
barrel((2.0, .52, 0), .26, .74)
def crate(c, sx, sy, sz, rot):
    c = V(c); q = Matrix.Rotation(rot, 3, 'Z'); f = lambda x, y, z: c + q @ V((x, y, z))
    for sd in (-1, 1):
        for i in range(3): z = sz * (.17 + .33 * i); board(on('PlankPale'), f(-sx / 2, sd * sy / 2, z), f(sx / 2, sd * sy / 2, z), sz * .30, .016, q @ V((0, sd, 0)), .006, .01, 3); board(on('PlankPale'), f(sd * sx / 2, -sy / 2, z), f(sd * sx / 2, sy / 2, z), sz * .30, .016, q @ V((sd, 0, 0)), .006, .01, 3)
        for t in (-1, 1): board(on('PlankDark'), f(t * (sx / 2 - .03), sd * (sy / 2 + .014), 0), f(t * (sx / 2 - .03), sd * (sy / 2 + .014), sz), .05, .016, q @ V((0, sd, 0)), .004, .01, 3)
    for i in range(3): board(on('PlankPale'), f(-sx / 2, (i - 1) * sy * .32, .02), f(sx / 2, (i - 1) * sy * .32, .02), sy * .3, .014, (0, 0, 1), .004, .01, 3)
crate((-2.12, .52, 0), .52, .40, .34, .25); crate((-2.02, .50, .345), .40, .32, .26, -.12)
for i in range(3): on('Rope').tube([V((1.62 + (.17 - .012 * i) * math.cos(a), -.05 + (.17 - .012 * i) * math.sin(a), .018 + .030 * i + .004 * a)) for a in np.linspace(0, 6.283 * 1.02, 30)], .017, 8, v=9)
rope([V((1.79, -.05, .10)), V((1.86, -.20, .03)), V((1.72, -.42, .014)), V((1.95, -.60, .014)), V((2.2, -.55, .014))], .017)
c = V((-.12, 1.02, 0)); on('Tin').turn(c + V((-.42, -.02, 0)), [(0, .01), (.10, .01), (.105, .0), (.145, .24), (.152, .245), (.150, .25), (.138, .24), (.10, .03), (0, .03)], 24); on('Iron').tube([c + V((-.42 + .148 * math.cos(a), -.02 - .03 * math.sin(a), .235 - .12 * math.sin(a))) for a in np.linspace(0, math.pi, 15)], .005, 6)
log((-1.98, HY - .22, .02), (-1.80, HY - .05, 1.42), .014, .013, 'PlankPale'); br = V((-1.98, HY - .22, .02)); [on('Straw').tube([br + V((.02, .02, .24)), br + V((R(-.03, .05), R(-.03, .03), .12)), br + V((R(-.12, .10), R(-.05, .05), -.0))], .0045, 4) for _ in range(60)]; wind(on('Rope'), br + V((.025, .025, .22)), (.12, .1, 1), .022, 4, .006)
for sx in (-.17, .17): log((2.16 + sx * .3, 1.05 + sx, -.02), (2.05 + sx * .3, 1.35 + sx, 2.9), .024, .021, 'PlankPale')
for i in range(9): z = .25 + i * .30; t = z / 2.9; a = V((2.16, 1.05, 0)).lerp(V((2.05, 1.35, 2.9)), t); on('PlankPale').tube([a + V((-.055, -.19, 0)), a + V((.055, .19, R(-.02, .02)))], .014, 7, v=.5)
# washing: long johns that wave, one sock, and a sock with a lamp in it
wl0, wl1 = V((AX1, HY - 1.14, 2.12)), V((2.75, -2.6, 2.55)); line = sag((-2.6, -.35, 2.92), (-.02, HY - 1.12, 2.10), .16, 30); rope(line, .006, 6)
def cloth_on(line, t, wide, pts, name, seed):
    """pts: rows of (left edge, right edge, drop) hung from the line at t"""
    i = t * (len(line) - 1); a = line[int(i)].lerp(line[min(int(i) + 1, len(line) - 1)], i % 1); d = (line[-1] - line[0]); d.z = 0; d.normalize(); q = d.cross(V((0, 0, 1))); g = on(name); rows = []
    for l, r, h in pts: rows.append([a + d * (l + (r - l) * u) + q * (.035 * math.sin(u * 9 + seed + h * 5) * min(1, h * 4) + .05 * h * math.sin(seed + h * 3)) - V((0, 0, h + .02 * math.sin(u * math.pi) * (h < .1))) for u in np.linspace(0, 1, 11)])
    g.grid(rows, False, False, u=1, v=2); return a
def rows(a, b, n): return [tuple(p + (q - p) * i / n for p, q in zip(a, b)) for i in range(n + 1)]
cloth_on(line, .30, 1, rows((-.17, .17, 0), (-.19, .19, .42), 6), 'Linen', 1.); cloth_on(line, .30, 1, rows((-.19, -.01, .42), (-.20, -.07, .95), 8), 'Linen', 1.4); cloth_on(line, .30, 1, rows((.01, .19, .42), (.06, .20, .90), 8), 'Linen', .7)
cloth_on(line, .55, 1, rows((-.055, .055, 0), (-.05, .05, .24), 5) + rows((-.05, .06, .26), (-.02, .16, .36), 3), 'WoolRed', 2.); cloth_on(line, .68, 1, rows((-.055, .055, 0), (-.05, .05, .22), 5) + rows((-.05, .06, .24), (-.02, .15, .33), 3), 'WoolOchre', 4.)
# strings of small lights up into the fog
for a, b, dr in ((V((.60, 2.18, 4.1)), V((3.9, -.4, 3.5)), .5), (roof_at(-.02, 1.0), V((-4.2, -1.6, 4.4)), .35)):
    q = sag(a, b, dr, 24); rope(q, .007, 5)
    for i in range(3, 23, 4): g = Shape(); g.turn(q[i] - V((0, 0, .075)), [(0, .05), (.018, .044), (.030, .018), (.030, -.008), (.016, -.032), (0, -.036)], 10); g.make('Bulb %d%d' % (int(dr * 100), i), mat('Bulb', (1, .6, .25), .3, 0, (1, .5, .16))); on('Iron').turn(q[i] - V((0, 0, .02)), [(.006, .0), (.014, -.006), (.018, -.028)], 8)
# forty years of counting, scratched beside the door: fives, and always one short
def chalk(a, b, r=.005): on('Chalk').tube([V(a), (V(a) + V(b)) / 2 + V((R(-.004, .004), 0, R(-.004, .004))), V(b)], r, 4, .4, up=V((0, 1, 0)))
for row in range(6):
    for c in range(3):
        x0, z0 = -.02 + c * .135 - .02 * row * 0, 1.42 - row * .115
        if row > 4 and c > 1: continue
        for i in range(4): p = lean(x0 + i * .022, z0); chalk(p + V((R(-.004, .004), -.019, 0)), p + V((R(-.004, .004), -.019, .075 + R(-.01, .01))))
        if not (row == 5 and c == 1): p = lean(x0, z0); chalk(p + V((-.012, -.021, .008)), p + V((.082, -.021, .068)))
q = lean(.16, .55); [chalk(q + V((a[0], -.02, a[1])), q + V((b[0], -.02, b[1])), .006) for a, b in (((0, .10), (.03, .13)), ((.03, .13), (.06, .10)), ((.06, .10), (.035, .055)), ((.035, .055), (.032, .035)), ((.030, .012), (.034, .004)))]

# ---- the rock behind and under, and the far side with its small lights
g = Shape(); rows_ = []
for j in range(46):
    z = -3.4 + 9.4 * j / 45; row = []
    for i in range(70):
        x = -6.2 + 12.4 * i / 69; p = V((x * .55, z * .42, 3.)); f = mnoise.fractal(p, 1., 2.1, 5) * .75 + abs(mnoise.noise(V((x * .9, z * .30, 7)))) * -.7; ledge = .28 * (math.floor(z * 1.3 + mnoise.noise(V((x * .4, 0, 1))) * 1.2) % 2); y_ = 2.62 + f * .7 + ledge + .06 * x * x * (1 if x < 0 else .7) * -.5 - .22 * max(0, z - 2.6) + .10 * max(0, -z); row.append(V((x, max(y_, 2.45 if -3.0 < x < 2.3 and -.3 < z < 3.8 else -9), z)))
    rows_.append(row)
g.grid(rows_[::-1], False, False); S['Rock'] = g
# far houses: only silhouettes and windows, for the fog to eat
far = Shape(); fw = Shape(); rr = random.Random(5)
for i in range(26):
    side = 1 if i % 3 else -1; x = side * rr.uniform(3.6, 11.5); yy = rr.uniform(5, 17); z = rr.uniform(-6, 7.5); w, d, h = rr.uniform(.9, 2.0), rr.uniform(.9, 1.6), rr.uniform(1.0, 2.4); ln = rr.uniform(-.12, .12); B = [V((x + a * w / 2 + ln * k, yy + b * d / 2, z + k)) for k in (0, h) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; n0 = len(far.v); far.v += B; far.root += [None] * 8
    for f in ((0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (3, 2, 1, 0)): far.f.append(tuple(n0 + t for t in f)); far.uv.append([(0, 0), (1, 0), (1, 1), (0, 1)])
    top = V((x + ln * h * 1.4, yy, z + h + rr.uniform(.6, 1.3))); e = [B[4 + t] + (B[4 + t] - V((x + ln * h, yy, z + h))) * .22 for t in range(4)]; far.grid([e, [top + V((a * .1, b * .1, 0)) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]], True, True)
    for _ in range(rr.randint(1, 3)): cx, cz = x + rr.uniform(-.32, .32) * w, z + rr.uniform(.3, .8) * h; r = rr.uniform(.07, .13); q = [V((cx + ln * (cz - z) + a * r, yy - d / 2 - .02, cz + b * r * 1.3)) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; n0 = len(fw.v); fw.v += q; fw.root += [None] * 4; fw.f.append((n0, n0 + 1, n0 + 2, n0 + 3)); fw.uv.append([(0, 0), (1, 0), (1, 1), (0, 1)])
    far.tube([V((x, yy, z + h)), V((x + rr.uniform(-.6, .6), yy + 1.5, z + h + rr.uniform(4, 8)))], .03, 5); far.tube([V((x - w * .4, yy, z)), V((x - w * .3, yy + 2.5, z - 1.6))], .06, 5)
for i in range(7): a = V((-11 + rr.uniform(-1, 1), rr.uniform(6, 16), rr.uniform(-2, 7))); b = V((11, rr.uniform(6, 16), rr.uniform(-2, 7))); far.tube(sag(a, b, rr.uniform(.8, 2.), 14), .022, 4)
far.make('Far', mat('Far', (.05, .055, .06), .9)); fw.make('Far windows', mat('FarPane', (1, .6, .3), .5, 0, (1, .5, .2)))

for name, s in S.items():
    if s.v: o = s.make('N ' + name, mat(name, (.2, .15, .1), .85))
    if name in ('Canvas', 'Linen', 'WoolRed', 'WoolOchre'): active(o); m = o.modifiers.new('t', 'SOLIDIFY'); m.thickness = .004; bpy.ops.object.modifier_apply(modifier='t')
bpy.data.objects['N Rock'].data.shade_smooth()
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(OUT + '/nook_1.blend')); T = {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bpy.data.objects if o.type == 'MESH'}; print('TRIS', sum(T.values()), {k: v for k, v in T.items() if v > 2500})
