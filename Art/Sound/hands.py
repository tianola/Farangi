"""Sounds of the things you do with your hands: oar, crank and ratchet, bucket and well, rope and ladder.
Two sorts, as in the controls plan: moments (one file per event, 4 variants) and loops that the game bends with load, speed and friction
(volume and pitch follow the number, so what you hear is what you pull). python Art/Sound/hands.py"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np, pedalboard as pb
import sound as S
from footsteps import noise, shape, band, M, G, D, mem
R = S.RATE
def rng(*k): return np.random.default_rng(sum(map(ord, "".join(map(str, k)))) * 7919 & 0xffffffff)
def book(path, a, **how): S.finish(path, a, dict(how, tool="pedalboard"), peak=how.pop("peak", .7) if False else .7)
def loop(a, fade=.25):
    n = int(fade * R); k = np.linspace(0, 1, n); body = a[:-n].copy(); body[:n] = body[:n] * np.sqrt(k) + a[-n:] * np.sqrt(1 - k); return body
def tone(f, secs, r, drift=.0):
    t = np.arange(int(secs * R)) / R; return np.sin(2 * np.pi * np.cumsum(f * (1 + drift * np.sin(t * 7 + r.uniform(0, 6)))) / R)

def oar_in(k):   # blade slaps and goes under: slap, bubbling hush
    r = rng("oarin", k); sl = band(shape(noise(r, .5), .002, .05), 400, 5000); plop = S.play(M, [(28 + int(r.integers(0, 4)), 90, 0, .03)], .3, mem(.3, .15, .03), tail=.2)
    bub = band(shape(noise(r, .5), .06, .16), 900, 2800) * (np.sin(np.arange(int(.5 * R)) / R * 70) * .4 + .6)
    return S.mix(.55, (sl, 0, .7), (plop, .004, .8), (bub, .03, .35)), dict(instrument=M, kind="oar.in")
def oar_out(k):  # lifting: drips and a long trail
    r = rng("oarout", k); trail = band(shape(noise(r, .6), .05, .2), 600, 3200); drips = np.zeros(int(.7 * R), np.float32)
    for i in range(int(r.integers(4, 9))):
        d = S.play(M, [(int(78 + r.integers(0, 12)), 40 + int(r.integers(0, 40)), 0, .01)], .12, mem(.1, .02, .005), tail=.03); j = int(r.uniform(.05, .55) * R); drips[j:j + len(d)] += d[:len(drips) - j] * r.uniform(.3, .8)
    return S.mix(.7, (trail, 0, .55), (drips, 0, .6)), dict(instrument=M, kind="oar.out")
def oarlock(k):  # wood on iron under load: one creak, pitch falls
    r = rng("lock", k); n = int(.55 * R); t = np.arange(n) / R; f = 260 + 90 * r.uniform(0, 1) - 130 * t; ph = np.cumsum(f) / R * 2 * np.pi
    c = (np.sign(np.sin(ph)) * .4 + np.sin(ph)) * np.exp(-((t - .22) / .18) ** 2) * (1 + .4 * noise(r, .55)); return band(c.astype(np.float32), 120, 2400), dict(kind="oar.lock", instrument="numpy+filters")
def ratchet(k):  # pawl on a toothed wheel: two clicks, wood and iron
    r = rng("rat", k); a = S.play(G, [(58 + int(r.integers(0, 4)), 100, 0, .01)], .15, {}, fx=[pb.HighpassFilter(300)], tail=.05); b = S.play(D, [(84, 60, 0, .01)], .1, {}, tail=.1)
    return S.mix(.22, (a, 0, .9), (b, .03, .35), (band(shape(noise(r, .05), .001, .008), 2000, 9000), .0, .5)), dict(instrument=G + "+" + D, kind="crank.ratchet")
def bucket_splash(k):
    r = rng("splash", k); sp = band(shape(noise(r, .9), .004, .22), 300, 6500); body = S.play(M, [(26 + int(r.integers(0, 3)), 110, 0, .05)], .6, mem(.35, .25, .05), tail=.3)
    return S.mix(1., (sp, 0, .8), (body, .004, 1.)), dict(instrument=M, kind="bucket.splash")
def bucket_clank(k):
    r = rng("clank", k); a = S.play(D, [(int(55 + r.integers(0, 8)), 105, 0, .03)], .8, {}, fx=[pb.HighpassFilter(180), pb.Reverb(room_size=.35, wet_level=.2, dry_level=.9)], tail=.4)
    return a, dict(instrument=D, kind="bucket.clank")
def rope_grab(k):  # hand closing on fibre: squeak and slap
    r = rng("grab", k); sq = band(shape(noise(r, .25), .02, .06), 1200, 7000) * (1 + np.sin(np.arange(int(.25 * R)) / R * 90)); th = S.play(M, [(40, 70, 0, .02)], .15, mem(.1, .04, .01), tail=.05)
    return S.mix(.3, (sq.astype(np.float32), 0, .5), (th, .01, .6)), dict(instrument=M, kind="rope.grab")
def rope_slip(k):  # fibre running through a hand: a falling rasp
    r = rng("slip", k); n = int(.7 * R); t = np.arange(n) / R; x = noise(r, .7) * np.exp(-t * 3) * (1 + .5 * np.sin(t * 120)); return band(x.astype(np.float32), 800 + int(r.integers(0, 300)), 6500), dict(kind="rope.slip", instrument="numpy+filters")
def hull(k):     # the boat's side meets rock or pier: a hollow wooden thud, a short groan of planks, water slapped back
    r = rng("hull", k); thud = S.play(M, [(24 + int(r.integers(0, 3)), 115, 0, .04)], .5, mem(.25, .22, .03), tail=.3)
    t = np.arange(int(.6 * R)) / R; groan = band((np.sign(np.sin(2 * np.pi * np.cumsum(70 + 40 * np.exp(-t * 4)) / R)) * np.exp(-((t - .2) / .14) ** 2)).astype(np.float32), 90, 900)
    slap = band(shape(noise(r, .5), .01, .14), 300, 2400)
    return S.mix(.9, (thud, 0, 1.), (groan, .05, .3), (slap, .09, .4)), dict(instrument=M, kind="boat.hull")
EVENTS = [oar_in, oar_out, oarlock, ratchet, bucket_splash, bucket_clank, rope_grab, rope_slip, hull]

# loops: the game sets volume and pitch from load, speed and friction
def crank_loop():   # gear wheel turning: pitch follows speed
    r = rng("crank"); n = 4 * R; t = np.arange(n) / R; teeth = (np.sin(2 * np.pi * 9 * t) > .55).astype(np.float32); x = band(teeth, 80, 700) * 1.2 + band(noise(r, 4.) * (.4 + .6 * teeth), 400, 2500) * .3
    x = x + .3 * tone(55, 4., r) * (1 + .3 * np.sin(2 * np.pi * 2.25 * t)); return loop(x.astype(np.float32)), dict(kind="crank.loop", instrument="numpy+filters")
def rope_strain_loop():  # fibres stretching: loud and high when the grip is heavy
    r = rng("strain"); n = 5 * R; t = np.arange(n) / R; f = 380 + 60 * np.sin(t * 1.3) + 40 * np.sin(t * 3.7); ph = np.cumsum(f) / R * 2 * np.pi
    x = (np.sin(ph) + .5 * np.sign(np.sin(ph * 1.5))) * (.35 + .65 * np.abs(np.sin(t * 1.9 + 1))) * (1 + .5 * noise(r, 5.)); return loop(band(x.astype(np.float32), 200, 3600)), dict(kind="rope.strain.loop", instrument="numpy+filters")
def water_loop():  # the hull moving through water: the faster the oars, the louder
    r = rng("water"); x = band(noise(r, 6.), 200, 1800) * (.6 + .4 * np.sin(np.arange(6 * R) / R * 1.1)) + band(noise(r, 6.), 1600, 6500) * .25 * (.5 + .5 * np.sin(np.arange(6 * R) / R * 5.3 + 1)); return loop(x.astype(np.float32)), dict(kind="water.hull.loop", instrument="numpy+filters")
LOOPS = {"crank": crank_loop, "rope_strain": rope_strain_loop, "water_hull": water_loop}

if __name__ == "__main__":
    for f in EVENTS:
        for k in range(4): a, how = f(k); S.finish(f"Hands/{f.__name__}_{k}.wav", a, dict(how, variant=k, tool="pedalboard"), peak=.7)
        print("done", f.__name__, flush=True)
    for name, f in LOOPS.items(): a, how = f(); S.finish(f"Hands/{name}_loop.wav", a, dict(how, tool="pedalboard"), peak=.6, fade=.001)
    print("loops done")
