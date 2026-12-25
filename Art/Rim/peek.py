# Quick look at one or more meshes: clay grey with the open-air and edge channels, no textures.
import bpy,sys,os
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from clay import *
TINT=dict(fern=(.10,.30,.10),broad=(.08,.26,.16),creeper=(.12,.33,.10),crown=(.10,.28,.12),grass=(.17,.33,.06),clover=(.10,.33,.08),stem=(.16,.16,.06),coil=(.25,.35,.08),glow=(.2,1,.8),cap=(.55,.35,.22),foot=(.6,.55,.45),gill=(.5,.42,.32),rock=(.22,.26,.27),bark=(.16,.12,.10),wood=(.25,.17,.11),moss=(.13,.24,.04))
def show(items,path,eye,look,lens=40,res=(1400,800),samples=24,light=3.):
    bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; mats={}
    def mat(n):
        if n in mats: return mats[n]
        b=n.split('#')[0]; m=bpy.data.materials.new(n); m.use_nodes=True; N=m.node_tree; s=N.nodes['Principled BSDF']; a=N.nodes.new('ShaderNodeVertexColor'); a.layer_name='c'; sp=N.nodes.new('ShaderNodeSeparateColor'); N.links.new(a.outputs[0],sp.inputs[0]); x=N.nodes.new('ShaderNodeMix'); x.data_type='RGBA'; x.blend_type='MULTIPLY'; x.inputs[0].default_value=1; x.inputs[6].default_value=(*TINT.get(b,(.4,.4,.4)),1); r=N.nodes.new('ShaderNodeMath'); r.operation='MULTIPLY_ADD'; r.inputs[1].default_value=1.3; r.inputs[2].default_value=.35; N.links.new(sp.outputs[2],r.inputs[0]); q=N.nodes.new('ShaderNodeMath'); q.operation='MULTIPLY'; N.links.new(r.outputs[0],q.inputs[0]); N.links.new(sp.outputs[1],q.inputs[1]); N.links.new(q.outputs[0],x.inputs[7]); N.links.new(x.outputs[2],s.inputs['Base Color']); s.inputs['Roughness'].default_value=.7
        if b in('glow','warm'): s.inputs['Emission Color'].default_value=(*TINT.get(b,(1,.6,.2)),1); s.inputs['Emission Strength'].default_value=2
        mats[n]=m; return m
    for me,at in items:
        for k,(p,n,uv,c,e,t) in me.flat().items():
            b=bpy.data.meshes.new(k); b.from_pydata(p.tolist(),[],t.tolist()); a=b.color_attributes.new('c','FLOAT_COLOR','POINT'); a.data.foreach_set('color',c.astype(np.float32).ravel()); b.normals_split_custom_set_from_vertices(n.tolist()); b.materials.append(mat(k)); o=bpy.data.objects.new(k,b); o.location=at; sc.collection.objects.link(o)
    cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); cam.data.lens=lens; sc.collection.objects.link(cam); sc.camera=cam; from mathutils import Vector; cam.location=eye; cam.rotation_euler=(Vector(look)-Vector(eye)).to_track_quat('-Z','Y').to_euler(); cam.data.clip_end=500
    su=bpy.data.objects.new('s',bpy.data.lights.new('s','SUN')); su.data.energy=light; su.data.angle=.1; su.rotation_euler=(.7,.3,.6); sc.collection.objects.link(su); w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.35,.45,.55,1); w.node_tree.nodes['Background'].inputs[1].default_value=.7
    sc.render.engine='CYCLES'; sc.cycles.samples=samples; sc.cycles.use_denoising=True; sc.render.resolution_x,sc.render.resolution_y=res; sc.view_settings.view_transform='AgX'; sc.render.image_settings.file_format='JPEG'; sc.render.filepath=path; bpy.ops.render.render(write_still=True)
