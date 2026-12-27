"""Ilias, fifth step: the baked sheets are put on as pictures. Saves ilias_5_worn.blend, which is what goes to Unity."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *
# The normal node must not name its uv map: Eevee 4.5 falls over on it. The active one is Atlas.
A = sys.argv[sys.argv.index('--') + 1:]; OUT = A[0]; NOOK = len(A) > 1 and A[1] == 'nook'
pre = '' if NOOK else 'ilias_'
def worn(sheet):
    m = bpy.data.materials.new('Star' + sheet); m.use_nodes = True; t = m.node_tree; b = t.nodes['Principled BSDF']; uv = t.nodes.new('ShaderNodeUVMap'); uv.uv_map = 'Atlas'
    def pic(which, colour=False):
        n = t.nodes.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(os.path.abspath(f'{OUT}/{pre}{sheet}_{which}.png')); n.image.colorspace_settings.name = 'sRGB' if colour else 'Non-Color'; t.links.new(uv.outputs[0], n.inputs[0]); return n.outputs[0]
    c = pic('colour', True); t.links.new(c, b.inputs['Base Color'])
    if os.path.exists(f'{OUT}/{pre}{sheet}_normal.png'): n = t.nodes.new('ShaderNodeNormalMap'); t.links.new(pic('normal'), n.inputs['Color']); t.links.new(n.outputs[0], b.inputs['Normal']); s = t.nodes.new('ShaderNodeSeparateColor'); t.links.new(pic('mask'), s.inputs[0]); t.links.new(s.outputs[0], b.inputs['Roughness']); t.links.new(s.outputs[2], b.inputs['Metallic'])
    if sheet == 'Skin': b.inputs['Subsurface Weight'].default_value = .15; b.inputs['Subsurface Radius'].default_value = (.02, .006, .004); b.inputs['Subsurface Scale'].default_value = 1.
    return m
PARTS = {'NookWood': ['NookWood'], 'NookThings': ['NookThings'], 'NookRock': ['NookRock'], 'NookLamps': [o.name for o in bpy.data.objects if o.type == 'MESH' and o.name.startswith(('Lamp ', 'Lid ', 'Run legs'))]} if NOOK else {'Skin': ['Skin'], 'Hair': ['Hair'], 'Cloth': ['Cloth'], 'Things': ['Things'], 'Lamps': ['Pole', 'Pole end'] + [f'Lamp {i}' for i in range(1, 6)]}
for sheet, obs in PARTS.items():
    m = worn(sheet)
    for n in obs: o = bpy.data.objects[n]; o.data.materials.clear(); o.data.materials.append(m)
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(OUT + ('/nook_3.blend' if NOOK else '/ilias_5_worn.blend')))
