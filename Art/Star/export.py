"""Hands a file to Unity. blender -b x.blend --python export.py -- out.fbx person|place"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *
A = sys.argv[sys.argv.index('--') + 1:]; person = A[1] == 'person'
for o in list(bpy.data.objects):
    if o.type in ('CAMERA', 'LIGHT'): bpy.data.objects.remove(o); continue
    if o.type == 'MESH' and o.name.startswith('Eye'):   # the eye is painted by the shader from where a point lies on the ball: uv is that place, seen from the front
        me = o.data; [me.uv_layers.remove(l) for l in list(me.uv_layers)]; me.uv_layers.new(name='Front'); R = max(v.co.length for v in me.vertices); uv = me.uv_layers[0].data
        for l in me.loops: c = me.vertices[l.vertex_index].co; uv[l.index].uv = (c.x / R * .5 + .5, c.z / R * .5 + .5) if c.y < 0 else (3, 3)
    if o.type == 'MESH' and len(o.data.uv_layers) > 1:   # the painted sheet comes first, the plain one is not needed any more
        o.data.uv_layers.remove(o.data.uv_layers['UVMap'])
if person:
    s = bpy.context.scene; s.frame_start, s.frame_end = (s.frame_start, s.frame_end) if len(A) > 2 else (1, 2)
bpy.ops.export_scene.fbx(filepath=os.path.abspath(A[0]), object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', use_mesh_modifiers=not person, mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=person, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0, use_custom_props=True); print('SAVED', A[0])
