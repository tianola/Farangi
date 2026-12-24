"""Paper checks for the sample's driving, chase and money. Seeded, so a rerun prints the same.

The player types are assumptions, not measurements. The point is to find numbers that cannot
work before anybody builds them; real play replaces every line here.
Run: python balance.py
"""
import functools
import math
import random
import statistics as st

import layout as L

# ---- vehicles: top m/s, acceleration m/s2, brake, reverse top, grip (lateral m/s2) ----------
CARS = {"old pickup": (17.0, 4.2, 10.0, 5.0, 7.0), "scooter": (15.0, 5.0, 9.0, 2.0, 7.5),
        "patrol car": (18.5, 5.5, 10.0, 5.0, 6.5)}


def drive_table():
    print("\nDRIVING (20 steps a second, thrust fades to zero at top speed)")
    for name, (top, acc, brake, _, grip) in CARS.items():
        v = d = t = 0.0
        while v < .9 * top:
            v += acc * (1 - (v / top) ** 2) * .05
            d += v * .05
            t += .05
        print(f"  {name:11s} 0 to {.9 * top:4.1f} m/s in {t:3.1f} s over {d:3.0f} m; stops from top in "
              f"{top * top / 2 / brake:4.1f} m; takes a 7 m corner at {math.sqrt(grip * 7):3.1f} m/s")


# ---- chase on the real street graph ----------------------------------------------------------
CITY = [e for e in L.EDGES if e[2] in ("street", "alley")]
GRAPH = {}
for a, b, k in CITY:
    m = L.dist(L.NODES[a], L.NODES[b])
    GRAPH.setdefault(a, []).append((b, m, k))
    GRAPH.setdefault(b, []).append((a, m, k))


def blocked(p, q):
    """True when a building stands between two points."""
    for b in L.B:
        lo, hi = 0.0, 1.0
        for s, e, c, h in ((p[0], q[0], b["x"], b["halfX"]), (p[1], q[1], b["z"], b["halfZ"])):
            d = e - s
            if abs(d) < 1e-9:
                if abs(s - c) > h:
                    break
                continue
            u, v = sorted(((c - h - s) / d, (c + h - s) / d))
            lo, hi = max(lo, u), min(hi, v)
            if lo > hi:
                break
        else:
            return True
    return False


@functools.lru_cache(maxsize=None)
def next_step(src, goal, alleys):
    """First node on the shortest way from src to goal."""
    dist, prev, todo = {src: 0.0}, {}, {src}
    while todo:
        n = min(sorted(todo), key=dist.get)
        todo.remove(n)
        if n == goal:
            break
        for o, m, k in GRAPH[n]:
            if (alleys or k != "alley") and dist[n] + m < dist.get(o, 1e9):
                dist[o], prev[o] = dist[n] + m, n
                todo.add(o)
    if goal not in dist:
        return None
    n = goal
    while prev.get(n, src) != src:
        n = prev[n]
    return n


class Mover:
    def __init__(self, at, to):
        self.a, self.b, self.s = at, to, 0.0

    @property
    def edge(self):
        return next((m, k) for o, m, k in GRAPH[self.a] if o == self.b)

    @property
    def pos(self):
        m, _ = self.edge
        p, q, f = L.NODES[self.a], L.NODES[self.b], self.s / m
        return p[0] + (q[0] - p[0]) * f, p[1] + (q[1] - p[1]) * f


SIGHT, ARREST_RANGE = 45.0, 6.0
# name: patrol speed on streets, seconds unseen before the search, search time, seconds held to arrest
RULES = {"first chase": (10.4, 4.0, 15, 4.0), "normal one star": (11.8, 5.0, 20, 3.0)}
RUNS = 300


def chase(rng, crash_per_min, alley_love, rules):
    patrol_speed, lose_after, search_s, arrest_time = rules
    me, cop = Mover("c1", "al2w"), Mover("d1", "c1")
    cop.s = 35.0
    t = unseen = held = stopped = 0.0
    seen_at, searching = "al2w", 0.0
    dt = .25
    while t < 300:
        t += dt
        m, k = me.edge
        if stopped > 0:
            stopped -= dt
        else:
            me.s += (7.0 if k == "alley" else 11.0) * dt
            if t > 10 and rng.random() < crash_per_min / 60 * dt:
                stopped = rng.uniform(1.5, 3.5)
        if me.s >= m:
            here, came = me.b, me.a
            ways = [(o, kk) for o, _, kk in GRAPH[here] if o != came] or [(came, "street")]
            cp = cop.pos
            score = [(L.dist(L.NODES[o], cp) * .02 + (alley_love if kk == "alley" else 0) + rng.random(), o)
                     for o, kk in ways]
            me = Mover(here, max(score)[1])
        gap = L.dist(me.pos, cop.pos)
        sees = gap < SIGHT and not blocked(me.pos, cop.pos)
        if sees:
            unseen = searching = 0.0
            seen_at = me.b
        else:
            unseen += dt
        if unseen > lose_after:
            searching += dt
            if searching > search_s:
                return "away", t
        speed = patrol_speed * (.92 if gap < 12 else 1.08 if gap > 60 else 1.0)
        if gap > 5:
            cop.s += speed * dt
        cm, _ = cop.edge
        if cop.s >= cm:
            here = cop.b
            step = next_step(here, seen_at, False) if here != seen_at else None
            if step is None:
                ways = [o for o, _, kk in GRAPH[here] if kk != "alley" and o != cop.a]
                step = rng.choice(ways or [cop.a])
            cop = Mover(here, step)
        held = held + dt if gap < ARREST_RANGE and stopped > 0 else 0.0
        if held >= arrest_time:
            return "caught", t
    return "long", t


PLAYERS = {"careful": (3.0, .3), "average": (2.0, .8), "good": (1.0, 1.6)}  # crashes a minute, alley use


def chase_table():
    print(f"\nCHASE, one patrol car, {RUNS} runs each; hiding places are not modelled, so real escapes should be easier")
    for title, rules in RULES.items():
        for name, (crash, alley) in PLAYERS.items():
            rng = random.Random(7)
            runs = [chase(rng, crash, alley, rules) for _ in range(RUNS)]
            share = {k: sum(r == k for r, _ in runs) / RUNS for k in ("away", "caught", "long")}
            print(f"  {title:15s} {name:8s} away {share['away']:4.0%}  caught {share['caught']:4.0%}  over 5 min "
                  f"{share['long']:4.0%}  middle length {st.median(t for _, t in runs):3.0f} s")


# ---- the first instalment --------------------------------------------------------------------
INSTALMENT, FARM_COINS = 240, 30
# Four spring crates at the starting soil: the village stall pays 4 * 8 + 4 * 55 / 10 = 54, the city half as much again.
CRATES = 4
CITY_SALE = int((CRATES * 8 + CRATES * 55 // 10) * 1.5)
PARCEL = (20, 24, 26)     # base pay for the three drops
FAST, CARE = .25, .15     # bonus on top of base for time and for an undamaged parcel
RUSH, RUSH_FAST, ROOK, FINE = 42, 14, 130, 40
CREW = {"careful": (.35, .9), "average": (.6, .7), "good": (.9, .6)}     # P(on time), P(no knock)


def money_table():
    print(f"\nFIRST INSTALMENT {INSTALMENT}: share of 4000 runs that hold enough")
    for name, (fast, care) in CREW.items():
        rng = random.Random(11)
        legal = []
        for _ in range(4000):
            legal.append(FARM_COINS + CITY_SALE + sum(
                round(p * (1 + FAST * (rng.random() < fast) + CARE * (rng.random() < care))) for p in PARCEL))
        base = st.mean(legal)
        rush = st.mean(x + RUSH + RUSH_FAST * (rng.random() < fast) >= INSTALMENT for x in legal)
        rook = st.mean(x + ROOK >= INSTALMENT for x in legal)
        print(f"  {name:8s} after farm and three parcels {base:5.0f} (short by {INSTALMENT - base:3.0f}); "
              f"enough with the honest rush job {rush:4.0%}; with Rook's box and a clean escape {rook:4.0%}; "
              f"after an arrest {base - FINE:4.0f}, extension needs {INSTALMENT // 2}")


# ---- the whole debt --------------------------------------------------------------------------
WEEK_MIN = 6 * 24
SCHEDULE = [240] + [300 + 30 * i for i in range(12)]
INCOME = {"slow": (5.0, .35), "ordinary": (9.0, .7), "played-week bot": (22.5, 2.0)}   # coins a minute, growth a week


def debt_table():
    print(f"\nDEBT: weeks of {WEEK_MIN} played minutes, instalments {SCHEDULE[0]}, then {SCHEDULE[1]} rising by 30, "
          f"total {sum(SCHEDULE)}")
    for name, (start, grow) in INCOME.items():
        share = [SCHEDULE[w + 1] / ((start + grow * w) * WEEK_MIN) for w in range(12)]
        print(f"  {name:15s} earns {start * WEEK_MIN:5.0f} in week 1 and {(start + grow * 11) * WEEK_MIN:5.0f} in week 12; "
              f"the instalment takes {share[0]:4.0%}, {share[5]:4.0%}, {share[11]:4.0%} (weeks 1, 6, 12)")


if __name__ == "__main__":
    drive_table()
    chase_table()
    money_table()
    debt_table()
