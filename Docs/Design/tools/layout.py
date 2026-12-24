"""Authors and checks the world of the 15-minute sample.

Writes ../sample-layout.json (the data the build threads load) and ../images/map-*.png.
Coordinates are Unity metres, x east, z north, in the same space as the current valley.
Run: python layout.py
"""
import heapq
import json
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, ".."))

BOUNDS = dict(minX=-900, maxX=300, minZ=-300, maxZ=300)

# ---- roads -------------------------------------------------------------------------------
# kind: highway (carriageway 8), street (7 + two 2 m pavements), alley (3.6), track (4, rough)
WIDTH = dict(highway=10.0, street=11.0, alley=3.6, track=4.0, lane=7.0)
SPEED = dict(highway=17.0, street=11.0, alley=7.0, track=8.5, lane=11.0)  # sustained m/s in the old pickup

NODES = {
    # valley and highway
    "farm": (-24, -6), "h1": (-72, 4), "h2": (-128, 28), "h3": (-196, 68), "h4": (-276, 88),
    "h5": (-348, 70), "h6": (-404, 26), "h7": (-470, 8), "h8": (-532, 4), "gate": (-590, -5),
    # ford track: slower than the highway, but it misses the bridge
    "t1": (-196, 26), "t2": (-268, 4), "t3": (-338, 2),
    # city grid: columns a..d west from the gate, rows 1..4 north from the quay road
    "a1": (-590, -70), "a3": (-590, 55), "a4": (-590, 110),
    "b1": (-660, -70), "b2": (-660, -5), "b3": (-660, 55), "b4": (-660, 110),
    "c1": (-730, -70), "c2": (-730, -5), "c3": (-730, 55), "c4": (-730, 110),
    "d1": (-800, -70), "d2": (-800, -5), "d3": (-800, 55), "d4": (-800, 110),
    # alleys and drive-through gaps
    "al1s": (-625, 55), "al1n": (-625, 110),
    "al2w": (-730, -38), "al2e": (-660, -38),
    "al3s": (-765, -5), "al3n": (-765, 55),
    "al4w": (-800, -38),
    "hallw": (-730, 25), "halle": (-660, 25),
    # mountain lane: up from the canteen, over the top, down to the city gate
    "m1": (-432, 88), "m2": (-372, 140), "m3": (-445, 172), "m4": (-375, 222), "peak": (-465, 262),
    "m6": (-545, 232), "m7": (-500, 190), "m8": (-575, 165), "m9": (-515, 118), "m10": (-550, 60),
    # headland lane with the lighthouse
    "n1": (-806, 165), "light": (-848, 222), "n3": (-775, 238), "n4": (-700, 205), "n5": (-668, 158),
    # beach lane
    "s1": (-804, -125), "s2": (-770, -178), "s3": (-690, -192), "s4": (-620, -150),
    # quarry and the old airstrip
    "q1": (-528, -60), "q2": (-495, -125), "pit": (-445, -165), "q4": (-385, -125),
    "r1": (-400, -235), "r2": (-545, -228),
    # olive estate
    "e1": (-212, 125), "e2": (-252, 150),
}
# Road height in metres. Nodes not listed are at 0, the level of the valley and the city.
LEVEL = {"h3": 4, "h4": 8, "h5": 10, "h6": 6, "h7": 3, "h8": 1, "m1": 12, "m2": 22, "m3": 32, "m4": 43,
         "peak": 55, "m6": 44, "m7": 36, "m8": 26, "m9": 17, "m10": 8, "n1": 6, "light": 13, "n3": 11,
         "n4": 8, "n5": 4, "q1": 4, "q2": 8, "pit": 2, "q4": 6, "r1": 3, "r2": 2, "e1": 7, "e2": 8}
STEEPEST = dict(highway=.08, street=.02, alley=.02, track=.2, lane=.15)
# Hills on top of the road heights: x, z, reach, height.
HILLS = [(-470, 245, 95, 60), (-395, 185, 60, 26), (-565, 215, 55, 26), (-850, 232, 45, 15), (-725, 232, 60, 13),
         (-225, 165, 48, 9), (-520, -105, 46, 14), (-405, -190, 42, 15), (-485, -200, 38, 12), (-300, 265, 60, 22),
         (-345, 110, 45, 12), (-250, -30, 45, 7), (-560, -190, 40, 6), (-390, -60, 45, 8)]
COAST = [(-830, 300), (-885, 252), (-882, 212), (-836, 170), (-818, 112), (-812, -80), (-822, -130),
         (-803, -192), (-735, -216), (-650, -216), (-592, -240), (-566, -268), (-550, -300)]
SEA_LEVEL = -1.5
TOO_STEEP = 40  # degrees; steeper ground is a wall for feet and wheels
EDGES = [("farm", "h1", "highway"), ("h1", "h2", "highway"), ("h2", "h3", "highway"),
         ("h3", "h4", "highway"), ("h4", "h5", "highway"), ("h5", "h6", "highway"),
         ("h6", "h7", "highway"), ("h7", "h8", "highway"), ("h8", "gate", "highway"),
         ("h2", "t1", "track"), ("t1", "t2", "track"), ("t2", "t3", "track"), ("t3", "h6", "track"),
         ("a1", "gate", "street"), ("gate", "a3", "street"), ("a3", "a4", "street"),
         ("b1", "al2e", "street"), ("al2e", "b2", "street"), ("b2", "halle", "street"),
         ("halle", "b3", "street"), ("b3", "b4", "street"),
         ("c1", "al2w", "street"), ("al2w", "c2", "street"), ("c2", "hallw", "street"),
         ("hallw", "c3", "street"), ("c3", "c4", "street"),
         ("d1", "al4w", "street"), ("al4w", "d2", "street"), ("d2", "d3", "street"), ("d3", "d4", "street"),
         ("a1", "b1", "street"), ("b1", "c1", "street"), ("c1", "d1", "street"),
         ("gate", "b2", "street"), ("b2", "c2", "street"), ("c2", "al3s", "street"), ("al3s", "d2", "street"),
         ("a3", "al1s", "street"), ("al1s", "b3", "street"), ("b3", "c3", "street"),
         ("c3", "al3n", "street"), ("al3n", "d3", "street"),
         ("a4", "al1n", "street"), ("al1n", "b4", "street"), ("b4", "c4", "street"), ("c4", "d4", "street"),
         ("al1s", "al1n", "alley"), ("al2w", "al2e", "alley"), ("al3s", "al3n", "alley"),
         ("al4w", "al2w", "alley"), ("hallw", "halle", "alley"),
         ("h6", "m1", "lane"), ("m1", "m2", "lane"), ("m2", "m3", "lane"), ("m3", "m4", "lane"),
         ("m4", "peak", "lane"), ("peak", "m6", "lane"), ("m6", "m7", "lane"), ("m7", "m8", "lane"),
         ("m8", "m9", "lane"), ("m9", "m10", "lane"), ("m10", "h8", "lane"),
         ("d4", "n1", "lane"), ("n1", "light", "lane"), ("light", "n3", "lane"), ("n3", "n4", "lane"),
         ("n4", "n5", "lane"), ("n5", "b4", "lane"),
         ("d1", "s1", "lane"), ("s1", "s2", "lane"), ("s2", "s3", "lane"), ("s3", "s4", "lane"), ("s4", "a1", "lane"),
         ("h8", "q1", "track"), ("q1", "q2", "track"), ("q2", "pit", "track"), ("pit", "q4", "track"),
         ("q4", "t3", "track"), ("pit", "r1", "track"), ("r1", "r2", "track"), ("r2", "s4", "track"),
         ("h3", "e1", "track"), ("e1", "e2", "track"), ("e2", "h4", "track")]

# Country roads are authored as a few points and bent into smooth curves through them. The airstrip r1-r2 is left out: it is straight.
CURVES = [["farm", "h1", "h2", "h3", "h4", "h5", "h6", "h7", "h8", "gate"], ["h2", "t1", "t2", "t3", "h6"],
          ["h6", "m1", "m2", "m3", "m4", "peak", "m6", "m7", "m8", "m9", "m10", "h8"],
          ["d4", "n1", "light", "n3", "n4", "n5", "b4"], ["d1", "s1", "s2", "s3", "s4", "a1"],
          ["h8", "q1", "q2", "pit", "q4", "t3"], ["pit", "r1"], ["r2", "s4"], ["h3", "e1", "e2", "h4"]]


def bend():
    kinds = {frozenset(e[:2]): e[2] for e in EDGES}
    for chain in CURVES:
        pts = [NODES[n] for n in chain]
        for i in range(len(chain) - 1):
            a, b = chain[i], chain[i + 1]
            p0, p1, p2, p3 = pts[max(0, i - 1)], pts[i], pts[i + 1], pts[min(len(pts) - 1, i + 2)]
            span = math.hypot(p2[0] - p1[0], p2[1] - p1[1])

            def slope(u, v):  # tangent along u-v, as long as the piece it shapes
                m = math.hypot(v[0] - u[0], v[1] - u[1])
                return (v[0] - u[0]) / m * span * .9, (v[1] - u[1]) / m * span * .9
            t1, t2 = slope(p0, p2), slope(p1, p3)
            count = max(2, round(span / 12))
            kind = kinds[frozenset((a, b))]
            names = [a] + [f"{a}.{b}.{j}" for j in range(1, count)] + [b]
            for j in range(1, count):
                t = j / count
                w = (2 * t ** 3 - 3 * t * t + 1, t ** 3 - 2 * t * t + t, 3 * t * t - 2 * t ** 3, t ** 3 - t * t)
                NODES[names[j]] = tuple(round(w[0] * p1[k] + w[1] * t1[k] + w[2] * p2[k] + w[3] * t2[k], 2) for k in (0, 1))
            run = [0]
            for u, v in zip(names, names[1:]):
                run.append(run[-1] + math.hypot(NODES[u][0] - NODES[v][0], NODES[u][1] - NODES[v][1]))
            for j in range(1, count):
                LEVEL[names[j]] = round(LEVEL.get(a, 0) + (LEVEL.get(b, 0) - LEVEL.get(a, 0)) * run[j] / run[-1], 2)
            EDGES[:] = [e for e in EDGES if {e[0], e[1]} != {a, b}] + [(u, v, kind) for u, v in zip(names, names[1:])]


bend()

# ---- buildings: id, use, x0, z0, x1, z1, height, roof ---------------------------------------
B = []


def add(id_, use, x0, z0, x1, z1, h, roof="gable"):
    B.append(dict(id=id_, use=use, x=(x0 + x1) / 2, z=(z0 + z1) / 2, halfX=(x1 - x0) / 2,
                  halfZ=(z1 - z0) / 2, height=h, roof=roof))


# Block A-south: courier yard and stores
add("depot", "courier depot", -652, -30, -624, -13, 7, "flat")
add("depot-store", "warehouse", -652, -62, -632, -38, 8)
add("south-flats-1", "flats", -618, -62, -598, -44, 11)
add("south-flats-2", "flats", -618, -36, -598, -13, 10)
# Block A-middle: garage, fuel, wash
add("garage", "garage", -622, 24, -598, 47, 6, "flat")
add("wash", "car wash", -650, 34, -632, 41, 4.5, "flat")
add("kiosk", "fuel kiosk", -612, 3, -602, 12, 4, "flat")
# Block A-north: flats split by an alley
add("north-flats-1", "flats", -619, 63, -598, 102, 13)
add("north-flats-2", "flats", -652, 63, -631, 80, 12)
add("north-flats-3", "flats", -652, 86, -631, 102, 12)
# Block B-south: shops over an alley
add("shop-row-1", "shops", -722, -62, -698, -42, 9)
add("shop-row-2", "shops", -692, -62, -668, -42, 10)
add("general", "general shop", -722, -34, -698, -13, 9)
add("flats-b", "flats", -692, -34, -668, -13, 12)
# Block B-middle: Market Square and the covered hall (drive-through between the two halves)
add("hall-south", "market hall", -716, 16, -674, 22.5, 8)
add("hall-north", "market hall", -716, 27.5, -674, 34, 8)
# Block B-north: bank and offices
add("bank", "bank", -710, 63, -684, 82, 12, "flat")
add("office-b1", "offices", -722, 86, -698, 102, 14)
add("office-b2", "offices", -692, 86, -668, 102, 13)
# Block C-south: quay sheds and container yard
add("shed-1", "quay shed", -792, -62, -768, -44, 8)
add("shed-2", "quay shed", -760, -62, -738, -44, 8)
add("shed-3", "quay shed", -760, -32, -738, -13, 8)
add("boxes-1", "containers", -792, -31, -778, -28, 5, "flat")
add("boxes-2", "containers", -792, -17, -778, -14, 5, "flat")
# Block C-middle: restaurant and flats either side of an alley
add("restaurant", "restaurant", -759, 3, -738, 18, 8)
add("flats-c1", "flats", -759, 26, -738, 47, 12)
add("flats-c2", "flats", -792, 3, -771, 22, 11)
add("flats-c3", "flats", -792, 30, -771, 47, 12)
# Block C-north: police post and flats
add("police", "police post", -756, 63, -738, 80, 8, "flat")
add("flats-c4", "flats", -792, 63, -768, 80, 12)
add("flats-c5", "flats", -792, 87, -738, 102, 13)

POI = [
    ("farmgate", "Farm gate", -24, -1, 4.0), ("canteen", "Roadside canteen", -404, 36, 4.0),
    ("fuel", "Fuel pumps", -625, 8, 4.5), ("garagedoor", "Garage", -610, 20, 3.5),
    ("depotdoor", "Parcel depot", -638, -10.5, 3.5), ("restaurantdoor", "The Blue Table", -748, 0.8, 3.5),
    ("bankdoor", "Bank", -697, 60.8, 3.5), ("bankmachine", "Bank machine", -688, 60.8, 3.0),
    ("policedoor", "Police post", -747, 60.8, 3.5), ("generaldoor", "General shop", -710, -10.8, 3.5),
    ("dropA", "Flat 3, North Street", -608, 60.8, 3.0), ("dropB", "Shop Row", -680, -64.2, 3.0),
    ("dropC", "Harbour flats", -781, 0.8, 3.0), ("dropD", "Office stair", -680, 104.2, 3.0),
    ("dock", "Rook's dock", -770, -23, 4.0), ("lockup", "Lock-up", -608, 104.2, 3.0),
    ("home", "Cottage strongbox", -7, 3, 3.0),
]
HIDES = [("hall", "Covered market hall", -695, 25, 6.0), ("washbay", "Behind the car wash", -641, 44.5, 4.0),
         ("yard", "Container yard", -785, -23, 6.0), ("court", "North court", -641, 83, 4.0),
         ("canteenyard", "Behind the canteen", -404, 45, 5.0)]
# Things to do: id, Greek name on the map, x, z, radius, which of the four kits runs it.
FUN = [("lookout", "Κορυφή: βλέπεις όλο τον κόσμο", -472, 268, 6, "find"),
       ("descent", "Κατάβαση του βουνού με χρονόμετρο", -452, 256, 5, "race"),
       ("lighthouse", "Φάρος", -858, 229, 6, "find"),
       ("pier", "Ψάρεμα στην προβλήτα", -808, -112, 5, "work"),
       ("wreck", "Ναυάγιο στην παραλία", -757, -200, 7, "find"),
       ("beachbar", "Μπαρ στην παραλία", -688, -202, 6, "deal"),
       ("jumps", "Λατομείο: άλματα με το αγροτικό", -445, -165, 8, "race"),
       ("airstrip", "Παλιός αεροδιάδρομος: κόντρες", -472, -231.5, 8, "race"),
       ("tower", "Παλιός πύργος", -516, -96, 6, "find"),
       ("waterfall", "Καταρράκτης με σπηλιά", -290, 186, 6, "find"),
       ("estate", "Κτήμα με ελιές: μεροκάματο", -230, 146, 6, "work"),
       ("dog", "Ο αδέσποτος σκύλος", -396, 46, 5, "find"),
       ("market", "Παζάρι στην πλατεία", -695, 46, 6, "deal"),
       ("nightrace", "Νυχτερινή κόντρα στην πόλη", -794, -50, 5, "race"),
       ("paint", "Βάψιμο και βελτίωση αγροτικού", -610, 15, 4, "deal"),
       ("stand", "Δικός σου πάγκος στον δρόμο", -150, 52, 6, "deal"),
       ("ford", "Πέρασμα στο ποτάμι", -296, 3, 6, "find")]
# On the map now, built after the sample.
LATER = {"airstrip", "nightrace", "beachbar", "market", "paint"}
PARTS = [("lighthouse", "φάρος"), ("wreck", "ναυάγιο"), ("jumps", "λατομείο"), ("waterfall", "καταρράκτης"),
         ("estate", "κτήμα")]
RIVER = [(-300, 300), (-306, 170), (-300, 88), (-308, 40), (-303, 0), (-318, -120), (-330, -300)]


def dist(a, b):
    return math.hypot(a[0] - b[0], a[1] - b[1])


def seg_point(p, a, b):
    ax, az = a
    dx, dz = b[0] - ax, b[1] - az
    t = max(0, min(1, ((p[0] - ax) * dx + (p[1] - az) * dz) / (dx * dx + dz * dz)))
    return math.hypot(p[0] - ax - t * dx, p[1] - az - t * dz), t


def in_sea(x, z):
    """True west and south of the coast line."""
    ring = COAST + [(-1000, -300), (-1000, 300)]
    inside = False
    for (x1, z1), (x2, z2) in zip(ring, ring[1:] + ring[:1]):
        if (z1 > z) != (z2 > z) and x < (x2 - x1) * (z - z1) / (z2 - z1) + x1:
            inside = not inside
    return inside


def ground(x, z):
    """Ground height in metres. x and z may be numbers or numpy arrays of one shape.

    Hills fade out over the valley and the city, the river cuts through, and close to a road the
    road's own height wins, so a wheel never meets a step.
    """
    shape = np.broadcast(x, z).shape
    x, z = (np.broadcast_to(np.asarray(v, float), shape).reshape(-1) for v in (x, z))
    hills = np.zeros(np.broadcast(x, z).shape)
    for hx, hz, reach, h in HILLS:
        hills = hills + h * np.exp(-((x - hx) ** 2 + (z - hz) ** 2) / reach ** 2)
    outside = np.hypot(np.maximum(0, np.abs(x + 695) - 115), np.maximum(0, np.abs(z - 20) - 98))
    hills = hills * np.clip(outside / 40, 0, 1) * np.clip((-110 - x) / 60, 0, 1)
    river = np.full(hills.shape, 1e9)
    for a, b in zip(RIVER, RIVER[1:]):
        t = np.clip(((x - a[0]) * (b[0] - a[0]) + (z - a[1]) * (b[1] - a[1])) / dist(a, b) ** 2, 0, 1)
        river = np.minimum(river, np.hypot(x - a[0] - t * (b[0] - a[0]), z - a[1] - t * (b[1] - a[1])))
    bed = np.where(z > 188, 12.0, SEA_LEVEL)
    cut = np.clip((river - 7) / 12, 0, 1)
    h = bed + (hills - bed) * cut * cut * (3 - 2 * cut)
    near, level, half = np.full(hills.shape, 1e9), np.zeros(hills.shape), np.full(hills.shape, 5.0)
    for a, b, k in EDGES:
        p, q = NODES[a], NODES[b]
        # a road shapes the ground up to 23 m away, so points beyond 32 m can be skipped
        i = np.nonzero((x > min(p[0], q[0]) - 32) & (x < max(p[0], q[0]) + 32)
                       & (z > min(p[1], q[1]) - 32) & (z < max(p[1], q[1]) + 32))[0]
        t = np.clip(((x[i] - p[0]) * (q[0] - p[0]) + (z[i] - p[1]) * (q[1] - p[1])) / dist(p, q) ** 2, 0, 1)
        d = np.hypot(x[i] - p[0] - t * (q[0] - p[0]), z[i] - p[1] - t * (q[1] - p[1]))
        closer = d < near[i]
        i, t = i[closer], t[closer]
        near[i] = d[closer]
        level[i] = LEVEL.get(a, 0) + t * (LEVEL.get(b, 0) - LEVEL.get(a, 0))
        half[i] = WIDTH[k] / 2
    away = np.clip((near - half - 1.5) / 16, 0, 1)
    return (level + (h - level) * away * away * (3 - 2 * away)).reshape(shape)


def cut_off():
    """Things to do that nobody can walk to from the farm: steep ground, water and walls are solid."""
    x0, z0, step = BOUNDS["minX"], BOUNDS["minZ"], 2
    xs, zs = np.meshgrid(np.arange(x0, BOUNDS["maxX"] + 1, step), np.arange(z0, BOUNDS["maxZ"] + 1, step))
    gz, gx = np.gradient(ground(xs, zs), step)
    free = np.degrees(np.arctan(np.hypot(gx, gz))) < TOO_STEEP
    road = np.zeros(xs.shape, bool)
    for a, b, k in EDGES:
        p, q = NODES[a], NODES[b]
        t = np.clip(((xs - p[0]) * (q[0] - p[0]) + (zs - p[1]) * (q[1] - p[1])) / dist(p, q) ** 2, 0, 1)
        road |= np.hypot(xs - p[0] - t * (q[0] - p[0]), zs - p[1] - t * (q[1] - p[1])) < WIDTH[k] / 2
    for a, b in zip(RIVER, RIVER[1:]):
        t = np.clip(((xs - a[0]) * (b[0] - a[0]) + (zs - a[1]) * (b[1] - a[1])) / dist(a, b) ** 2, 0, 1)
        free &= np.hypot(xs - a[0] - t * (b[0] - a[0]), zs - a[1] - t * (b[1] - a[1])) > 6.5
    for b in B:
        free &= (np.abs(xs - b["x"]) > b["halfX"]) | (np.abs(zs - b["z"]) > b["halfZ"])
    free |= road
    for j, i in np.argwhere(free):
        if xs[j, i] < -560 and in_sea(xs[j, i], zs[j, i]):
            free[j, i] = False
    start = (round((0 - z0) / step), round((-24 - x0) / step))
    seen, queue = np.zeros(xs.shape, bool), [start]
    seen[start] = True
    while queue:
        j, i = queue.pop()
        for v, u in ((j + 1, i), (j - 1, i), (j, i + 1), (j, i - 1)):
            if 0 <= v < free.shape[0] and 0 <= u < free.shape[1] and free[v, u] and not seen[v, u]:
                seen[v, u] = True
                queue.append((v, u))
    return [id_ for id_, _, x, z, r, _ in FUN
            if not (seen & (np.hypot(xs - x, zs - z) <= r)).any()]


def rect_seg_gap(b, a, c):
    """Smallest distance from an axis-aligned rectangle to a segment, sampled every 0.25 m."""
    n = max(2, int(dist(a, c) / .25))
    best = 1e9
    for i in range(n + 1):
        x = a[0] + (c[0] - a[0]) * i / n
        z = a[1] + (c[1] - a[1]) * i / n
        best = min(best, math.hypot(max(0, abs(x - b["x"]) - b["halfX"]), max(0, abs(z - b["z"]) - b["halfZ"])))
    return best


def attach(point):
    """Nearest road point: (gap, edge, t)."""
    best = None
    for e in EDGES:
        d, t = seg_point(point, NODES[e[0]], NODES[e[1]])
        if best is None or d < best[0]:
            best = (d, e, t)
    return best


def route(p, q, kinds=("highway", "street", "alley", "track")):
    """Fastest drive between two world points: (metres, seconds)."""
    graph = {}

    def link(a, b, m, k):
        graph.setdefault(a, []).append((b, m, m / SPEED[k]))
        graph.setdefault(b, []).append((a, m, m / SPEED[k]))
    for a, b, k in EDGES:
        if k in kinds:
            link(a, b, dist(NODES[a], NODES[b]), k)
    ends = []
    for name, pt in (("P", p), ("Q", q)):
        cand = [(seg_point(pt, NODES[e[0]], NODES[e[1]]), e) for e in EDGES if e[2] in kinds]
        (d, t), e = min(cand, key=lambda c: c[0][0])
        full = dist(NODES[e[0]], NODES[e[1]])
        link(name, e[0], full * t, e[2])
        link(name, e[1], full * (1 - t), e[2])
        ends.append((e, t, full))
    if ends[0][0] == ends[1][0]:
        link("P", "Q", abs(ends[0][1] - ends[1][1]) * ends[0][2], ends[0][0][2])
    heap, seen = [(0.0, 0.0, "P")], set()
    while heap:
        s, m, n = heapq.heappop(heap)
        if n == "Q":
            return m, s
        if n in seen:
            continue
        seen.add(n)
        for o, dm, ds in graph.get(n, []):
            if o not in seen:
                heapq.heappush(heap, (s + ds, m + dm, o))
    return None


def crosses(a, b, c, d):
    def side(p, q, s):
        return (q[0] - p[0]) * (s[1] - p[1]) - (q[1] - p[1]) * (s[0] - p[0])
    return side(a, b, c) * side(a, b, d) < 0 and side(c, d, a) * side(c, d, b) < 0


def emptiest():
    """The road spot farthest from anything to do: (metres, x, z). Work on the farm and in the shops counts."""
    spots = [(x, z) for _, _, x, z, _, _ in FUN] + [(x, z) for _, _, x, z, _ in POI] + [(0, 34)]
    worst = (0, 0, 0)
    for a, b, _ in EDGES:
        steps = max(2, int(dist(NODES[a], NODES[b]) / 5))
        for i in range(steps + 1):
            p = tuple(NODES[a][j] + (NODES[b][j] - NODES[a][j]) * i / steps for j in (0, 1))
            worst = max(worst, (min(dist(p, s) for s in spots), *p))
    return worst


def check():
    problems = []
    for b in B:
        for a, c, k in EDGES:
            gap = rect_seg_gap(b, NODES[a], NODES[c])
            if gap < WIDTH[k] / 2 - .01:
                problems.append(f"{b['id']} is {gap:.1f} m from the centre of {k} {a}-{c}, needs {WIDTH[k] / 2}")
    for i, b in enumerate(B):
        for c in B[i + 1:]:
            if abs(b["x"] - c["x"]) < b["halfX"] + c["halfX"] and abs(b["z"] - c["z"]) < b["halfZ"] + c["halfZ"]:
                problems.append(f"{b['id']} overlaps {c['id']}")
    for id_, _, x, z, r in POI + HIDES:
        for b in B:
            if abs(x - b["x"]) < b["halfX"] and abs(z - b["z"]) < b["halfZ"]:
                problems.append(f"{id_} is inside {b['id']}")
        gap = attach((x, z))[0]
        if gap > 22 and id_ != "home":
            problems.append(f"{id_} is {gap:.1f} m from any road")
        if not (BOUNDS["minX"] < x < BOUNDS["maxX"] and BOUNDS["minZ"] < z < BOUNDS["maxZ"]):
            problems.append(f"{id_} is out of bounds")
    # Seeded regions can reach these far edges (WorldGen.Site: centre +-2, radius + spread / 8).
    for name, cx, cz, r in (("Wood", -173.1, -92.0, 58 + 70 / 8), ("Meadow", -90.1, 169.5, 55 + 66 / 8)):
        for a, b, k in EDGES:
            gap = seg_point((cx, cz), NODES[a], NODES[b])[0] - r - 2.9 - WIDTH[k] / 2
            if gap < 0:
                problems.append(f"road {a}-{b} can enter {name} by {-gap:.1f} m")
    for a, b, k in EDGES:
        grade = abs(LEVEL.get(a, 0) - LEVEL.get(b, 0)) / dist(NODES[a], NODES[b])
        if grade > STEEPEST[k]:
            problems.append(f"{k} {a}-{b} climbs {grade:.0%}, limit {STEEPEST[k]:.0%}")
        steps = max(2, int(dist(NODES[a], NODES[b]) / 3))
        for i in range(steps + 1):
            x = NODES[a][0] + (NODES[b][0] - NODES[a][0]) * i / steps
            z = NODES[a][1] + (NODES[b][1] - NODES[a][1]) * i / steps
            if in_sea(x, z):
                problems.append(f"{k} {a}-{b} runs into the sea at {x:.0f}, {z:.0f}")
                break
    for i, (a, b, k) in enumerate(EDGES):
        for c, d, k2 in EDGES[i + 1:]:
            if not {a, b} & {c, d} and crosses(NODES[a], NODES[b], NODES[c], NODES[d]):
                problems.append(f"{a}-{b} crosses {c}-{d} without a junction")
    for id_, _, x, z, r, _ in FUN:
        if in_sea(x, z) or any(abs(x - b["x"]) < b["halfX"] and abs(z - b["z"]) < b["halfZ"] for b in B):
            problems.append(f"{id_} is in the sea or inside a building")
        if attach((x, z))[0] > 60:  # a minute on foot is fine, a hike is not
            problems.append(f"{id_} is {attach((x, z))[0]:.0f} m from any road")
    problems += [f"{i} cannot be reached on foot from the farm" for i in cut_off()]
    degree = {}
    for a, b, _ in EDGES:
        degree[a] = degree.get(a, 0) + 1
        degree[b] = degree.get(b, 0) + 1
    for n, d in degree.items():
        if d == 1 and n != "farm":
            problems.append(f"dead end at {n}")
    return problems


def write_json():
    data = dict(version=2, note="Generated by tools/layout.py. Edit the script, not this file.",
                bounds=BOUNDS,
                roadKinds=[dict(kind=k, width=WIDTH[k], pickupSpeed=SPEED[k]) for k in WIDTH],
                nodes=[dict(id=k, x=v[0], z=v[1], y=LEVEL.get(k, 0)) for k, v in NODES.items()],
                roads=[dict(a=a, b=b, kind=k) for a, b, k in EDGES],
                buildings=B,
                points=[dict(id=i, label=l, x=x, z=z, radius=r) for i, l, x, z, r in POI],
                hides=[dict(id=i, label=l, x=x, z=z, radius=r) for i, l, x, z, r in HIDES],
                river=[dict(x=x, z=z) for x, z in RIVER], coast=[dict(x=x, z=z) for x, z in COAST],
                seaLevel=SEA_LEVEL, hills=[dict(x=x, z=z, reach=r, height=h) for x, z, r, h in HILLS],
                activities=[dict(id=i, x=x, z=z, radius=r, kit=k, inSample=i not in LATER) for i, _, x, z, r, k in FUN],
                motorcycleParts=[i for i, _ in PARTS], tooSteepDegrees=TOO_STEEP,
                groundSamples=[dict(x=x, z=z, y=round(float(ground(x, z)), 3))
                               for x in range(-880, 300, 118) for z in range(-280, 300, 116)])
    with open(os.path.join(OUT, "sample-layout.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, indent=1)
        f.write("\n")


# ---- drawing -----------------------------------------------------------------------------
INK, PAPER, GRASS, ROAD, PAVE = "#2B2A28", "#F4ECDC", "#C9CFA0", "#8D8A84", "#D9D0BF"
USE_COLOUR = {"flats": "#D8A27A", "offices": "#B98F73", "warehouse": "#A9907A", "quay shed": "#A9907A",
              "containers": "#6F8C8F", "shops": "#D8A27A", "market hall": "#C4643F"}
KEY_COLOUR = "#3F6B62"
GREEK = {"courier depot": "δέματα", "garage": "συνεργείο", "car wash": "πλυντήριο", "fuel kiosk": "καύσιμα",
         "general shop": "μαγαζί", "bank": "τράπεζα", "restaurant": "εστιατόριο", "police post": "αστυνομία"}


def font(size, bold=False):
    return ImageFont.truetype("C:/Windows/Fonts/" + ("segoeuib.ttf" if bold else "segoeui.ttf"), size)


def draw(path, x0, z0, x1, z1, scale, labels, title, city):
    s = 2
    top = 64
    w, h = int((x1 - x0) * scale), int((z1 - z0) * scale) + top
    im = Image.new("RGB", (w * s, h * s), GRASS)
    d = ImageDraw.Draw(im)

    def px(x, z):
        return ((x - x0) * scale * s, ((z1 - z) * scale + top) * s)

    def line(pts, width, col):
        pts = [px(*p) for p in pts]
        d.line(pts, fill=col, width=max(1, int(width * scale * s)), joint="curve")
        r = width * scale * s / 2
        for p in pts:
            d.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=col)
    if not city:
        for cx, cz, r, col in ((-173, -92, 58, "#A9B984"), (-90, 170, 55, "#DBD8A4"), (-8, -224, 64, "#C4C2B4"),
                               (-21, 205, 60, "#9DB08A")):
            a, b = px(cx - r, cz + r), px(cx + r, cz - r)
            d.ellipse([*a, *b], fill=col)
    else:
        d.rectangle([*px(-900, 300), *px(-812, -300)], fill="#9DBDBE")
        d.rectangle([*px(-812, 116), *px(-584, -78)], fill="#E3DAC8")
    line(RIVER, 14, "#9DBDBE")
    for k, col in (("track", "#B79B72"),):
        for a, b, kk in EDGES:
            if kk == k:
                line([NODES[a], NODES[b]], WIDTH[k] + (0 if city else 2), col)
    for a, b, k in EDGES:
        if k == "street":
            line([NODES[a], NODES[b]], WIDTH[k], PAVE)
    for a, b, k in EDGES:
        if k in ("highway", "street", "alley"):
            wide = dict(highway=8, street=7, alley=3.6)[k] + (0 if city else 3)
            line([NODES[a], NODES[b]], wide, "#A8A198" if k == "alley" else ROAD)
    for b in B:
        a, c = px(b["x"] - b["halfX"], b["z"] + b["halfZ"]), px(b["x"] + b["halfX"], b["z"] - b["halfZ"])
        d.rectangle([*a, *c], fill=USE_COLOUR.get(b["use"], KEY_COLOUR), outline=INK, width=s)
        if city and b["use"] not in USE_COLOUR:
            f = font(12 * s, True)
            words = GREEK[b["use"]].split()
            for i, wd in enumerate(words):
                tw = d.textlength(wd, font=f)
                d.text(((a[0] + c[0]) / 2 - tw / 2, (a[1] + c[1]) / 2 - (len(words) * 14 * s) / 2 + i * 14 * s),
                       wd, font=f, fill="white")
    if city:
        for i, l, x, z, r in HIDES:
            p = px(x, z)
            rr = r * scale * s
            if x0 < x < x1:
                d.ellipse([p[0] - rr, p[1] - rr, p[0] + rr, p[1] + rr], outline="#5B3A78", width=3 * s)
    for id_, text, x, z, dx, dz in labels:
        p = px(x, z)
        r = 5 * s
        d.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill="#C4643F", outline="white", width=s)
        f = font(14 * s, True)
        tw = d.textlength(text, font=f)
        tx, tz = p[0] + dx * s, p[1] + dz * s
        d.rectangle([tx - 5 * s, tz - 2 * s, tx + tw + 5 * s, tz + 19 * s], fill=PAPER, outline=INK, width=1)
        d.text((tx, tz - 1 * s), text, font=f, fill=INK)
    d.rectangle([0, 0, w * s, top * s], fill=PAPER)
    d.text((18 * s, 14 * s), title, font=font(22 * s, True), fill=INK)
    bar = 100 if not city else 50
    ex, ey = w * s - (bar * scale + 24) * s, 44 * s
    d.line([ex, ey, ex + bar * scale * s, ey], fill=INK, width=3 * s)
    d.text((ex, ey - 26 * s), f"{bar} m", font=font(14 * s), fill=INK)
    im.save(path, optimize=True)


def draw_world(path):
    """The whole sample from above with light from the north-west, and a numbered list of what is there."""
    s, x0, x1, z0, z1 = 2, -900, 90, -300, 300
    coarse = np.asarray(ground(*np.meshgrid(np.arange(x0, x1), np.arange(z1, z0, -1))), "float32")
    h = np.asarray(Image.fromarray(coarse).resize(((x1 - x0) * s, (z1 - z0) * s), Image.BICUBIC), float)
    xs, zs = np.meshgrid(np.arange(x0, x1, 1 / s), np.arange(z1, z0, -1 / s))
    gz, gx = np.gradient(h, 1 / s)
    light = np.clip(.80 + (gx * .55 + gz * .55) * -.9, .45, 1.2)
    grass, dry, rock, sand = (np.array(c, float) for c in ((134, 152, 92), (186, 170, 112), (150, 140, 126), (222, 203, 158)))
    up = np.clip(h / 50, 0, 1)[..., None]
    col = grass + (dry - grass) * np.clip(up * 1.6, 0, 1)
    steep = np.clip((np.hypot(gx, gz) - .55) / .5, 0, 1)[..., None]
    col = col + (rock - col) * steep
    patches = (np.sin(xs / 23) * np.sin(zs / 31 + xs / 57))[..., None]
    col = col + patches * 7
    mask = Image.new("L", (xs.shape[1], xs.shape[0]), 0)
    ring = [((x - x0) * s, (z1 - z) * s) for x, z in COAST + [(-1000, -300), (-1000, 300)]]
    ImageDraw.Draw(mask).polygon(ring, fill=255)
    from PIL import ImageFilter
    wide = np.asarray(mask.filter(ImageFilter.GaussianBlur(13)), float) / 255
    sea = np.asarray(mask, float) / 255
    beach = (np.clip((wide - .06) / .3, 0, 1) * (zs < -80))[..., None]
    col = (col + (sand - col) * beach) * light[..., None]
    water = np.array((120, 176, 178), float) + (np.array((44, 98, 122), float) - np.array((120, 176, 178), float)) \
        * np.clip((wide - .5) * 2, 0, 1)[..., None]
    col = np.where(sea[..., None] > .5, water, col)
    im = Image.fromarray(np.clip(col, 0, 255).astype("uint8"))
    rows = (len(FUN) + 3) // 4
    W, H, top, foot = im.width, im.height, 90, rows * 44 + 40
    page = Image.new("RGB", (W, H + top + foot), "#1E2422")
    d = ImageDraw.Draw(im)

    def px(x, z):
        return (x - x0) * s, (z1 - z) * s

    def line(pts, width, c):
        pts = [px(*p) for p in pts]
        d.line(pts, fill=c, width=max(1, int(width * s)), joint="curve")
        q = width * s / 2
        for p in pts:
            d.ellipse([p[0] - q, p[1] - q, p[0] + q, p[1] + q], fill=c)
    line(RIVER, 13, "#6FAAB0")
    rng = np.random.default_rng(5)
    for _ in range(5200):
        x, z = rng.uniform(x0, x1), rng.uniform(z0, z1)
        if in_sea(x, z) or attach((x, z))[0] < 13 or (-815 < x < -580 and -82 < z < 122) or (x > -45 and -25 < z < 60):
            continue
        thick = max(math.exp(-((x + 173) ** 2 + (z + 92) ** 2) / 60 ** 2) * 1.4,
                    math.exp(-((x + 440) ** 2 + (z - 200) ** 2) / 90 ** 2) * .8, .16)
        if rng.random() > thick or min(abs(x + 303), 99) < 14:
            continue
        p, q = px(x, z), rng.uniform(3, 6)
        d.ellipse([p[0] - q + 2, p[1] - q + 3, p[0] + q + 2, p[1] + q + 3], fill="#4E5A3C")
        d.ellipse([p[0] - q, p[1] - q, p[0] + q, p[1] + q], fill=["#5F7A48", "#708A52", "#556F45"][rng.integers(3)])
    d.rectangle([*px(-808, 118), *px(-582, -78)], fill="#CFC4AE")
    for kinds, extra, c in ((("highway", "street", "lane"), 2, "#4A4A47"), (("track",), 0, "#A98A5E"),
                            (("alley",), 0, "#9A938A"), (("highway", "street", "lane"), -1, "#77756F")):
        for a, b, k in EDGES:
            if k in kinds:
                line([NODES[a], NODES[b]], dict(highway=9, street=8, lane=7, track=5, alley=3.6)[k] + extra, c)
    for a, b, k in EDGES:
        if k == "highway" and all(abs(NODES[n][0] + 302) < 21 for n in (a, b)):
            line([NODES[a], NODES[b]], 11, "#C9BFAE")
    for b in B:
        a, c = px(b["x"] - b["halfX"], b["z"] + b["halfZ"]), px(b["x"] + b["halfX"], b["z"] - b["halfZ"])
        d.rectangle([a[0] + 5, a[1] + 6, c[0] + 5, c[1] + 6], fill="#8C826F")
        d.rectangle([*a, *c], fill="#B7573A" if b["roof"] == "gable" else "#D8CDB8", outline="#5A3A2C")
    for x, z, w, c in ((-7, 6, 9, "#B7573A"), (0, 34, 7, "#B7573A"), (14, 30, 7, "#B7573A"), (-230, 152, 9, "#B7573A")):
        d.rectangle([*px(x - w / 2, z + w / 2), *px(x + w / 2, z - w / 2)], fill=c, outline="#5A3A2C")
    for i in range(6):
        d.rectangle([*px(-20 + i % 3 * 7, -12 - i // 3 * 7), *px(-15 + i % 3 * 7, -17 - i // 3 * 7)], fill="#5B4330")
    big = font(17 * s, True)
    for text, x, z in (("Φάρμα", -20, 24), ("Χωριό", 6, 56), ("Παλιά Αγορά", -742, 142), ("Βουνό", -440, 238),
                       ("Παραλία", -742, -160), ("Δάσος", -190, -82), ("Ποτάμι", -292, -70)):
        d.text(px(x, z), text, font=big, fill="white", stroke_width=4, stroke_fill="#26302B")
    parts = {i for i, _ in PARTS}
    num = font(11 * s, True)
    for n, (id_, _, x, z, _, _) in enumerate(FUN, 1):
        p, q = px(x, z), 11 * s
        d.ellipse([p[0] - q, p[1] - q, p[0] + q, p[1] + q],
                  fill="#E2A33B" if id_ in parts else "#A9AFA6" if id_ in LATER else "#F4ECDC",
                  outline="#1E2422", width=4)
        d.text(p, str(n), font=num, fill="#1E2422", anchor="mm")
    page.paste(im, (0, top))
    d = ImageDraw.Draw(page)
    d.text((30, 20), "Ο κόσμος του δείγματος", font=font(21 * s, True), fill="#F4ECDC")
    d.text((W - 30, 34), "κίτρινο: κομμάτι της μηχανής του παππού   γκρι: μετά το δείγμα", font=font(12 * s), fill="#D9D3C3", anchor="ra")
    f = font(10 * s)
    for n, (_, text, *_rest) in enumerate(FUN):
        d.text((30 + n // rows * W / 4, H + top + 22 + n % rows * 44), f"{n + 1}. {text}", font=f, fill="#F4ECDC")
    page.save(path, quality=90)


def main():
    problems = check()
    write_json()
    img = os.path.join(OUT, "images")
    os.makedirs(img, exist_ok=True)
    draw_world(os.path.join(img, "map-sample.jpg"))
    p = {i: (x, z) for i, _, x, z, _ in POI}
    lab = [("dock", "Αποβάθρα", 12, -9), ("lockup", "Αποθήκη", -30, -32), ("dropA", "Α", -5, 10), ("dropB", "Β", -5, 10),
           ("dropC", "Γ", -5, 10), ("dropD", "Δ", -5, -32)]
    draw(os.path.join(img, "map-district.png"), -850, -100, -540, 135, 4.6,
         [(i, t, *p[i], dx, dz) for i, t, dx, dz in lab],
         "Παλιά Αγορά: μωβ κύκλοι = κρυψώνες, Α-Δ = παραδόσεις", True)
    print("problems:", len(problems))
    for line in problems:
        print(" -", line)
    print("buildings", len(B), "road metres", round(sum(dist(NODES[a], NODES[b]) for a, b, _ in EDGES)))
    far, fx, fz = emptiest()
    print(f"things to do {len(FUN)}; the emptiest road spot is {far:.0f} m from something, at {fx:.0f}, {fz:.0f}")
    roads = ("highway", "street")
    for a, b, kinds, name in [("farmgate", "restaurantdoor", roads, "farm to restaurant, highway"),
                              ("depotdoor", "lockup", ("highway", "street", "alley"), "depot to lock-up"),
                              ("restaurantdoor", "depotdoor", roads, "restaurant to depot"),
                              ("depotdoor", "dropA", roads, "depot to drop A"), ("dropA", "dropD", roads, "drop A to D"),
                              ("dropD", "dropC", roads, "drop D to C"), ("dropC", "depotdoor", roads, "drop C to depot"),
                              ("depotdoor", "dock", ("highway", "street", "alley"), "depot to dock"),
                              ("dock", "lockup", ("highway", "street", "alley"), "dock to lock-up"),
                              ("depotdoor", "canteen", roads, "depot to canteen"),
                              ("canteen", "bankmachine", roads, "canteen to bank"),
                              ("lockup", "bankmachine", roads, "lock-up to bank"),
                              ("bankmachine", "farmgate", roads, "bank to farm")]:
        m, sec = route(p[a], p[b], kinds)
        print(f"{name:32s} {m:6.0f} m {sec:5.0f} s")
    for i, name, kind in ((0, "highway, farm to city gate", "highway"), (2, "mountain, over the top", "lane"),
                          (3, "headland loop", "lane"), (4, "beach loop", "lane"), (5, "quarry track", "track")):
        m = 0
        for a, b in zip(CURVES[i], CURVES[i][1:]):
            chain = [a] + sorted((n for n in NODES if n.startswith(f"{a}.{b}.")), key=lambda n: int(n.split(".")[2])) + [b]
            m += sum(dist(NODES[u], NODES[v]) for u, v in zip(chain, chain[1:]))
        print(f"{name:32s} {m:6.0f} m {m / SPEED[kind]:5.0f} s")


if __name__ == "__main__":
    main()
