"""Footsteps: six grounds x walk/run x six variants. A step is three things in order: a scuff just before the heel lands
(only when running, the foot is already moving), the heel (a VST3 instrument hit, pitched by the ground and the weight), and the
toe a moment later with the ground's own texture on top. Variants change pitch, weight, timing and the noise seed, so no two repeat.
python Art/Sound/footsteps.py [ground]"""
import sys; sys.path.insert(0, __import__('os').path.dirname(__import__('os').path.abspath(__file__)))
import numpy as np, pedalboard as pb
import sound as S

def noise(r, n): return r.uniform(-1, 1, int(n * S.RATE)).astype(np.float32)
def shape(a, attack, decay):
    t = np.arange(len(a)) / S.RATE; return a * np.minimum(1, t / max(attack, 1e-4)) * np.exp(-t / decay)
def band(a, lo, hi, q=0.): return pb.Pedalboard([pb.HighpassFilter(lo), pb.LowpassFilter(hi)])(a[None], S.RATE)[0]

# ground -> (instrument, note, raw knobs, noise recipe)
GROUNDS = {
  "moss":  dict(inst="MembraneSynth", note=31, raw=dict(fdnfeedback=.25, modenvreleaseseconds=.12, modenvsustainseconds=.02), tex=(250, 1800, .09), grit=.55, body=.8, air=.9),
  "plank": dict(inst="GenericDrum",   note=44, raw={}, tex=(900, 6000, .035), grit=.25, body=1.0, air=.15),
  "stone": dict(inst="MembraneSynth", note=38, raw=dict(fdnfeedback=.12, modenvreleaseseconds=.05, modenvsustainseconds=.01), tex=(2200, 9000, .02), grit=.7, body=.7, air=0),
  "metal": dict(inst="ClangSynth",    note=64, raw={}, tex=(3000, 12000, .05), grit=.2, body=.9, air=0),
  "wet":   dict(inst="MembraneSynth", note=28, raw=dict(fdnfeedback=.3, modenvreleaseseconds=.2, modenvsustainseconds=.04), tex=(300, 1400, .13), grit=.4, body=.85, air=.5),
  "stage": dict(inst="GenericDrum",   note=40, raw={}, tex=(1500, 5000, .05), grit=.15, body=1.0, air=.1),
}
SPEED = {"walk": dict(weight=.62, toe=.075, pre=0, len=.42), "run": dict(weight=1., toe=.05, pre=.022, len=.34)}

def step(ground, speed, k):
    g, s = GROUNDS[ground], SPEED[speed]; r = np.random.default_rng(hash((ground, speed, k)) & 0xffffffff if False else k * 977 + len(ground) * 31 + (7 if speed == "run" else 0))
    wt = s["weight"] * r.uniform(.8, 1.1); semis = int(r.integers(-2, 3)); L = s["len"]
    heel_at = s["pre"] + .004
    vel = int(np.clip(60 + 60 * wt, 40, 127))
    heel = S.play(g["inst"], [(g["note"] + semis, vel, 0, .04)], .25, g["raw"], fx=[pb.HighpassFilter(45), pb.Compressor(-18, 3)], tail=.1)
    toe = S.play(g["inst"], [(g["note"] + semis + 12 + int(r.integers(0, 4)), int(vel * .55), 0, .02)], .15, g["raw"], fx=[pb.HighpassFilter(90)], tail=.05)
    lo, hi, dec = g["tex"]
    grit = band(shape(noise(r, L), .002, dec * r.uniform(.8, 1.3)), lo * r.uniform(.8, 1.2), hi * r.uniform(.8, 1.1))
    swish = band(shape(noise(r, L), dec * .9, dec * 1.7), 500, 2200) * g["air"]
    scuff = band(shape(noise(r, .09), .03, .03), 600, 5000) * (.7 if s["pre"] else 0)
    out = S.mix(L, (scuff, 0, .35 * wt), (heel, heel_at, g["body"] * wt), (grit, heel_at, g["grit"] * wt * .3), (swish, heel_at + .01, .35 * wt),
                (toe, heel_at + s["toe"] * r.uniform(.85, 1.2), .3 * wt), (grit, heel_at + s["toe"], g["grit"] * wt * .15))
    out = pb.Pedalboard([pb.Gain(0)])(out[None], S.RATE)[0]
    how = dict(kind="footstep", ground=ground, speed=speed, variant=k, instrument=g["inst"], note=g["note"] + semis, velocity=vel, knobs=g["raw"], noise_band=[lo, hi], decay=dec, seed=int(k * 977 + len(ground) * 31 + (7 if speed == "run" else 0)), tool="pedalboard")
    S.finish(f"Footsteps/{ground}_{speed}_{k}.wav", out, how, peak=.55 + .25 * wt)

if __name__ == "__main__":
    for gr in (sys.argv[1:] or GROUNDS):
        for sp in SPEED:
            for k in range(6): step(gr, sp, k)
        print("done", gr, flush=True)
