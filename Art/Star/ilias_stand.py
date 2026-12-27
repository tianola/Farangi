"""The still in which he counts his lamps. -- out_folder [picture.png]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *
from pose import Figure
A = sys.argv[sys.argv.index('--') + 1:]; OUT = A[0]
def hang(rig):
    """The lamps hang from the ends of the rack, wherever it is, and stay upright."""
    for i in range(1, 6):
        o = bpy.data.objects[f'Lamp {i}']
        if 'bone' not in o:
            p = o.matrix_world.translation.copy(); o['bone'] = 'Rack3' if i in (1, 2) else 'Rack2' if i in (3, 5) else 'Rack1'; o['at'] = list(rig.data.bones[o['bone']].matrix_local.inverted() @ p)
        o.location = rig.pose.bones[o['bone']].matrix @ Vector(o['at'])
def count(F):
    F.clear(); F.shift('Hips', (-.045, .01, -.035)); F.turn('Hips', x=2, y=-5, z=-6); F.turn('Spine', x=7, y=6, z=-2); F.turn('Chest', x=5, y=3, z=4); F.up()
    F.foot('R', (-.115, .03, .092), 14, (-.12, -1, 0)); F.foot('L', (.155, -.10, .092), 22, (.25, -1, 0))
    F.turn('Neck', x=-6, y=2, z=-6); F.turn('Head', x=-15, y=-7, z=-8); F.up()
    F.turn('ShoulderL', y=-6); F.turn('ShoulderR', y=8); F.up()
    pole = Vector((.40, -.20, 0)); F.hand('L', pole + Vector((-.012, .072, 1.17)), (.25, -1, .22), (.9, .1, 0), (.7, .5, -.7)); F.fist('L', (62, 78, 50), (0, 30, 30)); p = bpy.data.objects['Pole']; p.location = (.425, -.265, 1.052); p.rotation_euler = (.03, .05, .3); e = bpy.data.objects['Pole end']; e.parent = None; e.location, e.rotation_euler = p.location, p.rotation_euler
    F.hand('R', (-.33, -.36, 1.40), (.22, -.45, .86), (.45, -.45, -.35), (-.75, .25, -.6)); F.fist('R', (72, 85, 50), (18, 35, 20), but=('Index',)); F.curl('R', 'Index', 4, 8, 6)
    F.turn('Rack1', x=-13, y=2); F.turn('Rack3', x=-5); F.up(); hang(F.r); lamp = bpy.data.objects['Lamp 1'].location; F.eyes(lamp + Vector((0, 0, -.18)))
    F.face(browUpL=.9, browUpR=.35, browSad=.25, squintR=.35, wideL=.35, jawOpen=.28, round=.35, smileL=.25)
if __name__ == '__main__':
    F = Figure(bpy.data.objects['Rig']); count(F); bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(OUT + '/ilias_6_stand.blend'))
    if len(A) > 1:
        import tempfile, numpy as np; studio(); T = []
        for at, frm, lens in (((0, -.1, 1.15), (.9, -4.4, 1.25), 50), ((0, -.1, 1.15), (-3.6, -2.7, 1.1), 50), ((0, -.1, 1.66), (.55, -1.7, 1.6), 70)):
            look(at, frm, lens); p = tempfile.mktemp('.png'); shot(p, 560, 800, samples=16); im = bpy.data.images.load(p); a = np.empty(560 * 800 * 4, np.float32); im.pixels.foreach_get(a); T.append(a.reshape(800, 560, 4))
        a = np.concatenate(T, 1); im = bpy.data.images.new('s', a.shape[1], a.shape[0]); im.pixels.foreach_set(a.ravel()); im.filepath_raw = os.path.abspath(A[1]); im.file_format = 'PNG'; im.save()
