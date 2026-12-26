"""Own sounds from our own VST3 instruments. Every file written here also gets a line in Art/Sound/provenance.json:
which instrument, which settings, which notes, which effects and which seed, so any sound can be made again.
Run through Art/Sound/.venv (pedalboard).  Nothing here ships in the game; the game only gets the .wav files."""
import json, os, hashlib
import numpy as np
import soundfile as sf
import pedalboard as pb
from pedalboard import Pedalboard
import mood

RATE = 44100
HERE = os.path.dirname(os.path.abspath(__file__))
VST = "C:/Program Files/Common Files/VST3/"
OUT = os.path.normpath(os.path.join(HERE, "..", "..", "Client", "Assets", "Gorge", "Sound", "Resources", "GorgeSound"))
BOOK = os.path.join(HERE, "provenance.json")
_open = {}

def instrument(name):
    """Open an instrument once per run. Only free, synthesized-from-scratch ones are used: no sample libraries."""
    if name not in _open: _open[name] = pb.load_plugin(VST + name + ".vst3")
    return _open[name]

def tune(plug, raw):
    """raw: parameter name -> 0..1 position of its knob, the same number the plug-in saves."""
    for k, v in raw.items(): plug.parameters[k].raw_value = float(v)

def play(name, notes, seconds, raw=None, fx=None, tail=0.0):
    """notes: (midi note, velocity 0..127, start s, length s). Returns mono float32 at RATE."""
    p = instrument(name); p.reset()
    if raw: tune(p, raw)
    from mido import Message
    msgs = []
    for n, v, t, l in notes:
        msgs.append((Message("note_on", note=int(n), velocity=int(v)).bytes(), t)); msgs.append((Message("note_off", note=int(n)).bytes(), t + l))
    a = p(msgs, seconds + tail, RATE, num_channels=2)
    a = a.mean(0)
    if fx: a = Pedalboard(fx)(a[None, :].astype(np.float32), RATE)[0]
    return a.astype(np.float32)

def mix(length, *layers):
    out = np.zeros(int(length * RATE), np.float32)
    for a, at, gain in layers:
        i = int(at * RATE); n = max(0, min(len(a), len(out) - i))
        if n: out[i:i + n] += a[:n] * gain
    return out

def weigh(a, rms_db, peak):
    """Presses the sound until its mean level is rms_db at the given peak. Sample by sample, so a loop still closes."""
    x = a / (np.abs(a).max() + 1e-9); want = 10 ** (rms_db / 20) / peak; lo, hi = .01, 200.
    for _ in range(40):
        g = (lo * hi) ** .5; y = np.tanh(g * x) / np.tanh(g)
        lo, hi = (g, hi) if np.sqrt(np.mean(y * y)) < want else (lo, g)
    return (y * peak).astype(np.float32)

def finish(path, a, how, peak=.8, fade=.004, rms_db=None):
    a, coloured = mood.apply(path.replace("\\", "/"), a); how = dict(how, mood=coloured); top = float(np.max(np.abs(a))) or 1.
    if rms_db is None: a *= peak / top
    else: a = weigh(a, rms_db, peak); how = dict(how, rms_db=rms_db)
    k = int(fade * RATE); a[-k:] *= np.linspace(1, 0, k); a[:8] *= np.linspace(0, 1, 8)
    full = os.path.join(OUT, path); os.makedirs(os.path.dirname(full), exist_ok=True); sf.write(full, a, RATE, subtype="PCM_16")
    book = json.load(open(BOOK)) if os.path.exists(BOOK) else {}
    book[path.replace("\\", "/")] = dict(how, sha=hashlib.sha1(open(full, "rb").read()).hexdigest()[:12], seconds=round(len(a) / RATE, 3))
    json.dump(book, open(BOOK, "w"), indent=1, sort_keys=True)
