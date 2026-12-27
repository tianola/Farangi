"""A quick look at the nook with him in it. -- out_folder out.png [w h]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *
A = sys.argv[sys.argv.index('--') + 1:]; OUT = A[0]
with bpy.data.libraries.load(os.path.abspath(OUT + '/ilias_6_stand.blend')) as (a, b): b.objects = [n for n in a.objects if n not in ('Key', 'Fill', 'Back', 'Cam')]
for o in b.objects: bpy.context.scene.collection.objects.link(o)
w = bpy.data.worlds.new('W'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.10, .13, .17, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .55; bpy.context.scene.world = w
light('Moon', 'SUN', (0, 0, 0), (3, 4, 6), 1.3, (.62, .80, 1)); light('Key', 'AREA', (0, 0, 1.3), (-2.6, -3.4, 3.0), 60, (1, .80, .58), 1.5)
for o in list(bpy.data.objects):
    if o.name.startswith('Lamp') and o.get('lit', True): l = bpy.data.lights.new('l', 'POINT'); l.energy = 5; l.color = (1, .55, .22); l.shadow_soft_size = .05; q = bpy.data.objects.new('l', l); q.location = o.matrix_world.translation - Vector((0, 0, .18)); bpy.context.scene.collection.objects.link(q)
for at, e in (((-1.0, .9, 1.0), 14), ((-1.62, 1.0, 1.7), 5), ((-.36, 1.0, 1.75), 5)): l = bpy.data.lights.new('l', 'POINT'); l.energy = e; l.color = (1, .55, .22); q = bpy.data.objects.new('l', l); q.location = at; bpy.context.scene.collection.objects.link(q)
look((.02, .1, 1.24), (-.42, -5.7, 1.50), 42); shot(os.path.abspath(A[1]), int(A[2]) if len(A) > 2 else 960, int(A[3]) if len(A) > 3 else 640, samples=16)
