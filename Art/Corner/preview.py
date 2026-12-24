import bpy,sys,math
from mathutils import Vector as V
d,out,skin=sys.argv[sys.argv.index('--')+1:]
def go(files,eye,at,fov,name):
    bpy.ops.wm.read_factory_settings(use_empty=True); s=bpy.context.scene
    for f in files: bpy.ops.import_scene.fbx(filepath=f'{d}/{f}.fbx')
    col=dict(skin=None,tomato=(.6,.05,.02,1),calyx=(.15,.3,.05,1)); 
    for m in bpy.data.materials:
        m.use_nodes=True; n=m.node_tree; b=n.nodes['Principled BSDF'] if 'Principled BSDF' in n.nodes else None
        if not b: continue
        if m.name.startswith('skin'): t=n.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(skin); n.links.new(t.outputs[0],b.inputs[0])
        else: b.inputs[0].default_value=col.get(m.name) or ((.5,.3,.15,1) if 'crate' in m.name else (.15,.15,.16,1))
    for o in list(bpy.data.objects):
        if o.name.startswith('Glass'): bpy.data.objects.remove(o)
    w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.8,.85,.9,1); w.node_tree.nodes['Background'].inputs[1].default_value=1.3
    sun=bpy.data.objects.new('s',bpy.data.lights.new('s','SUN')); sun.data.energy=2; sun.rotation_euler=(.6,.4,.6); s.collection.objects.link(sun)
    c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); s.collection.objects.link(c); s.camera=c; c.data.sensor_fit='VERTICAL'; c.data.angle=math.radians(fov); c.data.clip_start=.03
    c.location=eye; c.rotation_euler=(V(at)-V(eye)).to_track_quat('-Z','Y').to_euler()
    s.render.engine='BLENDER_EEVEE'; s.render.resolution_x=1280; s.render.resolution_y=720; s.render.filepath=f'{out}/{name}.png'; bpy.ops.render.render(write_still=True)
# as Unity stores them the files load back in Blender axes
go(['pickup','hands_wheel'],(.32,-.02,1.36),(.32,-.8,1.05),44,'p_wheel')
go(['crate_tomatoes','hands_harvest'],(0,.52,.62),(0,-.05,.12),58,'p_harvest')
