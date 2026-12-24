# Turns the downloaded Poly Haven models into FBX files with real sizes, and lists the parts of every set.
import bpy,sys,os
src,dst=sys.argv[sys.argv.index('--')+1:][:2]; only=sys.argv[sys.argv.index('--')+3:]
os.makedirs(dst,exist_ok=True)
MOST=dict(mountainside=30000,rock_face_01=26000,rock_face_02=26000,namaqualand_cliff_02=30000,weed_plant_02=9000,nettle_plant=16000,fern_02=16000,periwinkle_plant=9000,potted_plant_01=14000,vintage_radio_transceiver=22000,wicker_basket_01=14000,wicker_basket_02=14000,modular_electric_cables=60000,modular_industrial_pipes_01=30000,Rockingchair_01=9000,chess_set=20000,bark_debris_01=5000)
def tris(o): o.data.calc_loop_triangles(); return len(o.data.loop_triangles)
for name in only or sorted(os.listdir(src)):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=f'{src}/{name}/{name}.gltf')
    parts=[o for o in bpy.context.scene.objects if o.type=='MESH']; total=sum(map(tris,parts)); most=MOST.get(name,9000 if len(parts)<4 else 24000)
    if total>most:
        for o in parts:
            if tris(o)>300: m=o.modifiers.new('d','DECIMATE'); m.ratio=max(.02,most/total); m.use_collapse_triangulate=True
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=f'{dst}/{name}.fbx',use_selection=True,object_types={'MESH','EMPTY'},apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,mesh_smooth_type='FACE',use_mesh_modifiers=True,add_leaf_bones=False,path_mode='STRIP')
    g=bpy.context.evaluated_depsgraph_get(); n=0; L=[]
    for o in parts:
        e=o.evaluated_get(g); c=[o.matrix_world@v.co for v in e.data.vertices]; lo=[min(p[k] for p in c) for k in range(3)]; hi=[max(p[k] for p in c) for k in range(3)]; n+=len(e.data.polygons)
        L.append((o.name,[round(h-l,2) for l,h in zip(lo,hi)],[round((l+h)/2,2) for l,h in zip(lo,hi)],round(lo[2],2),sorted({m.name for m in o.data.materials if m})))
    print('SET',name,total,'->',n)
    for x in L: print('   ',*x)
