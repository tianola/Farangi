"""Every remaining sound: the ones RimSound.cs makes today (same names, so the game can swap them in), then doors, ropes and
machines, the abilities, the enemies and the menus. python Art/Sound/things.py [rim|things|abilities|fight|ui]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np, pedalboard as pb
import sound as S
from footsteps import noise, shape, band, M, G, D, mem
from hands import loop, rng
from levels import tt, slow, wind, hit, rev, at
R = S.RATE; E, IS, TR = "EnvelopedSine", "IterativeSinCluster", "TrapezoidSynth"
def f32(a): return np.asarray(a, np.float32)
def buf(secs): return np.zeros(int(secs * R), np.float32)
def place(secs, *parts):
    """parts: (sound, start s, gain)"""
    out = buf(secs)
    for a, t, g in parts: at(out, f32(a), t, g)
    return out
def puff(r, secs, lo, hi, attack=.002, decay=.05): return band(shape(noise(r, secs), attack, decay), lo, hi)
def ring(note, vel=80, secs=1.2, hp=200, room=.5): return S.play(D, [(int(note), int(vel), 0, .03)], secs, {}, fx=[pb.HighpassFilter(hp), rev(room, .3)], tail=.8)
def knock(note, vel=90, hp=60): return hit(G, int(note), int(vel), {}, [pb.HighpassFilter(hp)], tail=.25)
def skin(note, vel=90, fb=.2, rel=.1): return hit(M, int(note), int(vel), mem(fb, rel, .02), tail=.25)
def glide(f0, f1, secs, harm=(1.,), breath=0., vib=0., r=None, env=None):
    t = tt(secs); k = t / secs; f = f0 + (f1 - f0) * k * k * (3 - 2 * k); ph = 2 * np.pi * np.cumsum(f * (1 + vib * np.sin(t * 36))) / R
    x = sum(h * np.sin(ph * (i + 1)) for i, h in enumerate(harm)) + (breath * r.uniform(-1, 1, len(t)) if breath else 0)
    return f32(x * (np.sin(np.clip(k * 1.02, 0, 1) * np.pi) if env is None else env(t, k)))
def creak(r, secs, f0, f1, lo=80, hi=1600):
    """Stick and slip: a train of small catches whose rate slides, which is what wood and old iron do."""
    t = tt(secs); ph = np.cumsum((f0 + (f1 - f0) * t / secs) * (1 + .25 * np.sin(t * 17 + r.uniform(0, 6)))) / R
    x = np.where(np.mod(ph, 1) < .16, 1., -.12) * np.sin(np.clip(t / secs, 0, 1) * np.pi)
    return band(f32(x), lo, hi)
def vowels(r, secs, pitch, shapes, rate=(.09, .2), gap=.04):
    """A mumbled voice with no words: a buzz through two moving resonances, syllable by syllable."""
    out = buf(secs); a = .02
    while a < secs - .25:
        l = r.uniform(*rate); f = pitch * r.uniform(.85, 1.2); t = tt(l); buzz = f32(np.mod(np.cumsum(f * (1 - .12 * t / l)) / R, 1) - .5)
        f1, f2 = shapes[int(r.integers(len(shapes)))]; syl = band(buzz, f1 * .8, f1 * 1.25) + .5 * band(buzz, f2 * .85, f2 * 1.18)
        at(out, f32(syl * np.sin(np.pi * t / l)), a); a += l + r.uniform(0, gap) + (.25 if r.uniform() < .15 else 0)
    return out
VOW = [(700, 1200), (400, 2000), (300, 900), (500, 1500), (600, 1000)]

# ---- the names RimSound asks for ----
def leaves(r):
    out = wind(r, 16., 2000, 6500, .11) * .4 + wind(r, 16., 180, 800, .07) * .7
    for t in np.cumsum(r.uniform(.3, 1.6, 20)):
        if t < 15.2: at(out, puff(r, .06, 2600, 6000, .001, .008), t, r.uniform(.1, .35))
    return loop(f32(out), .5)
def deep(r):
    pad = S.play(E, [(n, 55, 0, 19.5) for n in (28, 29, 40)], 20., fx=[pb.LowpassFilter(260), rev(.9, .4)], tail=1.)[:20 * R]
    return loop(f32(pad * .9 + wind(r, 20., 60, 240, .05) * .5), .5)
def water(r):
    out = band(noise(r, 6.), 700, 2600) * .5 + band(noise(r, 6.), 3200, 7000) * .2 * (.8 + .2 * np.sin(tt(6.) * 7))
    for _ in range(60): at(out, glide(r.uniform(500, 900), r.uniform(1100, 1900), .04), r.uniform(0, 5.9), r.uniform(.03, .1))
    return loop(f32(out), .5)
def moss(q):
    def make(r): return place(.3, (puff(r, .26, 420 + q * 90, 1500 + q * 200, .04, .06), 0, .5), (skin(31 + q, 70, .25, .1), .008, .8), (puff(r, .03, 1500, 3500, .001, .004), .07 + q * .01, .25))
    return make
def plank(r): return place(.45, (knock(44, 110), 0, 1.), (knock(51, 60, 200), .015, .45), (puff(r, .06, 900, 4000, .001, .012), .12, .12))
def bell(r): return S.play(D, [(96, 55, 0, .02), (103, 35, 0, .02)], 1., {}, fx=[pb.HighpassFilter(1500), rev(.3, .2)], tail=.2)
def hop(r): return place(.24, (skin(45, 95, .15, .05), 0, .9), (puff(r, .2, 800, 3000, .001, .035), .004, .3))
def card(r): return place(.75, (puff(r, .7, 1500, 4500, .08, .12), .03, .7), (puff(r, .3, 2200, 6000, .04, .05), .37, .5), (knock(55, 70, 150), .5, .8))
def drop(r): return place(.5, (glide(900, 2300, .11, env=lambda t, k: np.exp(-t * 28)), 0, 1.), (glide(1500, 3000, .05, env=lambda t, k: np.exp(-t * 60)), .12, .2))
def creak_(r): return S.mix(1.6, (creak(r, 1.6, 70, 140, 90, 1400), 0, 1.), (knock(38, 40, 40), 1.2, .2))
def beast(r):
    t = tt(5.); f = 74 + 30 * np.sin(t * 1.25) - 4 * t; ph = 2 * np.pi * np.cumsum(f) / R
    x = f32((np.sin(ph) + .5 * np.sin(ph * 2.02) + .3 * np.sin(ph * 3.01) + .25 * np.sign(np.sin(ph * .5))) * np.sin(np.pi * t / 5) ** 2 * (.75 + .25 * np.sin(t * 31)))
    return pb.Pedalboard([pb.LowpassFilter(900), rev(.95, .45)])(f32(x + puff(r, 5., 150, 700, 1.5, 3.) * .2)[None], R)[0]
def two_notes(r): return place(.95, (glide(1180, 1240, .3, (1., .08), .05, .004, r), 0, .8), (glide(1300, 1780, .55, (1., .08), .05, .006, r), .32, 1.))
def whistle(r): return two_notes(r)
def echo(r):
    one = two_notes(r); out = place(2.6, *[(band(one, 500, 5000 - k * 1100), k * .42, .7 * .45 ** k) for k in range(4)])
    return pb.Pedalboard([rev(.8, .35)])(out[None], R)[0]
def cloth(r):
    flap = puff(r, .8, 250, 1400, .01, .2) * (1 + .5 * np.sin(tt(.8) * 46))
    return place(.8, (flap, 0, .8), (puff(r, .3, 900, 3500, .02, .05), .02, .5), (skin(30, 100, .2, .08), .01, .8))
def song(r):
    line = [(0, 2), (1, 1), (3, 2), (4, 3), (3, 1), (1, 1), (0, 3), (-2, 1), (0, 2), (3, 1), (6, 2), (4, 2), (3, 1), (1, 2), (0, 4)]
    out = buf(24.5); a = 0.
    for step, beats in line:
        f = 220 * 2 ** (step / 12); l = beats * .84; t = tt(l * 1.08); env = np.minimum(1, t * 7) * np.clip((l * 1.08 - t) * 6, 0, 1)
        ph = 2 * np.pi * np.cumsum(f * (1 + .012 * np.sin(t * 32.7) * np.minimum(1, t))) / R
        hum = f32(np.sin(ph) + .42 * np.sin(2 * ph) + .2 * np.sin(3 * ph) + .08 * np.sin(5 * ph) + .06 * r.uniform(-1, 1, len(t)))
        at(out, f32(band(hum, 150, 1100) * env), a); a += l
    under = S.play(E, [(45, 40, 0, 24.)], 24.5, fx=[pb.LowpassFilter(300)], tail=.5)[:len(out)]
    out += under * .25
    return loop(f32(pb.Pedalboard([rev(.6, .25)])(out[None], R)[0]), .5)
def breath(r):
    t = tt(2.4); env = np.maximum(0, np.sin(t * 2.6)) ** 2 * np.where(t < 1.2, .5, .8)
    return f32((band(noise(r, 2.4), 450, 1300) + .4 * band(noise(r, 2.4), 2000, 3200)) * env)
def voice(r): return f32(vowels(r, 4.6, 165, VOW) + puff(r, 4.6, 1200, 1900, .01, 30) * .04)
RIM = dict(leaves=leaves, deep=deep, water=water, moss0=moss(0), moss1=moss(1), moss2=moss(2), plank=plank, bell=bell, hop=hop, card=card, drop=drop,
           creak=creak_, beast=beast, whistle=whistle, echo=echo, cloth=cloth, song=song, breath=breath, voice=voice)

# ---- doors, ropes, machines, the house ----
def door_open(r): return place(1.3, (knock(62, 80, 300), 0, .5), (creak(r, .9, 45, 110, 100, 1800), .08, .8), (puff(r, .5, 120, 700, .15, .15), .2, .3))
def door_shut(r): return place(.8, (creak(r, .3, 120, 80), 0, .35), (knock(34, 120, 35), .28, 1.), (knock(58, 80, 300), .33, .4), (ring(int(80 + r.integers(0, 4)), 30, .3, 1500, .2), .34, .15))
def latch(r): return place(.3, (knock(66, 90, 500), 0, .7), (ring(int(76 + r.integers(0, 6)), 55, .2, 900, .2), .05, .4))
def locked(r): return place(.6, *[(knock(50 + int(r.integers(0, 3)), 90, 150), .02 + i * .13, .8 - i * .2) for i in range(3)])
def big_bell(r):
    hum = S.play(E, [(46, 80, 0, .1), (58, 60, 0, .1), (61, 40, 0, .1)], 5., fx=[rev(.8, .3)], tail=1.)
    return place(6., (ring(58, 120, 5., 80, .8), 0, 1.), (hum, 0, .5))
def phone_ring(r):
    burst = buf(1.)
    for i in range(20): at(burst, ring(84 + 3 * (i % 2), 70, .2, 1200, .2), i * .05, .6)
    return place(3., (burst, 0, 1.), (burst, 1.45, 1.))
def handset(r): return place(.5, (knock(63, 90, 400), 0, .8), (knock(70, 60, 700), .09, .5), (puff(r, .3, 2500, 7000, .02, .1), .12, .08))
def phone_line(r): return loop(f32(band(noise(r, 4.), 900, 2400) * .12 + glide(425, 425, 4., env=lambda t, k: 1.) * .08), .4)
def well_rope(r): return loop(f32(place(4.2, *[(creak(r, .5, 90, 130, 200, 2200), i * .7, .7) for i in range(6)], *[(ring(79, 25, .2, 1200, .3), i * .7 + .35, .15) for i in range(5)]) + wind(r, 4.2, 300, 1500, .4) * .05), .2)
def cable_run(r): t = tt(5.); return loop(f32(band(noise(r, 5.), 250, 1500) * .3 + np.sin(2 * np.pi * 63 * t) * .25 * (.8 + .2 * np.sin(t * 9)) + place(5., *[(knock(72, 45, 800), i * .62, .5) for i in range(8)])), .4)
def cable_brake(r):
    t = tt(1.4); sq = np.sin(2 * np.pi * np.cumsum(2100 - 700 * t + 90 * np.sin(t * 60)) / R) * np.sin(np.pi * t / 1.4) ** 2
    return place(1.8, (band(f32(sq + .6 * r.uniform(-1, 1, len(t)) * np.sin(np.pi * t / 1.4)), 700, 5000), 0, .5), (knock(30, 120, 30), 1.35, 1.), (ring(52, 70, .4, 200, .4), 1.37, .35))
def lamp_on(r): return place(.9, (knock(74, 80, 900), 0, .6), (puff(r, .7, 200, 1400, .15, .25), .07, .6))
def lamp_off(r): return place(.5, (knock(70, 70, 900), 0, .5), (puff(r, .35, 300, 1800, .005, .07), .05, .7))
def chest_open(r): return place(1.1, (ring(72, 45, .2, 900, .2), 0, .25), (knock(46, 80, 80), .03, .7), (creak(r, .7, 60, 130, 90, 1200), .12, .7))
def chest_shut(r): return place(.6, (knock(32, 115, 35), .05, 1.), (ring(74, 40, .2, 900, .2), .1, .2), (puff(r, .2, 200, 900, .002, .04), .06, .5))
def pour(r):
    out = buf(2.2); t = tt(2.2); out += f32(band(noise(r, 2.2), 600, 3500) * .35 * np.minimum(1, t * 6) * np.clip((2.2 - t) * 3, 0, 1))
    for _ in range(45): at(out, glide(r.uniform(350, 700), r.uniform(800, 1500), .045), r.uniform(.05, 1.9), r.uniform(.05, .16))
    return out
def hoe(r): return place(.7, (skin(28, 115, .2, .08), 0, 1.), (puff(r, .5, 300, 2600, .002, .1), .01, .7), (puff(r, .3, 1500, 5000, .02, .06), .16, .25))
def sow(r): return place(.6, *[(puff(r, .02, 2000, 7000, .001, .004), r.uniform(.02, .45), r.uniform(.3, .8)) for _ in range(16)], (skin(33, 50, .15, .05), .04, .5))
def pick(r): return place(.5, (creak(r, .14, 180, 320, 300, 3000), 0, .5), (knock(68, 80, 600), .14, .5), (puff(r, .3, 900, 4500, .005, .07), .15, .6))
def sizzle(r):
    out = band(noise(r, 4.), 3500, 9000) * .18
    for _ in range(140): at(out, puff(r, .015, 1500, 6000, .0005, .003), r.uniform(0, 3.9), r.uniform(.1, .7))
    return loop(f32(out + wind(r, 4., 120, 500, .5) * .15), .3)
def hammer(r): return place(.6, (knock(48, 127, 90), 0, 1.), (ring(int(81 + r.integers(0, 4)), 60, .3, 1400, .2), .003, .35), (puff(r, .1, 600, 3000, .001, .02), .004, .3))
def cut(r): return place(.7, (puff(r, .2, 2500, 8000, .05, .04), 0, .5), (knock(56, 100, 250), .13, .7), (creak(r, .35, 300, 60, 100, 2500), .15, .5))
def bed(r): return place(1.6, (creak(r, .7, 40, 75, 80, 900), 0, .5), (puff(r, 1., 150, 900, .2, .3), .15, .5), (skin(28, 45, .15, .08), .2, .5))
def sip(r): return place(.9, (puff(r, .35, 900, 3000, .12, .1) * (1 + .7 * np.sin(tt(.35) * 180)), 0, .6), (glide(320, 190, .12), .48, .4))
def munch(r): return place(1., *[(puff(r, .1, 500, 3800, .003, .025) * (1 + .6 * np.sin(tt(.1) * 260)), .05 + i * .28 + r.uniform(0, .04), .8 - i * .15) for i in range(3)])
def basket(r): return place(.7, *[(creak(r, .12, 140, 240, 300, 2800), i * .1 + r.uniform(0, .05), .35) for i in range(4)], (knock(41, 70, 70), .42, .7))
THINGS = [door_open, door_shut, latch, locked, big_bell, phone_ring, handset, lamp_on, lamp_off, chest_open, chest_shut, pour, hoe, sow, pick, hammer, cut, bed, sip, munch, basket, cable_brake]
THING_LOOPS = [phone_line, well_rope, cable_run, sizzle]

# ---- abilities ----
def hook_throw(r): return place(.8, (puff(r, .5, 600, 3000, .22, .09), 0, .7), (ring(int(83 + r.integers(0, 3)), 45, .3, 1500, .2), .03, .25), (band(noise(r, .5), 1500, 5000) * (tt(.5) % .03 < .012) * np.exp(-tt(.5) * 6), .22, .3))
def hook_catch(r): return place(.9, (ring(67, 110, .6, 300, .35), 0, .8), (knock(50, 100, 120), .004, .7), (creak(r, .45, 130, 260, 200, 2600), .1, .5))
def brush(r): return place(1.1, (band(noise(r, .9), 1200, 4800) * np.sin(np.pi * tt(.9) / .9) ** .6 * (.7 + .3 * np.sin(tt(.9) * 90)), .02, .6), (skin(36, 40, .3, .18), .03, .3))
def echo_show(r):  # something hidden answers: three rising glass notes
    notes = [hit(D, n, 50, {}, [pb.HighpassFilter(900), rev(.85, .5)], tail=1.2) for n in (79, 83, 88)]
    return place(2., *[(a, i * .17, 1. - i * .2) for i, a in enumerate(notes)])
def beat_good(r): return place(.4, (skin(38, 120, .15, .07), 0, 1.), (hit(IS, 76, 60, None, [pb.HighpassFilter(800)], tail=.15), .004, .35))
def beat_miss(r): return place(.4, (skin(27, 80, .35, .12), 0, .8), (glide(210, 120, .2, (1., .6, .4)), .01, .35))
def stage_lever(r): return place(2.2, (knock(36, 120, 40), 0, 1.), (creak(r, 1.3, 35, 90, 60, 900), .12, .9), (knock(30, 127, 30), 1.45, 1.), (ring(45, 60, .8, 100, .7), 1.47, .3))
def paper_face_on(r): return place(1., (puff(r, .5, 1500, 5500, .05, .1) * (1 + np.sin(tt(.5) * 130)), 0, .6), (puff(r, .2, 2500, 6500, .01, .03), .34, .5), (breath(r)[:int(.6 * R)], .4, .5))
def paper_face_off(r): return place(.8, (puff(r, .12, 1800, 7000, .001, .03), 0, .9), (puff(r, .5, 1200, 4500, .06, .09) * (1 + np.sin(tt(.5) * 95)), .1, .6))
ABILITIES = [hook_throw, hook_catch, brush, echo_show, beat_good, beat_miss, stage_lever, paper_face_on, paper_face_off]

# ---- the ones who steal ----
def foe_call(r):
    k = r.uniform(.75, 1.3); a = vowels(r, 1.4, 92 * k, [(300, 2300), (900, 1400), (250, 700)], (.12, .4), .02)
    return pb.Pedalboard([pb.PitchShift(semitones=float(r.integers(-4, 3))), rev(.5, .3)])(f32(a + creak(r, 1.4, 25 * k, 60 * k, 100, 900) * .3)[None], R)[0]
def foe_hit(r): return place(.6, (skin(29 + int(r.integers(0, 4)), 127, .25, .1), 0, 1.), (puff(r, .15, 700, 5000, .001, .025), 0, .7), (vowels(r, .5, 140, [(600, 1000)], (.12, .2)), .03, .4))
def foe_steal(r):  # a sound or a colour leaves you: everything sucked upwards
    return place(1.2, (puff(r, 1.1, 500, 4000, .9, 3.) * np.clip((1.1 - tt(1.1)) * 12, 0, 1), 0, .6), (glide(180, 900, 1.05, (1., .3), env=lambda t, k: k ** 2 * np.clip((1 - k) * 12, 0, 1)), 0, .5))
def taken_back(r):
    notes = [hit(D, n, 70, {}, [pb.HighpassFilter(500), rev(.7, .35)], tail=.9) for n in (67, 74, 79)]
    return place(1.6, (puff(r, .2, 800, 4000, .001, .04), 0, .5), *[(a, .03 + i * .07, .8) for i, a in enumerate(notes)])
def paper_near(r): return loop(f32(place(4.2, *[(puff(r, .25, 1500, 5000, .08, .05) * (1 + np.sin(tt(.25) * r.uniform(70, 160))), i * .52 + r.uniform(0, .1), r.uniform(.3, .8)) for i in range(8)])), .2)
FIGHT = [foe_call, foe_hit, foe_steal, taken_back]

# ---- menus and notices ----
def tick(r): return knock(72, 60, 900)
def press(r): return place(.25, (knock(63, 90, 400), 0, .9), (skin(50, 50, .1, .03), .002, .4))
def no(r): return place(.4, (knock(43, 80, 120), 0, .9), (knock(39, 70, 120), .12, .8))
def coin(r): return place(.7, (ring(93, 75, .4, 2000, .2), 0, .8), (ring(98, 60, .4, 2000, .2), .07, .6))
def done(r): return place(1.8, *[(hit(D, n, 65, {}, [pb.HighpassFilter(400), rev(.6, .3)], tail=1.), i * .16, .8) for i, n in enumerate((67, 71, 74, 79))])
def page(r): return place(.6, (puff(r, .35, 1400, 5500, .08, .08), 0, .7), (puff(r, .15, 2500, 7000, .01, .025), .27, .5))
UI = [tick, press, no, coin, done, page]

def save(path, a, seed, kind, peak=.7, fade=.004):
    S.finish(path, f32(a), dict(kind=kind, seed=seed, tool="pedalboard", source="Art/Sound/things.py"), peak=peak, fade=fade)

if __name__ == "__main__":
    want = sys.argv[1:] or ["rim", "things", "abilities", "fight", "ui"]
    if "rim" in want:
        for name, f in RIM.items():
            save(f"Rim/{name}.wav", f(rng("rim", name)), "rim" + name, "rim." + name, peak=.8, fade=.001 if name in ("leaves", "deep", "water", "song") else .004); print(name, flush=True)
    for group, folder, list_, n in (("things", "Things", THINGS, 3), ("abilities", "Abilities", ABILITIES, 3), ("fight", "Fight", FIGHT, 4), ("ui", "Ui", UI, 1)):
        if group not in want: continue
        for f in list_:
            for k in range(n): save(f"{folder}/{f.__name__}_{k}.wav", f(rng(f.__name__, k)), f.__name__ + str(k), group + "." + f.__name__, peak=.45 if group == "ui" else .7)
            print(f.__name__, flush=True)
    for group, folder, list_ in (("things", "Things", THING_LOOPS), ("fight", "Fight", [paper_near])):
        if group not in want: continue
        for f in list_: save(f"{folder}/{f.__name__}_loop.wav", f(rng(f.__name__)), f.__name__, group + "." + f.__name__, peak=.6, fade=.001); print(f.__name__, flush=True)
