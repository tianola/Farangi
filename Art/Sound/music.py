"""A theme for each level besides the freetekno hall (that has its own eight layers in levels.py). Sixteen bars each, seamless: every tail
wraps round to the start. Melodies are not typed in: a seeded walk along the level's scale, written as phrases A A B A so the ear can hold it.
The sea has no music on purpose. The bottom farm plays the top farm's tune, slower, with its third flattened and one note missing.
python Art/Sound/music.py [farm|town|fronts|forest|stage|bottom]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np, pedalboard as pb
import sound as S
from footsteps import mem, M, G, D
from levels import hit, rev, at, R
from hands import rng

SCALES = dict(dorian=[0, 2, 3, 5, 7, 9, 10], lydian=[0, 2, 4, 6, 7, 9, 11], minorpent=[0, 3, 5, 7, 10], whole=[0, 2, 4, 6, 8, 10], phrygian=[0, 1, 3, 5, 7, 8, 10], major=[0, 2, 4, 5, 7, 9, 11],
              hungarian=[0, 2, 3, 6, 7, 8, 11], locrian=[0, 1, 3, 5, 6, 8, 10], hijaz=[0, 1, 4, 5, 7, 8, 10])
def phrase(r, scale, steps, start=3):
    i = start; out = []
    for _ in range(steps):
        i = int(np.clip(i + r.choice([-2, -1, -1, 0, 1, 1, 2]), 0, 2 * len(scale) - 1)); out.append(i)
    return out
def deg(scale, i): return scale[i % len(scale)] + 12 * (i // len(scale))

def theme(name, bpm, root, scale, lead, lead_raw, lead_fx, pad_inst, pad_fx, prog, perc=None, rest=.35, seed=None, flatten=False, drop_note=None):
    r = rng(seed or name); sc = SCALES[scale]; beat = 60 / bpm; bars = 16; total = int(round(bars * 4 * beat * R)); out = np.zeros(total + 6 * R, np.float32)
    A, B = phrase(r, sc, 8), phrase(r, sc, 8, 4); form = [A, A, B, A]
    for b in range(0, bars, 2):  # one phrase of eight eighth-note steps per two bars... spread to quarter notes
        ph = form[(b // 4) % 4]
        for k, d in enumerate(ph):
            if r.random() < rest: continue
            n = root + 12 + deg(sc, d) - (1 if flatten and d % len(sc) == 2 else 0)
            if drop_note is not None and d % len(sc) == drop_note: continue
            t = (b * 4 + k) * beat + (r.uniform(-.01, .01) if name != "town" else 0)
            at(out, hit(lead, n, int(r.integers(50, 85)), lead_raw, lead_fx, ln=beat * .8, tail=1.2), t, .8)
    for b in range(0, bars, 2):  # chords: two bars each
        chord = prog[(b // 2) % len(prog)]; notes = [root - 12 + deg(sc, c) for c in chord]
        a = S.play(pad_inst, [(n, 45, 0, 2 * 4 * beat - .3) for n in notes], 2 * 4 * beat, None, fx=pad_fx, tail=2.5); at(out, a, b * 4 * beat, .5)
    if perc:
        for b in range(bars):
            for t, note, vel in perc(r, b): at(out, hit(*perc.inst, note, vel, perc.raw, perc.fx, tail=.5), (b * 4 + t) * beat, .6)
    # Under everything a drone on the root, slightly against itself, and a tritone that surfaces once and goes.
    t = np.arange(total) / R; hz = 440 * 2 ** ((root - 24 - 69) / 12); hz = round(hz * total / R) * R / total; loop_s = total / R
    drone = np.sin(2 * np.pi * hz * t) + .7 * np.sin(2 * np.pi * (hz + 7 / loop_s) * t) + .25 * np.sin(4 * np.pi * hz * t)
    tri = np.sin(2 * np.pi * round(hz * 2 ** (18 / 12) * loop_s) / loop_s * t) * np.clip(np.sin(2 * np.pi * t / loop_s - 2), 0, 1) ** 3
    out[:total] += ((drone * .06 + tri * .035) * (.7 + .3 * np.sin(2 * np.pi * 3 * t / loop_s))).astype(np.float32)
    # Some notes arrive before they are played: the same note backwards, swelling into its place.
    for b in range(1, bars, 4):
        n = root + 12 + deg(sc, A[0]); early = hit(lead, n, 60, lead_raw, lead_fx, ln=beat * 2, tail=2.)[::-1]
        at(out, early.astype(np.float32), max(0, b * 4 * beat - len(early) / R), .45)
    tail = out[total:]; out = out[:total]; out[:len(tail)] += tail[:total]
    return out
class P:
    def __init__(s, f, inst, raw, fx): s.f, s.inst, s.raw, s.fx = f, (inst,), raw, fx
    def __call__(s, r, b): return s.f(r, b)

DAY = {
 "farm":   lambda: theme("farm", 56, 45, "phrygian", "EnvelopedSine", None, [pb.LowpassFilter(2400), rev(.5, .35)], "IterativeSinCluster", [pb.LowpassFilter(900), rev(.9, .4)], [[0, 2, 4], [3, 5, 7], [1, 3, 5], [0, 2, 4]], rest=.4),
 "bottom": lambda: theme("farm", 40, 44, "phrygian", "EnvelopedSine", None, [pb.LowpassFilter(1500), rev(.8, .5)], "IterativeSinCluster", [pb.LowpassFilter(600), rev(.95, .5)], [[0, 2, 4], [3, 5, 7], [1, 3, 5], [0, 2, 4]], rest=.4, seed="farm", flatten=True, drop_note=4),
 "town":   lambda: theme("town", 63, 49, "hungarian", "ClangSynth", None, [pb.HighpassFilter(300), rev(.6, .3)], "EnvelopedSine", [pb.LowpassFilter(1200), rev(.9, .4)], [[0, 2, 4], [1, 3, 5], [4, 6, 8], [3, 5, 7]], rest=.25),
 "fronts": lambda: theme("fronts", 74, 52, "hijaz", "ClangSynth", None, [pb.HighpassFilter(500), pb.LowpassFilter(3200), rev(.4, .5)], "IterativeSinCluster", [pb.LowpassFilter(700), rev(.8, .5)], [[0, 2, 4], [5, 7, 9], [3, 5, 7], [4, 6, 8]], rest=.3),
 "forest": lambda: theme("forest", 48, 41, "whole", "CollidingCombSynth", None, [pb.LowpassFilter(1800), rev(.9, .5)], "EnvelopedSine", [pb.LowpassFilter(800), rev(.95, .5)], [[0, 2, 4], [1, 3, 5], [2, 4, 6]], rest=.45),
 "stage":  lambda: theme("stage", 52, 38, "locrian", "EnvelopedSine", None, [pb.LowpassFilter(900), rev(.9, .4)], "EnvelopedSine", [pb.LowpassFilter(500), rev(.95, .5)], [[0, 4], [0, 3, 4], [1, 4, 6], [0, 4]], perc=P(lambda r, b: [(0, 31, 110), (2.5, 31, 70)] if b % 4 == 0 else [], "MembraneSynth", mem(.3, .4, .1), [pb.LowpassFilter(300), rev(.8, .4)]), rest=.55),
}
if __name__ == "__main__":
    for k in (sys.argv[1:] or DAY):
        a = DAY[k](); S.finish(f"Music/{k}.wav", a, dict(kind="music.theme", level=k, bars=16, tool="pedalboard", instrument="see music.py"), peak=.6, fade=.001); print("done", k, round(len(a) / R, 1), "s", flush=True)
