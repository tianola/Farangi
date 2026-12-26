"""The one mood of the whole game: dark and surreal. Every file passes through here on its way out (sound.finish).
Darker: pitched down, highs taken off, long damped rooms. Surreal: a shadow an octave under, tape that drifts,
a frequency shift that pulls overtones out of tune, and in the air and music, things heard backwards before they happen."""
import zlib
import numpy as np, pedalboard as pb
from scipy.signal import hilbert
R = 44100
LOOPS = ("leaves", "deep", "water", "song")

#        semitones, lowpass Hz, shadow, room, wet, tail s, shift Hz, shift mix, drift
CHAINS = {
    "Footsteps": (-3, 5200, .16, .55, .16, .35, 23, .10, .002),
    "Hands":     (-3, 5200, .25, .75, .22, .9, 31, .20, .006),
    "Things":    (-4, 4800, .30, .85, .28, 1.4, 37, .28, .008),
    "Abilities": (-3, 6000, .35, .90, .34, 1.8, 61, .35, .010),
    "Fight":     (-5, 5000, .40, .88, .32, 1.6, 47, .40, .012),
    "Ui":        (-4, 5000, .18, .70, .24, .7, 29, .15, .004),
    "Rim":       (-3, 5000, .28, .85, .28, 1.4, 33, .22, .007),
    "Levels":    (-3, 4500, .30, .93, .30, 0, 17, .18, .004),
    "Music":     (0, 4200, .26, .93, .30, 0, 7, .22, .0035),
}
def _fx(a, *plugins): return pb.Pedalboard(list(plugins))(a.astype(np.float32)[None], R)[0]
def _room(a, size, wet): return _fx(a, pb.Reverb(room_size=size, damping=.75, wet_level=wet, dry_level=1 - wet * .5, width=0))
def _norm(a, like): return a * (np.abs(like).max() / (np.abs(a).max() + 1e-9))
def _shift(a, hz, mix):
    n = 1 << int(np.ceil(np.log2(len(a) + 1))); h = hilbert(a, n)[:len(a)]
    return (1 - mix) * a + mix * np.real(h * np.exp(-2j * np.pi * hz * np.arange(len(a)) / R))
def _drift(a, depth, cycles, phase):
    """Tape that does not run evenly. A whole number of slow cycles, so loops still close."""
    n = len(a); i = np.arange(n); off = depth * n / (2 * np.pi * cycles) * np.sin(2 * np.pi * cycles * i / n + phase)
    return np.interp(i + off, i, a, period=n)
def _backwards(a, size=.92): return _fx(a[::-1], pb.Reverb(room_size=size, damping=.5, wet_level=1., dry_level=0.))[::-1]

def _chain(a, semis, lp, shadow, room, wet, hz, mix, ghost):
    low = _fx(a, pb.PitchShift(semitones=semis)) if semis else a
    under = _fx(low, pb.PitchShift(semitones=-12), pb.LowpassFilter(900))
    x = low + shadow * _room(under, room, .6)
    x = _shift(x, hz, mix)
    if ghost: x = x + ghost * _norm(_backwards(x), x)
    return _room(_fx(x, pb.LowpassFilter(lp)), room, wet).astype(np.float32)

def apply(path, a):
    """Returns the finished sound and the settings used."""
    folder, name = path.split("/")[0], path.rsplit("/", 1)[-1][:-4]; seed = zlib.crc32(path.encode()); r = np.random.default_rng(seed)
    semis, lp, shadow, room, wet, tail, hz, mix, drift = CHAINS[folder]; a = np.asarray(a, np.float64)
    loop = folder in ("Levels", "Music") or name.endswith("_loop") or (folder == "Rim" and name in LOOPS)
    ghost = .22 if folder in ("Levels", "Music") else 0.
    if path.startswith("Levels/rave/"):
        # The hall keeps its tempo and its 49 Hz kick: only the room, and out of tune metal and voices.
        semis, shadow, ghost, drift = (-5 if name == "6_voices" else 0), 0., 0., 0.
        room, wet = .8, (.04 if name in ("0_kick", "1_broken", "2_bass") else .3); lp = 9000; mix = .4 if name in ("3_metal", "6_voices") else 0.
    how = dict(semitones=semis, lowpass=lp, shadow=shadow, room=room, wet=wet, shift_hz=hz, shift_mix=mix, drift=drift, backwards=ghost)
    if loop:
        n = len(a); three = _chain(np.tile(a, 3), semis, lp, shadow, room, wet, hz, mix, ghost)
        out = three[n:2 * n]
        if drift: out = _drift(out, drift, max(1, int(round(n / R / 9))), r.uniform(0, 6.3))
    else:
        out = _chain(np.concatenate([a, np.zeros(int(tail * R))]), semis, lp, shadow, room, wet, hz, mix, ghost)
        if drift: out = _drift(out, drift, 1 + int(r.integers(0, 2)), r.uniform(0, 6.3))
        loud = np.nonzero(np.abs(out) > np.abs(out).max() * .003)[0]; out = out[:max(int(.08 * R), min(len(out), loud[-1] + int(.02 * R)))] if len(loud) else out
    return out.astype(np.float32), how
