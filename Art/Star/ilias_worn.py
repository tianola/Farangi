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
def sleeves_free(o):
    """In the rest pose the cuffs hang beside the coat's skirt, and each took some weight from the other: a raised hand tore the cuff. A point belongs to the arm or to the skirt, never to both."""
    g = {x.index: x.name for x in o.vertex_groups}; arm = {i for i, n in g.items() if n.startswith(('LowerArm', 'Hand', 'Thumb', 'Index', 'Middle', 'Ring', 'Pinky'))}; low = {i for i, n in g.items() if n.startswith(('Skirt', 'Thigh', 'Hips'))}; done = 0
    for v in o.data.vertices:
        w = {q.group: q.weight for q in v.groups}; a = sum(x for i, x in w.items() if i in arm); b = sum(x for i, x in w.items() if i in low)
        if a > 0 and b > 0:
            for i in (low if a >= .25 else arm) & set(w): o.vertex_groups[i].remove([v.index])
            left = [q for q in v.groups]; t = sum(q.weight for q in left)
            for q in left: q.weight /= max(t, 1e-6)
            done += 1
    # sleeves and cuffs follow the forearm; only what is a glove follows the hand
    import bmesh; bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); seen = set(); cuffs = 0
    for side in 'LR':
        hand = {i for i, n in g.items() if n.endswith(side) and n.startswith(('Hand', 'Thumb', 'Index', 'Middle', 'Ring', 'Pinky'))}; fore = o.vertex_groups.get('LowerArm' + side)
        for v in bm.verts:
            if v.index in seen: continue
            part, todo = [], [v]; seen.add(v.index)
            while todo:
                q = todo.pop(); part.append(q.index)
                for e in q.link_edges:
                    r = e.other_vert(q)
                    if r.index not in seen: seen.add(r.index); todo.append(r)
            weight = lambda ids: sum(q.weight for i in part for q in o.data.vertices[i].groups if q.group in ids)
            h = weight(hand)
            if not h or h > .62 * len(part): continue
            if not weight({i for i, n in g.items() if n.startswith('UpperArm')}):   # the turned-up cuff sits outside the sleeve, not in it
                b = bpy.data.objects['Rig'].data.bones['LowerArm' + side]; A, d = b.head_local, (b.tail_local - b.head_local).normalized()
                for i in part: r = o.data.vertices[i].co - A; r -= d * r.dot(d); o.data.vertices[i].co += r.normalized() * .011
            for i in part:
                vv = o.data.vertices[i]; t = sum(q.weight for q in vv.groups if q.group in hand)
                if t <= 0: continue
                own = sum(q.weight for q in vv.groups if q.group == fore.index); [o.vertex_groups[k].remove([i]) for k in hand & {q.group for q in vv.groups}]; fore.add([i], own + t, 'REPLACE'); cuffs += 1
        seen = set()
    bm.free(); print('MENDED', o.name, done, cuffs, 'line 0')
if not NOOK: [sleeves_free(bpy.data.objects[n]) for n in ('Cloth', 'Things')]
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(OUT + ('/nook_3.blend' if NOOK else '/ilias_5_worn.blend')))
