"""Pictures of the face of a saved step, one for each mix of moves: blender -b file.blend --python faces.py -- out.png w h"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *
import numpy as np
A = sys.argv[sys.argv.index('--') + 1:]; out = A[0]; which = A[1] if len(A) > 1 else 'faces'
if bpy.context.scene.world is None or not bpy.data.lights: studio()
MIX = {'rest': {}, 'blink': dict(blinkL=1, blinkR=1), 'surprise': dict(wideL=1, wideR=1, browUpL=1, browUpR=1, jawOpen=.7, round=.7), 'happy': dict(smileL=1, smileR=1, squintL=.8, squintR=.8, browUpL=.3, browUpR=.3, jawOpen=.25), 'sad': dict(browSad=1, frownL=.9, frownR=.9, blinkL=.3, blinkR=.3),
       'cross': dict(browDownL=1, browDownR=1, squintL=.6, squintR=.6, frownL=.6, frownR=.6, press=.6), 'doubt': dict(browUpL=1, browDownR=.9, squintR=.7, frownL=.5, round=.3), 'puff': dict(puff=1, round=.8, browUpL=.5, browUpR=.5)}
import tempfile; tiles = []
def put(m):
    for ob in bpy.data.objects:
        if ob.type == 'MESH' and ob.data.shape_keys:
            for k in ob.data.shape_keys.key_blocks:
                if k.name != 'Basis': k.value = m.get(k.name, 0)
def grab(w, h):
    p = tempfile.mktemp('.png'); shot(p, w, h, samples=16); im = bpy.data.images.load(p); a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); return a.reshape(h, w, 4)
if which == 'faces':
    look((0, -.07, 1.70), (.42, -1.55, 1.72), 85); rows = [[(put(MIX[n]), grab(420, 470))[1] for n in r] for r in (['rest', 'blink', 'surprise', 'happy'], ['sad', 'cross', 'doubt', 'puff'])]
elif which == 'turn':
    put({}); rows = [[(look((0, -.05, 1.18), p, 50), grab(420, 760))[1] for p in ((0, -4.6, 1.1), (3, -3.5, 1.2), (4.6, 0, 1.1), (-2.5, 3.9, 1.2))]]
elif which == 'head':
    put({}); rows = [[(look((0, -.05, 1.70), p, 85), grab(560, 640))[1] for p in ((0, -1.6, 1.70), (.95, -1.3, 1.72), (1.6, -.1, 1.72))]]
a = np.concatenate([np.concatenate(r, 1) for r in rows[::-1]], 0); im = bpy.data.images.new('sheet', a.shape[1], a.shape[0]); im.pixels.foreach_set(a.ravel()); im.filepath_raw = os.path.abspath(out); im.file_format = 'PNG'; im.save()
