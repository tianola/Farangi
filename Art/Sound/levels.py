"""A bed of air for every level, plus the eight loops of the freetekno hall. Each level's sound says what the level is for
(Docs/Design/gorge-plan 09, table 4). All loops are seamless. python Art/Sound/levels.py [farm|town|fronts|forest|stage|sea|bottom|rave]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np, pedalboard as pb
import sound as S
from footsteps import noise, shape, band, M, G, D, mem
from hands import loop, rng
R = S.RATE
def tt(secs): return np.arange(int(secs * R)) / R
def slow(r, secs, rate, depth=1.): t = tt(secs); return .5 + .5 * np.sin(2 * np.pi * rate * t + r.uniform(0, 6)) * depth
def wind(r, secs, lo, hi, gust=.13): return band(noise(r, secs), lo, hi) * (.25 + .75 * slow(r, secs, gust)) * (.6 + .4 * slow(r, secs, gust * 2.7))
def pad(inst, notes, secs, fx, vel=70, raw=None): return S.play(inst, [(n, vel, 0, secs - .5) for n in notes], secs, raw, fx=fx, tail=1.5)[:int(secs * R)]
def at(out, a, t, g=1.):
    i = max(0, int(t * R)); n = max(0, min(len(a), len(out) - i)); out[i:i + n] += a[:n] * g
def hit(inst, note, vel, raw=None, fx=None, ln=.02, tail=.3): return S.play(inst, [(note, vel, 0, ln)], .3, raw, fx=fx, tail=tail)
def scatter(out, r, n, make, g=(.3, .9), span=None):
    for _ in range(n): at(out, make(r), r.uniform(0, (span or len(out) / R) - .4), r.uniform(*g))
def rev(room, wet): return pb.Reverb(room_size=room, wet_level=wet, dry_level=1 - wet * .5, damping=.6)

def farm(L=24.):   # the top of the rope: grass wind, crickets, a rope that creaks when somebody far down pulls
    r = rng("farm"); out = wind(r, L, 120, 2600) * .5
    tick = lambda r: hit(M, int(r.integers(92, 100)), int(r.integers(30, 60)), mem(.05, .01, .003), [pb.HighpassFilter(2500)])
    for k in range(5): scatter(out, r, 18, tick, (.05, .25))  # crickets, uneven
    cre = lambda r: band(shape(noise(r, .9), .1, .3), 150, 700) * np.sin(2 * np.pi * (180 + 40 * r.uniform(0, 1)) * tt(.9) * (1 - .3 * tt(.9)))
    scatter(out, r, 2, cre, (.15, .3), L)
    out += pad("EnvelopedSine", [38, 45], L, [pb.LowpassFilter(500), rev(.8, .3)], 40) * .35
    return loop(out.astype(np.float32), 1.0), dict(instrument="EnvelopedSine+MembraneSynth")
def town(L=24.):   # hanging town: wind on cables, pulleys, seven plates laid and nobody eating
    r = rng("town"); out = wind(r, L, 300, 3500, .09) * .4
    wire = lambda r: S.play(D, [(int(r.integers(72, 84)), 35, 0, .02)], 1.2, {}, fx=[pb.HighpassFilter(500), rev(.6, .4)], tail=1.5)
    scatter(out, r, 4, wire, (.1, .22), L)
    plate = lambda r: hit(D, int(r.integers(88, 98)), int(r.integers(30, 55)), {}, [pb.HighpassFilter(2000), rev(.5, .3)], tail=.5)
    for i in range(7): at(out, plate(r), 3 + i * .9 + r.uniform(0, .15), .1)  # seven plates, once per loop
    out += pad("EnvelopedSine", [41, 48, 55], L, [pb.LowpassFilter(700), rev(.9, .35)], 38) * .3
    return loop(out.astype(np.float32), 1.0), dict(instrument="ClangSynth+EnvelopedSine")
def fronts(L=24.): # painted facades: dry paper, a window ticking, music through a wall
    r = rng("fronts"); out = band(noise(r, L), 2500, 9000) * (slow(r, L, .6) > .8) * .12 * slow(r, L, .31)
    mus = pad("IterativeSinCluster", [57, 60, 64, 67], L, [pb.LowpassFilter(900), rev(.7, .5)], 55)
    out += mus * .5 * (.4 + .6 * slow(r, L, .07))
    for i in range(6): at(out, hit(G, 60 + 3 * (i % 3), 50, {}, [pb.HighpassFilter(500)], tail=.1), 2 + i * 3.4 + r.uniform(0, .6), .22)
    out += wind(r, L, 400, 2400, .05) * .25
    return loop(out.astype(np.float32), 1.0), dict(instrument="IterativeSinCluster+GenericDrum")
def forest(L=24.): # upside-down forest: leaves and borrowed voices that nearly say something
    r = rng("forest"); out = wind(r, L, 800, 5500, .17) * .35
    def voice(r):
        f0 = r.uniform(110, 260); n = int(r.uniform(.5, 1.1) * R); t = np.arange(n) / R; src = np.sign(np.sin(2 * np.pi * np.cumsum(f0 * (1 + .1 * np.sin(t * 5))) / R))
        v = sum(band(src.astype(np.float32), c * .9, c * 1.1 + 10) * a for c, a in ((r.choice([300, 500, 700]), 1), (r.choice([900, 1500, 2300]), .5), (2900, .15)))
        return (v * np.sin(np.pi * t / t[-1]) ** 2).astype(np.float32)
    for i in range(5): at(out, voice(r), r.uniform(1, L - 2), r.uniform(.25, .5))
    out += pad("CollidingCombSynth", [43, 50, 57], L, [pb.LowpassFilter(900), rev(.9, .4)], 40) * .3
    return loop(out.astype(np.float32), 1.0), dict(instrument="CollidingCombSynth")
def stage(L=24.):  # backstage: hollow wood, sandbags, ropes, a house that holds its breath
    r = rng("stage"); out = wind(r, L, 80, 900, .06) * .5
    sand = lambda r: S.play(M, [(26, 70, 0, .05)], .4, mem(.4, .2, .04), fx=[pb.LowpassFilter(400)], tail=.4)
    scatter(out, r, 3, sand, (.2, .4), L)
    rope = lambda r: band(shape(noise(r, 1.4), .3, .5), 200, 1200) * np.sin(2 * np.pi * r.uniform(150, 260) * tt(1.4) * (1 + .2 * tt(1.4)))
    scatter(out, r, 3, rope, (.1, .25), L)
    out += pad("EnvelopedSine", [31, 38, 43], L, [pb.LowpassFilter(400), rev(.95, .5)], 45) * .4
    return loop(out.astype(np.float32), 1.0), dict(instrument="EnvelopedSine+MembraneSynth")
def sea(L=24.):    # the mute sea: almost nothing; breath-low hum and, rarely, one bell far off
    r = rng("sea"); out = band(noise(r, L), 30, 180) * .10 * (.5 + .5 * slow(r, L, .08))
    out += pad("EnvelopedSine", [28, 35], L, [pb.LowpassFilter(160), rev(.9, .2)], 28) * .18
    bell = S.play(D, [(90, 40, 0, .02)], 2., {}, fx=[pb.HighpassFilter(1500), rev(.95, .6)], tail=3.)[:int(3.5 * R)]; at(out, bell, 14., .06)
    return loop(out.astype(np.float32), 1.0), dict(instrument="EnvelopedSine+ClangSynth")
def bottom(L=24.): # the other farm: the same wind as the top, a little too slow
    r = rng("bottom"); out = wind(r, L, 100, 2200, .08) * .55
    out += pad("EnvelopedSine", [38, 45], L, [pb.LowpassFilter(420), rev(.9, .35)], 36) * .4 * (.5 + .5 * slow(r, L, .05))
    for k in range(3): scatter(out, r, 8, lambda r: hit(M, int(r.integers(88, 96)), 35, mem(.05, .01, .003), [pb.HighpassFilter(2200)]), (.04, .15), L)
    cre = band(shape(noise(r, 1.2), .2, .4), 120, 600) * np.sin(2 * np.pi * 150 * tt(1.2)); at(out, cre, 11, .22)  # somebody pulls the rope, slowly
    return loop(out.astype(np.float32), 1.0), dict(instrument="EnvelopedSine+MembraneSynth")

def body(note, secs, drop, decay):
    """The weight under a drum or a bass note: a sine at its pitch that falls into place."""
    t = tt(secs); f = 440 * 2 ** ((note - 69 - 7) / 12) if note > 40 else 49. * 2 ** ((note - 38) / 12)
    ph = 2 * np.pi * np.cumsum(f + drop * np.exp(-t * 30)) / R
    return (np.sin(ph) * np.exp(-t * decay) * np.minimum(1, t * 600) * np.clip((secs - t) * 80, 0, 1)).astype(np.float32)
# layer: loudness against the instrument, length s, pitch fall Hz, decay
BODY = {"0_kick": (1.6, .30, 120, 5.), "1_broken": (1.4, .18, 120, 9.), "2_bass": (1.2, .16, 0, 6.), "7_heart": (1.3, .30, 40, 9.)}
# mean level of each layer at peak .84, near what the code's own layers had, so that the hall is felt
WEIGHT = {"0_kick": -9, "1_broken": -12, "2_bass": -11, "3_metal": -21, "4_acid": -13, "5_mental": -16, "6_voices": -16, "7_heart": -15}
BPM, BEATS = 180, 64; BEAT = 60 / BPM; BAR = BEAT * 4; TOT = int(round(BEATS * BEAT * R))
def rave():
    """Eight layers, same length, same start, so the game can bring them in and pull them out. The kick sits at 49 Hz (G1), since the hall's corridors come from it."""
    out = {}
    def lay(name, events, inst, fx=None, g=1.):
        a = np.zeros(TOT + 3 * R, np.float32)
        for t, note, vel in events: at(a, hit(*inst[:1], note, vel, inst[1], fx, tail=.4), t, 1.)
        for t, note, vel in events:
            if name in BODY: at(a, body(note, *BODY[name][1:]), t, BODY[name][0] * vel / 127 * np.abs(a).max())
        tail = a[TOT:]; a = a[:TOT]; a[:len(tail[:TOT])] += tail[:TOT]  # let tails wrap into the start
        out[name] = (a * g, inst[0])
    B = lambda i: i * BEAT
    lay("0_kick", [(B(i), 38, 127) for i in range(BEATS)], (M, mem(.05, .35, .08)), [pb.HighpassFilter(30), pb.Compressor(-14, 4), pb.Distortion(4)])
    lay("1_broken", [(B(i) + BEAT * o, 38, 110) for i in range(BEATS) for o in ((.75,) if i % 2 == 0 else (.5, .75)) if (i // 4) % 2 == 1 or i % 4 == 3], (M, mem(.05, .3, .06)), [pb.HighpassFilter(30), pb.Compressor(-14, 4), pb.Distortion(5)], .9)
    lay("2_bass", [(B(i) + BEAT / 2, 38 + [0, 0, 3, 5][(i // 16) % 4], 100) for i in range(BEATS)], (M, mem(.1, .12, .03)), [pb.LowpassFilter(220), pb.Distortion(6)], .8)
    r = rng("rave-metal"); mt = [(B(i) + BEAT / 2, 100, 70) for i in range(BEATS)] + [(B(i), 61, 100) for i in range(1, BEATS, 2)] + [(B(i / 2) + r.uniform(0, .01), 64 + int(r.integers(0, 6)), int(r.integers(30, 80))) for i in range(BEATS * 2) if r.random() < .5]
    lay("3_metal", mt, (G, {}), [pb.HighpassFilter(1200), rev(.3, .15)], .55)
    acid = [(B(i / 2), 43 + [0, 12, 0, 7, 0, 10, 3, 0][i % 8], 90) for i in range(0, BEATS * 2) if (i % 8) not in (1, 4)]
    lay("4_acid", acid, ("TrapezoidSynth", {}), [pb.LowpassFilter(1800), pb.Distortion(10), rev(.2, .12)], .6)
    pa = pad("EnvelopedSine", [55, 62, 67, 71], BEATS * BEAT, [pb.LowpassFilter(1400), rev(.9, .4)], 50); a2 = np.zeros(TOT, np.float32); a2[:min(TOT, len(pa))] = pa[:TOT]; out["5_mental"] = (a2, "EnvelopedSine")
    r = rng("rave-voice"); v = np.zeros(TOT, np.float32)
    for i in range(6):
        n = int(r.uniform(.3, .8) * R); t = np.arange(n) / R; cf = r.choice([400, 800, 1600]); sp = band(noise(r, n / R), cf * .8, cf * 1.2) * np.sin(np.pi * t / t[-1]) ** 2; at(v, sp.astype(np.float32), B(r.integers(0, BEATS)) + BEAT * .5, 1.)
    out["6_voices"] = (v * 1.2, "noise+filters")
    lay("7_heart", [(B(i * 4) + d, 31, 90 - 20 * j) for i in range(BEATS // 4) for j, d in enumerate((0, .22))], (M, mem(.2, .5, .1)), [pb.LowpassFilter(160), rev(.7, .3)], 1.)  # two beats of the heart under the rock, every bar
    return out

DAY = dict(farm=farm, town=town, fronts=fronts, forest=forest, stage=stage, sea=sea, bottom=bottom)
if __name__ == "__main__":
    want = sys.argv[1:] or list(DAY) + ["rave"]
    for k in want:
        if k == "rave":
            for name, (a, inst) in rave().items(): S.finish(f"Levels/rave/{name}.wav", a, dict(kind="rave.layer", bpm=BPM, beats=BEATS, kick_hz=49, instrument=inst, tool="pedalboard"), peak=.84, fade=.0005, rms_db=WEIGHT[name])
        else:
            a, how = DAY[k](); S.finish(f"Levels/{k}_air.wav", a, dict(how, kind="level.air", level=k, tool="pedalboard"), peak=.5, fade=.001)
        print("done", k, flush=True)
