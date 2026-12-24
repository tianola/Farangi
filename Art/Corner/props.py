import bpy,sys,os
src,dst=sys.argv[sys.argv.index('--')+1:]
os.makedirs(dst,exist_ok=True)
def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def tris(o): o.data.calc_loop_triangles(); return len(o.data.loop_triangles)
def export(path):
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=path,use_selection=True,object_types={'MESH','EMPTY'},apply_scale_options='FBX_SCALE_ALL',
        bake_space_transform=True,mesh_smooth_type='FACE',use_mesh_modifiers=True,add_leaf_bones=False,path_mode='STRIP')
limit={'island_tree_02':42000,'potted_plant_02':14000,'street_lamp_01':12000}
for name in sorted(os.listdir(src)):
    clear()
    bpy.ops.import_scene.gltf(filepath=f'{src}/{name}/{name}_2k.gltf')
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
    total=sum(map(tris,meshes)); print('IN',name,total)
    if name=='grass_medium_01':
        for i,o in enumerate(sorted(meshes,key=lambda o:o.name)): o.location=(0,0,0)
    if name=='island_tree_02':
        # Whole leaves are kept and enlarged; thinning the triangles themselves would tear them.
        import bmesh,random
        random.seed(4)
        o=meshes[0]; bpy.context.view_layer.objects.active=o; o.select_set(True)
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.separate(type='MATERIAL'); bpy.ops.object.mode_set(mode='OBJECT')
        for p in [x for x in bpy.context.scene.objects if x.type=='MESH']:
            m=p.data.materials[0].name; n=tris(p); print('  part',m,n)
            if m.endswith('leaves'):
                bm=bmesh.new(); bm.from_mesh(p.data); seen=set(); drop=[]; isl=0; kept=0
                for v in bm.verts:
                    if v in seen: continue
                    isl+=1; stack=[v]; seen.add(v); part=[]
                    while stack:
                        a=stack.pop(); part.append(a)
                        for e in a.link_edges:
                            b=e.other_vert(a)
                            if b not in seen: seen.add(b); stack.append(b)
                    if random.random()>.13: drop+=part
                    else:
                        kept+=1
                        c=sum((x.co for x in part),part[0].co*0)/len(part)
                        for x in part: x.co=c+(x.co-c)*2.3
                bmesh.ops.delete(bm,geom=drop,context='VERTS'); bm.to_mesh(p.data); bm.free(); print('  islands',isl,'kept',kept,'tris',tris(p)); n=tris(p); goal=60000
            else: goal=9000 if m.endswith('branches') else 7000
            if n>goal:
                d=p.modifiers.new('d','DECIMATE'); d.ratio=goal/n
    elif name in limit and total>limit[name]:
        for o in meshes:
            if tris(o)>600: d=o.modifiers.new('d','DECIMATE'); d.ratio=limit[name]/total
    export(f'{dst}/{name}.fbx')
    dg=bpy.context.evaluated_depsgraph_get(); n=0; lo=[9e9]*3; hi=[-9e9]*3
    for o in bpy.context.scene.objects:
        if o.type!='MESH': continue
        e=o.evaluated_get(dg); me=e.to_mesh(); me.calc_loop_triangles(); n+=len(me.loop_triangles)
        for v in me.vertices:
            w=o.matrix_world@v.co
            for k in range(3): lo[k]=min(lo[k],w[k]); hi[k]=max(hi[k],w[k])
        e.to_mesh_clear()
    print('OUT',name,n,'size',[round(h-l,2) for l,h in zip(lo,hi)],'low',[round(l,2) for l in lo],os.path.getsize(f'{dst}/{name}.fbx')//1024,'KB')
