"""Footsteps for the foot event of the rules (Docs/Design/gorge/controls.md, step 7): one sound set per ground material, and
per material the four kinds the game fires: land (the heel touches), push (the toe leaves), skid, drop (landing from a jump).
Land and push are separate files so a run sounds "tak-ss" and not like one dry knock. Walk and run differ in weight and timing.
Every file has variants so nothing repeats. python Art/Sound/footsteps.py [material ...]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np, pedalboard as pb
import sound as S

VARIANTS = 4
def noise(r, n): return r.uniform(-1, 1, int(n * S.RATE)).astype(np.float32)
def shape(a, attack, decay):
    t = np.arange(len(a)) / S.RATE; return a * np.minimum(1, t / max(attack, 1e-4)) * np.exp(-t / decay)
def band(a, lo, hi): return pb.Pedalboard([pb.HighpassFilter(lo), pb.LowpassFilter(hi)])(a[None], S.RATE)[0]

M, G, D = "MembraneSynth", "GenericDrum", "ClangSynth"
def mem(fb, rel, sus): return dict(fdnfeedback=fb, modenvreleaseseconds=rel, modenvsustainseconds=sus)
# material: instrument, note, knobs, texture band Hz, texture decay s, grit, air (swish), body
MAT = {
  "dirt":        (M, 30, mem(.2, .10, .02), (200, 2000, .08), .55, .35, .8),
  "grass":       (M, 33, mem(.2, .08, .02), (400, 2600, .10), .35, .95, .55),
  "moss":        (M, 31, mem(.25, .12, .02), (250, 1800, .09), .5, .8, .8),
  "stone":       (M, 38, mem(.12, .05, .01), (2200, 8000, .02), .7, 0, .7),
  "wetstone":    (M, 34, mem(.3, .18, .03), (300, 1500, .12), .4, .6, .8),
  "plank":       (G, 44, {}, (900, 5000, .035), .25, .15, 1.),
  "hollowplank": (G, 38, {}, (700, 3500, .05), .2, .1, 1.),
  "grate":       (D, 64, {}, (3000, 11000, .05), .2, 0, .9),
  "cardboard":   (G, 52, {}, (1200, 5000, .05), .5, .3, .6),
  "paintedcloth":(M, 36, mem(.15, .06, .01), (1000, 4200, .06), .3, .5, .5),
  "wetcloth":    (M, 32, mem(.3, .15, .03), (300, 1700, .11), .4, .55, .65),
  "bark":        (G, 46, {}, (500, 3000, .05), .6, .2, .8),
  "root":        (G, 36, {}, (300, 1800, .06), .4, .2, .9),
  "sap":         (M, 29, mem(.35, .2, .04), (250, 1200, .14), .2, .5, .7),
  "salt":        (M, 37, mem(.1, .04, .01), (1500, 7000, .04), .8, .25, .55),
  "tile":        (G, 50, {}, (2500, 9000, .03), .35, 0, .9),
  "scree":       (M, 35, mem(.1, .05, .01), (800, 6500, .15), .9, 0, .6),
}
SPEED = {"walk": dict(w=.62, toe=.075, pre=0), "run": dict(w=1., toe=.05, pre=.022)}
def seed(mat, kind, sp, k): return (sum(map(ord, mat + kind + sp)) * 131 + k * 977) & 0xffffffff

def one(mat, kind, sp, k):
    inst, note, raw, (lo, hi, dec), grit, air, body = MAT[mat]; s = SPEED.get(sp, SPEED["run"]); sd = seed(mat, kind, sp, k); r = np.random.default_rng(sd)
    w = s["w"] * r.uniform(.8, 1.1); semis = int(r.integers(-2, 3))
    L = {"land": .24, "push": .16, "skid": .45, "drop": .6}[kind]
    vel = int(np.clip(60 + 60 * w, 40, 127)); gl = w
    if kind == "land":
        heel = S.play(inst, [(note + semis, vel, 0, .04)], .25, raw, fx=[pb.HighpassFilter(45), pb.Compressor(-18, 3)], tail=.1)
        scuff = band(shape(noise(r, .09), .03, .03), 600, 5000) * (.6 if s["pre"] else 0)
        grain = band(shape(noise(r, L), .002, dec * r.uniform(.8, 1.3)), lo * r.uniform(.8, 1.2), hi * r.uniform(.8, 1.1))
        swish = band(shape(noise(r, L), dec * .9, dec * 1.7), 500, 2200) * air
        out = S.mix(L, (scuff, 0, .3 * w), (heel, s["pre"] + .004, body * w), (grain, s["pre"] + .004, grit * w * .3), (swish, s["pre"] + .014, .3 * w))
    elif kind == "push":
        toe = S.play(inst, [(note + 12 + semis + int(r.integers(0, 4)), int(vel * .55), 0, .02)], .15, raw, fx=[pb.HighpassFilter(90)], tail=.05)
        grain = band(shape(noise(r, L), .004, dec * .8), lo * 1.2, hi)
        out = S.mix(L, (toe, 0, .4 * w * body), (grain, .002, grit * w * .2), (band(shape(noise(r, L), dec * .5, dec), 800, 3000), 0, air * .2 * w)); gl = w * .6
    elif kind == "skid":
        sl = band(shape(noise(r, L), .05, .16), lo, hi) * 1.2; thump = S.play(inst, [(note + 5, int(vel * .5), 0, .05)], .2, raw, tail=.1)
        out = S.mix(L, (sl, 0, .8), (thump, .01, .35 * body)); gl = .75
    else:  # drop: heavy, from a jump
        big = S.play(inst, [(note - 7, 127, 0, .08)], .5, raw, fx=[pb.HighpassFilter(35), pb.Compressor(-20, 3)], tail=.2)
        grain = band(shape(noise(r, L), .002, dec * 2.2), lo * .8, hi)
        out = S.mix(L, (big, .003, 1.1 * body), (grain, .003, grit * .6), (band(shape(noise(r, L), dec, dec * 3), 400, 2600), .01, air * .5)); gl = 1.
    how = dict(kind="foot." + kind, material=mat, speed=sp, variant=k, instrument=inst, note=note + semis, velocity=vel, knobs=raw, texture_band=[lo, hi], decay=dec, seed=int(sd), tool="pedalboard")
    S.finish(f"Footsteps/{mat}/{kind}_{sp}_{k}.wav" if kind in ("land", "push") else f"Footsteps/{mat}/{kind}_{k}.wav", out, how, peak=.5 + .3 * gl)

if __name__ == "__main__":
    for mat in (sys.argv[1:] or MAT):
        for k in range(VARIANTS):
            for sp in SPEED:
                one(mat, "land", sp, k); one(mat, "push", sp, k)
            one(mat, "skid", "run", k); one(mat, "drop", "run", k)
        print("done", mat, flush=True)
