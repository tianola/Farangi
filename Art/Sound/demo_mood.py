"""Before and after, one pair at a time: the sound as committed at BEFORE, a short gap, the sound now. python Art/Sound/demo_mood.py"""
import io, os, subprocess, numpy as np, soundfile as sf
R = 44100; D = "Client/Assets/Gorge/Sound/Resources/GorgeSound/"; BEFORE = "4c460ef"
PAIRS = [("Music/farm", 14), ("Music/town", 12), ("Levels/forest_air", 10), ("Levels/rave/6_voices", 6), ("Footsteps/plank/land_walk_0", 0), ("Footsteps/moss/land_walk_0", 0),
         ("Rim/whistle", 0), ("Things/door_open_0", 0), ("Things/big_bell_0", 0), ("Abilities/echo_show_0", 0), ("Fight/foe_call_0", 0), ("Ui/done_0", 0)]
def old(n): return sf.read(io.BytesIO(subprocess.run(["git", "show", f"{BEFORE}:{D}{n}.wav"], capture_output=True, check=True).stdout))[0]
def cut(a, secs):
    if not secs: return a
    a = a[:int(secs * R)].copy(); k = R // 2; a[-k:] *= np.linspace(1, 0, k); return a
parts = []
for n, secs in PAIRS:
    a, b = cut(old(n), secs), cut(sf.read(D + n + ".wav")[0], secs)
    if n.startswith("Footsteps"):  # one step says little: play four
        a, b = (np.concatenate([np.concatenate([x, np.zeros(max(0, int(.55 * R) - len(x)))]) for _ in range(4)]) for x in (a, b))
    parts += [a, np.zeros(int(.6 * R)), b, np.zeros(int(1.4 * R))]
os.makedirs("Art/Sound/demo", exist_ok=True); sf.write("Art/Sound/demo/before-after.wav", np.concatenate(parts).astype(np.float32), R, subtype="PCM_16"); print(round(sum(map(len, parts)) / R), "s")
