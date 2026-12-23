"""Authors and checks the world of the 15-minute sample.

Writes ../sample-layout.json (the data the build threads load) and ../images/map-*.png.
Coordinates are Unity metres, x east, z north, in the same space as the current valley.
Run: python layout.py
"""
import heapq
import json
import math
import os

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, ".."))

BOUNDS = dict(minX=-900, maxX=300, minZ=-300, maxZ=300)

# ---- roads -------------------------------------------------------------------------------
# kind: highway (carriageway 8), street (7 + two 2 m pavements), alley (3.6), track (4, rough)
WIDTH = dict(highway=10.0, street=11.0, alley=3.6, track=4.0)
SPEED = dict(highway=17.0, street=11.0, alley=7.0, track=8.5)  # sustained m/s in the old pickup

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
}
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
         ("al4w", "al2w", "alley"), ("hallw", "halle", "alley")]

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
RIVER = [(-300, 300), (-306, 170), (-300, 88), (-308, 40), (-303, 0), (-318, -120), (-330, -300)]


def dist(a, b):
    return math.hypot(a[0] - b[0], a[1] - b[1])


def seg_point(p, a, b):
    ax, az = a
    dx, dz = b[0] - ax, b[1] - az
    t = max(0, min(1, ((p[0] - ax) * dx + (p[1] - az) * dz) / (dx * dx + dz * dz)))
    return math.hypot(p[0] - ax - t * dx, p[1] - az - t * dz), t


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
    degree = {}
    for a, b, _ in EDGES:
        degree[a] = degree.get(a, 0) + 1
        degree[b] = degree.get(b, 0) + 1
    for n, d in degree.items():
        if d == 1 and n != "farm":
            problems.append(f"dead end at {n}")
    return problems


def write_json():
    data = dict(version=1, note="Generated by tools/layout.py. Edit the script, not this file.",
                bounds=BOUNDS,
                roadKinds=[dict(kind=k, width=WIDTH[k], pickupSpeed=SPEED[k]) for k in WIDTH],
                nodes=[dict(id=k, x=v[0], z=v[1]) for k, v in NODES.items()],
                roads=[dict(a=a, b=b, kind=k) for a, b, k in EDGES],
                buildings=B,
                points=[dict(id=i, label=l, x=x, z=z, radius=r) for i, l, x, z, r in POI],
                hides=[dict(id=i, label=l, x=x, z=z, radius=r) for i, l, x, z, r in HIDES],
                river=[dict(x=x, z=z) for x, z in RIVER])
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


def main():
    problems = check()
    write_json()
    img = os.path.join(OUT, "images")
    os.makedirs(img, exist_ok=True)
    draw(os.path.join(img, "map-sample.png"), -900, -250, 120, 250, 1.5, [
        ("f", "Φάρμα", -7, 3, 12, -8), ("v", "Χωριό", 0, 34, 12, -14), ("b", "Γέφυρα", -300, 88, -20, -34),
        ("t", "Πέρασμα στο ποτάμι", -303, 3, -60, 14), ("c", "Καντίνα", -404, 36, 14, -10),
        ("g", "Πύλη πόλης", -590, -5, 14, 12), ("s", "Παλιά Αγορά", -695, 60, -50, -110),
        ("w", "Δάσος", -173, -92, 12, -8), ("m", "Λιβάδι", -90, 170, 12, -8)],
        "Ο κόσμος του δείγματος: φάρμα, δρόμος, μία γειτονιά", False)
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


if __name__ == "__main__":
    main()
