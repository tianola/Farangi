"""Shared helpers for the sculpted characters. Runs inside Blender 4.5 without a window."""
import bpy, math, os, sys
from mathutils import Vector, Matrix, Quaternion, Euler
TOOLS = os.environ.get('FARANGI_TOOLS', 'E:/10-TOOLS-UTILITIES/farangi-tools')
MESHES = TOOLS + '/base-meshes/x/human-base-meshes-bundle-v1.4.1/human_base_meshes_bundle.blend'

def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def append(names):
    with bpy.data.libraries.load(MESHES) as (a, b): b.objects = [n for n in a.objects if n in names]
    for o in b.objects: bpy.context.scene.collection.objects.link(o)
    return {o.name: o for o in b.objects}

def active(o):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o

def look(at, frm, lens=50, name='Cam'):
    c = bpy.data.objects.get(name)
    if c is None: c = bpy.data.objects.new(name, bpy.data.cameras.new(name)); bpy.context.scene.collection.objects.link(c)
    c.location = frm; c.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); c.data.lens = lens; bpy.context.scene.camera = c; return c

def light(name, kind, at, frm, power, colour=(1, 1, 1), size=1.0):
    l = bpy.data.lights.new(name, kind); l.energy = power; l.color = colour
    if kind == 'AREA': l.size = size
    if kind == 'SUN': l.angle = .1
    o = bpy.data.objects.new(name, l); o.location = frm; o.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.collection.objects.link(o); return o

def studio(world=(.05, .055, .06)):
    w = bpy.data.worlds.new('W'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (*world, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 1.0; bpy.context.scene.world = w
    light('Key', 'AREA', (0, 0, 1.2), (-2.2, -3, 3), 220, (1, .93, .82), 1.5); light('Fill', 'AREA', (0, 0, 1.2), (3, -2, 1.5), 60, (.6, .75, 1), 2.5); light('Back', 'AREA', (0, 0, 1.2), (1.5, 3, 3), 260, (.55, .8, 1), 1.2)

def shot(path, w=800, h=1000, engine='BLENDER_EEVEE_NEXT', samples=32):
    s = bpy.context.scene; s.render.engine = engine; s.render.resolution_x = w; s.render.resolution_y = h; s.render.filepath = path; s.view_settings.view_transform = 'AgX'
    if engine == 'CYCLES': s.cycles.samples = samples; s.cycles.use_denoising = True
    else: s.eevee.taa_render_samples = samples
    bpy.ops.render.render(write_still=True)
