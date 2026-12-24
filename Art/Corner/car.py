import bpy,sys,os,math,mathutils
src,out,shots=sys.argv[sys.argv.index('--')+1:][:3]
os.makedirs(out+'/Textures',exist_ok=True); os.makedirs(out+'/Models',exist_ok=True); os.makedirs(shots,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=src)
V=mathutils.Vector; M=mathutils.Matrix
meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
for m in bpy.data.materials:
    if not m.use_nodes: continue
    b=next((n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None)
    def tex(s):
        q=[l.from_node for l in s.links]; 
        while q:
            n=q.pop()
            if n.type=='TEX_IMAGE': return n.image.name
            q+=[l.from_node for i in n.inputs for l in i.links]
    if b: print('MAT',m.name,{k:(tex(b.inputs[k]) or [round(x,2) for x in b.inputs[k].default_value] if k=='Base Color' else tex(b.inputs[k]) or (None if k=='Normal' else round(b.inputs[k].default_value,2))) for k in('Base Color','Metallic','Roughness','Normal','Alpha')})
for im in bpy.data.images:
    if im.size[0]: im.filepath_raw=f'{shots}/{im.name}.png'; im.file_format='PNG'; im.save()
for o in meshes:
    mw=o.matrix_world.copy(); o.parent=None; o.matrix_world=mw
bpy.context.view_layer.update()
drop=('rollcage','Bullbar','Engine','Hood_inner')
for o in list(meshes):
    if o.name.startswith(drop): meshes.remove(o); bpy.data.objects.remove(o)
def box(os):
    p=[o.matrix_world@V(c) for o in os for c in o.bound_box]
    return V([min(q[k] for q in p) for k in range(3)]),V([max(q[k] for q in p) for k in range(3)])
lo,hi=box(meshes); L=max(hi[0]-lo[0],hi[1]-lo[1]); k=4.75/L
# front was -X; the export wants it at -Y, wheels on the ground
T=M.Rotation(math.radians(90),4,'Z')@M.Scale(k,4)@M.Translation(V((-(lo[0]+hi[0])/2,-(lo[1]+hi[1])/2,-lo[2])))
for o in meshes: o.data=o.data.copy(); o.data.transform(T@o.matrix_world); o.matrix_world=M.Identity(4)
def group(name,pred):
    g=[o for o in meshes if o.name in names and pred(o.name)]
    if not g: print('EMPTY',name); return
    for o in g: names.discard(o.name); meshes.remove(o)
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in g]; bpy.context.view_layer.objects.active=g[0]
    if len(g)>1: bpy.ops.object.join()
    o=bpy.context.view_layer.objects.active; o.name=name; o.data.name=name
    if name.startswith(('Wheel','Steering')):
        a,b=box([o]); c=(a+b)/2; o.data.transform(M.Translation(-c)); o.location=c
    keep.append(o); o.data.calc_loop_triangles(); a,b=box([o]); print('PART',name,len(o.data.loop_triangles),[round(x,2) for x in a],[round(x,2) for x in b])
names={o.name for o in meshes}; keep=[]
for w in('FL','FR','RL','RR'): group('Wheel '+w,lambda n:n.startswith('Wheel_'+w))
group('Steering wheel',lambda n:n.startswith('Steering')); group('Glass',lambda n:'GLASS' in n)
group('Cabin',lambda n:'INTERIOR' in n); group('Lights',lambda n:'_lights_' in n); group('Paint',lambda n:n.endswith('_body_0')); group('Plates',lambda n:'Numberplate' in n); group('Trim',lambda n:True)
# cube uv
pa=bpy.data.objects['Paint'].data; ul=pa.uv_layers[0].data
for f in pa.polygons:
    a=[abs(x) for x in f.normal]
    for li in f.loop_indices:
        q=pa.vertices[pa.loops[li].vertex_index].co; ul[li].uv=((q.x,q.y) if a[2]>=max(a[0],a[1]) else (q.y,q.z) if a[0]>a[1] else (q.x,q.z))
        ul[li].uv=(ul[li].uv[0]/1.7+.13,ul[li].uv[1]/1.7+.31)
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in keep]
bpy.ops.export_scene.fbx(filepath=out+'/Models/pickup.fbx',use_selection=True,object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,mesh_smooth_type='OFF',path_mode='STRIP')
s=bpy.context.scene; s.render.engine='BLENDER_EEVEE'; s.render.resolution_x=960; s.render.resolution_y=540
w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.7,.75,.8,1); w.node_tree.nodes['Background'].inputs[1].default_value=2.5
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); s.collection.objects.link(c); s.camera=c; c.data.sensor_fit='VERTICAL'; c.data.angle=math.radians(58); c.data.clip_start=.05
sw=bpy.data.objects['Steering wheel'].location; print('WHEEL AT',[round(x,2) for x in sw])
c.location=V((sw[0],sw[1]+.55,sw[2]+.33)); c.rotation_euler=(math.radians(84),0,math.radians(180)); s.render.filepath=shots+'/seat.png'; bpy.ops.render.render(write_still=True)
