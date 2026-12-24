import bpy,math,random,re,os,sys
from mathutils import Vector as V, Matrix as M, noise
A=sys.argv[sys.argv.index('--')+1:]; CORNER,SCRIPTS=A[0],A[1]
sys.argv=['x','--',SCRIPTS,CORNER+'/Models','x']
src=open(SCRIPTS+'/sets.py',encoding='utf-8').read(); exec(compile(src[:src.index("bpy.ops.wm.read_factory_settings(use_empty=True); os.makedirs(out")],'sets','exec'),globals())
TINT=dict(pale=(1.12,1.12,1.2),ochre=(1.25,1.1,.85),warm=(1,.94,.84),stone=(.80,.76,.70),kerb=(.60,.59,.57),brown=(.62,.48,.42),green=(.38,.50,.40),blue=(.42,.54,.66),dark=(.42,.36,.33),grey=(.62,.62,.60),sand=(1.25,1.02,.66),rust=(1,.52,.34),crate=(.95,.86,.72),shirt=(.62,.62,.66),white=(1,1,1))
PLAIN=dict(glass=(.03,.04,.05,.08,0),iron=(.03,.031,.034,.5,.6),iron_cover=(.13,.125,.12,.6,.8),zinc=(.36,.37,.37,.5,.7),frame=(.62,.59,.52,.6,0),paint_line=(.52,.42,.16,.7,0),paint_white=(.55,.54,.5,.7,0),tomato=(.6,.03,.012,.25,0),calyx=(.1,.17,.03,.7,0),UCB_GLASS_CLEAN=(.05,.06,.06,.05,0),street_lamp_01_bulb=(1,.9,.7,.5,0),street_lamp_01_glass=(.9,.85,.7,.3,0))
FOG=dict(colour=(.6,.7,.8),k=0.,power=1.,low=None,near=0.)
HOOK=[None]
def node(t,k,**kw):
    n=t.nodes.new('ShaderNode'+k)
    for a,b in kw.items(): setattr(n,a,b)
    return n
def math_(t,op,a,b=None):
    n=node(t,'Math',operation=op)
    for i,x in enumerate((a,b)):
        if x is None: continue
        if isinstance(x,(int,float)): n.inputs[i].default_value=x
        else: t.links.new(x,n.inputs[i])
    return n.outputs[0]
def fog(t,shader):
    """Air between the eye and the thing, thicker below FOG['low']."""
    if not FOG['k']: return shader
    cam=node(t,'CameraData'); d=math_(t,'MAXIMUM',math_(t,'SUBTRACT',cam.outputs['View Distance'],FOG['near']),0.); d=math_(t,'MULTIPLY',d,FOG['k'])
    if FOG['low']:
        z0,z1,more=FOG['low']; g=node(t,'NewGeometry'); s=node(t,'SeparateXYZ'); t.links.new(g.outputs['Position'],s.inputs[0]); r=node(t,'MapRange'); t.links.new(s.outputs[2],r.inputs[0]); r.inputs[1].default_value=z0; r.inputs[2].default_value=z1; r.inputs[3].default_value=more; r.inputs[4].default_value=1.; d=math_(t,'MULTIPLY',d,r.outputs[0])
    f=math_(t,'SUBTRACT',1.,math_(t,'EXPONENT',math_(t,'MULTIPLY',math_(t,'POWER',d,FOG['power']),-1.)))
    lp=node(t,'LightPath'); f=math_(t,'MULTIPLY',f,lp.outputs['Is Camera Ray'])
    e=node(t,'Emission'); e.inputs[0].default_value=(*FOG['colour'],1); mix=node(t,'MixShader'); t.links.new(f,mix.inputs[0]); t.links.new(shader,mix.inputs[1]); t.links.new(e.outputs[0],mix.inputs[2]); return mix.outputs[0]
def image(p,data=False):
    im=bpy.data.images.load(p,check_existing=True)
    if data: im.colorspace_settings.name='Non-Color'
    return im
def dress(m):
    name=re.sub(r'\.\d+$','',m.name); parts=name.split('#'); st=parts[0]; tint=TINT.get(parts[1] if len(parts)>1 else '',(1,1,1))
    m.use_nodes=True; t=m.node_tree; t.nodes.clear(); o=node(t,'OutputMaterial'); b=node(t,'BsdfPrincipled'); sh=b.outputs[0]
    done=HOOK[0] and HOOK[0](m,t,b,st,parts[1] if len(parts)>1 else '')
    if done is None or done is False:
        T=CORNER+'/Textures/'+st
        if st in PLAIN:
            r,g,bl,ro,me=PLAIN[st]; b.inputs['Base Color'].default_value=(r,g,bl,1); b.inputs['Roughness'].default_value=ro; b.inputs['Metallic'].default_value=me
            if st in('UCB_GLASS_CLEAN','street_lamp_01_glass'): b.inputs['Alpha'].default_value=.18; m.surface_render_method='BLENDED'
        elif st=='body': textured(t,b,CORNER+'/Textures/green_metal_rust',(.72,.84,.68),.6)
        elif any(os.path.exists(T+'_diff'+e) for e in('.jpg','.png')): textured(t,b,T,tint,1.,cut='leaves' in st or st in('grass_medium_01','shrub_sorrel_01'))
        else: b.inputs['Base Color'].default_value=(.4,.38,.35,1); b.inputs['Roughness'].default_value=.8
    elif done is not True: sh=done
    cut=b.inputs['Alpha'].links and FOG['k'] and b.inputs['Alpha'].links[0]
    if cut: # holes are cut after the air, or they would fill with fog
        a=cut.from_socket; t.links.remove(cut); mx=node(t,'MixShader'); t.links.new(a,mx.inputs[0]); t.links.new(node(t,'BsdfTransparent').outputs[0],mx.inputs[1]); t.links.new(fog(t,sh),mx.inputs[2]); t.links.new(mx.outputs[0],o.inputs[0])
    else: t.links.new(fog(t,sh),o.inputs[0])
def textured(t,b,path,tint=(1,1,1),bump=1.,scale=1.,cut=False,sat=1.,rough=0.):
    ext='.jpg' if os.path.exists(path+'_diff.jpg') else '.png'
    uv=node(t,'TexCoord'); mp=node(t,'Mapping'); mp.inputs['Scale'].default_value=(scale,)*3; t.links.new(uv.outputs['UV'],mp.inputs[0])
    d=node(t,'TexImage',image=image(path+'_diff'+ext)); t.links.new(mp.outputs[0],d.inputs[0]); hs=node(t,'HueSaturation'); hs.inputs['Saturation'].default_value=sat; t.links.new(d.outputs[0],hs.inputs['Color'])
    mix=node(t,'Mix',data_type='RGBA',blend_type='MULTIPLY'); mix.inputs[0].default_value=1; mix.clamp_result=False; t.links.new(hs.outputs[0],mix.inputs[6]); mix.inputs[7].default_value=(*tint,1); t.links.new(mix.outputs[2],b.inputs['Base Color'])
    if cut: t.links.new(d.outputs[1],b.inputs['Alpha'])
    if os.path.exists(path+'_normal.jpg'):
        n=node(t,'TexImage',image=image(path+'_normal.jpg',True)); t.links.new(mp.outputs[0],n.inputs[0]); nm=node(t,'NormalMap'); nm.inputs[0].default_value=bump; t.links.new(n.outputs[0],nm.inputs[1]); t.links.new(nm.outputs[0],b.inputs['Normal'])
    if os.path.exists(path+'_mask.png'):
        k=node(t,'TexImage',image=image(path+'_mask.png',True)); t.links.new(mp.outputs[0],k.inputs[0]); t.links.new(math_(t,'MAXIMUM',math_(t,'SUBTRACT',math_(t,'SUBTRACT',1.,k.outputs[1]),rough),.03),b.inputs['Roughness'])
    else: b.inputs['Roughness'].default_value=.7
    return mix
PROTO={}
def load(name,skip=()):
    if name not in PROTO:
        old=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{CORNER}/Models/{name}.fbx'); new=[o for o in bpy.data.objects if o not in old]
        PROTO[name]=[(o.data,o.matrix_world.copy(),o.name) for o in new if o.type=='MESH']
        for o in new: bpy.data.objects.remove(o)
    return [p for p in PROTO[name] if not any(p[2].startswith(s) for s in skip)]
def put(name,at,turn=0,size=1.,skip=(),stretch=(1,1,1),tilt=0.):
    r=[]
    for me,mx,n in (load(name,skip) if isinstance(name,str) else name):
        o=bpy.data.objects.new(n,me); bpy.context.collection.objects.link(o); s=size if not isinstance(size,(int,float)) else (size,)*3
        o.matrix_world=M.Translation(V(at))@M.Rotation(math.radians(turn),4,'Z')@M.Rotation(math.radians(tilt),4,'X')@M.Diagonal((s[0]*stretch[0],s[1]*stretch[1],s[2]*stretch[2],1))@mx; r.append(o)
    return r
def proto(fn,name):
    s=Set(); fn(s); o=s.build(name); r=[(o.data,M.Identity(4),name)]; bpy.data.objects.remove(o); return r
def light(kind,at,colour,power,size=.1,to=None,angle=60,shadow=True):
    l=bpy.data.lights.new('l',kind); l.color=colour; l.energy=power; l.use_shadow=shadow
    if kind=='SUN': l.angle=size
    elif kind=='AREA': l.size=size
    else: l.shadow_soft_size=size
    if kind=='SPOT': l.spot_size=math.radians(angle); l.spot_blend=.5
    o=bpy.data.objects.new('l',l); o.location=at; bpy.context.collection.objects.link(o)
    if to is not None: o.rotation_euler=(V(to)-V(at)).to_track_quat('-Z','Y').to_euler()
    return o
def sky(file=None,strength=1.,turn=0.,top=None,low=None):
    w=bpy.data.worlds.new('w'); bpy.context.scene.world=w; w.use_nodes=True; t=w.node_tree; bg=t.nodes['Background']; tc=node(t,'TexCoord')
    if file:
        mp=node(t,'Mapping'); mp.inputs['Rotation'].default_value=(0,0,math.radians(turn)); t.links.new(tc.outputs['Generated'],mp.inputs[0]); e=node(t,'TexEnvironment',image=bpy.data.images.load(f'{CORNER}/Sky/{file}.hdr')); t.links.new(mp.outputs[0],e.inputs[0]); t.links.new(e.outputs[0],bg.inputs[0])
    else:
        s=node(t,'SeparateXYZ'); t.links.new(tc.outputs['Generated'],s.inputs[0]); r=node(t,'ValToRGB'); r.color_ramp.elements[0].color=(*low,1); r.color_ramp.elements[1].color=(*top,1); r.color_ramp.elements[1].position=.55; t.links.new(s.outputs[2],r.inputs[0]); t.links.new(r.outputs[0],bg.inputs[0])
    bg.inputs[1].default_value=strength
def glow(name,colour,power):
    m=bpy.data.materials.new(name); m.use_nodes=True; t=m.node_tree; t.nodes.clear(); o=node(t,'OutputMaterial'); e=node(t,'Emission'); e.inputs[0].default_value=(*colour,1); e.inputs[1].default_value=power; t.links.new(e.outputs[0],o.inputs[0]); KEEP.add(name); return m
KEEP=set()
def fresh(): bpy.ops.wm.read_factory_settings(use_empty=True); PROTO.clear(); KEEP.clear(); HOOK[0]=None; FOG.update(k=0.,power=1.,low=None,near=0.)
def shoot(path,eye,at,fov,exposure=0.,look='AgX - Medium High Contrast',focus=None,fstop=2.8,samples=48,roll=0,size=(1536,864)):
    s=bpy.context.scene
    for m in bpy.data.materials:
        if m.name not in KEEP: dress(m)
    c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); s.collection.objects.link(c); s.camera=c; c.data.sensor_fit='VERTICAL'; c.data.angle=math.radians(fov); c.data.clip_start=.03; c.data.clip_end=3000; c.location=eye
    c.matrix_world=M.Translation(V(eye))@((V(at)-V(eye)).to_track_quat('-Z','Y').to_matrix().to_4x4())@M.Rotation(math.radians(roll),4,'Z')
    if focus: c.data.dof.use_dof=True; c.data.dof.focus_distance=focus; c.data.dof.aperture_fstop=fstop
    r=s.render; r.engine='BLENDER_EEVEE'; r.resolution_x,r.resolution_y=size; e=s.eevee; e.taa_render_samples=samples; e.use_raytracing=True; e.use_shadows=True; e.shadow_pool_size='1024'
    s.view_settings.view_transform='AgX'; s.view_settings.look=look; s.view_settings.exposure=exposure; r.image_settings.file_format='JPEG'; r.image_settings.quality=93; r.filepath=path; bpy.ops.render.render(write_still=True); print('SHOT',path)
STYLES=[('rough_plaster_broken','wood_shutter#brown'),('yellow_plaster#pale','wood_shutter#green'),('red_plaster_weathered#ochre','wood_shutter#blue'),('worn_mossy_plasterwall#warm','wood_shutter#green')]
def homes(roofless=False):
    """Eight small houses, footprint centred on x with the front on y=0."""
    r=[]; k=[(6,6.6,2,2,('door','window'),{(0,1)}),(5,9.6,3,2,('window','door'),{(1,1),(0,2)}),(7.5,7.4,2,3,('door','window','window'),{(1,1)}),(4.4,6.9,2,1,('door',),set()),(6.5,10,3,2,('gate','door'),{(1,2)}),(8,4.2,1,3,('window','door','window'),set()),(5.4,7.6,2,2,('door','window'),set()),(5,4.3,1,2,('door','window'),set())]
    for i,(w,H,f,b,shop,bal) in enumerate(k):
        a,sh=STYLES[i%4]; r.append(proto(lambda s:house(s,-w/2,w/2,H,5.5,a,'painted_plaster_wall#stone',sh,f,b,shop,i*5+3,not roofless,bal),f'home{i}'))
    return r
def bridge(t,a,b,sag,w=1.6,wood='wood_shutter#dark'):
    a=V(a);b=V(b); d=b-a; n=int(d.length/.42); side=V((-d.y,d.x,0)).normalized()*w/2; P=lambda q:a+d*q-V((0,0,sag*4*q*(1-q)))
    for i in range(n):
        p,q=P(i/n),P((i+.8)/n); t.face([p-side,p+side,q+side,q-side],wood); t.face([q-side,q+side,p+side,p-side],wood)
    for sg in(-1,1):
        for h in(.02,1.05): t.tube([P(i/40)+side*sg+V((0,0,h)) for i in range(41)],.035,'rough_linen#sand',5)
        for i in range(0,n,4): t.tube([P(i/n)+side*sg,P(i/n)+side*sg+V((0,0,1.05))],.018,'rough_linen#sand',4)
def tube(s,pts,r,mat,n=8,uvl=1.):
    """Like Set.tube, but the ring is carried along the curve, so bends never pinch."""
    pts=[V(p) for p in pts]; R=[]; a=None
    for i,p in enumerate(pts):
        d=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized(); a=(d.orthogonal() if a is None else a-d*a.dot(d)).normalized(); b=d.cross(a); rr=r[i] if isinstance(r,(list,tuple)) else r
        R.append([p+(a*math.cos(t)+b*math.sin(t))*rr for t in[2*math.pi*k/n for k in range(n)]])
    for i in range(len(R)-1):
        for k in range(n): s.face([R[i][k],R[i][(k+1)%n],R[i+1][(k+1)%n],R[i+1][k]],mat,[(k/n,i*uvl),((k+1)/n,i*uvl),((k+1)/n,(i+1)*uvl),(k/n,(i+1)*uvl)],True)
Set.tube=tube
def bend(p,n=6):
    """Rounds a few control points into a smooth curve."""
    p=[V(q) for q in p]; p=[p[0]*2-p[1]]+p+[p[-1]*2-p[-2]]; o=[]
    for i in range(1,len(p)-2):
        for k in range(n):
            t=k/n; o.append(.5*((2*p[i])+(p[i+1]-p[i-1])*t+(2*p[i-1]-5*p[i]+4*p[i+1]-p[i+2])*t*t+(3*p[i]-p[i-1]-3*p[i+1]+p[i+2])*t**3))
    return o+[p[-2]]
def lathe(s,pr,mat,n=40,at=(0,0,0),sq=(1,1)):
    """Turns a profile of (radius, height) around z, from the bottom up."""
    at=V(at); L=[0]
    for a,b in zip(pr,pr[1:]): L.append(L[-1]+math.hypot(b[0]-a[0],b[1]-a[1]))
    for j in range(len(pr)-1):
        for i in range(n):
            q=[(i/n,j),((i+1)/n,j),((i+1)/n,j+1),(i/n,j+1)]; s.face([at+V((math.cos(u*6.28319)*pr[k][0]*sq[0],math.sin(u*6.28319)*pr[k][0]*sq[1],pr[k][1])) for u,k in q],mat,[(u*6.28*pr[0][0]/2 if pr[0][0]>.1 else u*3,L[k]/2) for u,k in q],True)
def ring(s,c,ax,R,r,mat,n=36,m=10):
    c=V(c); ax=V(ax).normalized(); a=ax.orthogonal().normalized(); b=ax.cross(a); s.grid(lambda u,v:c+(a*math.cos(u*6.28319)+b*math.sin(u*6.28319))*(R+r*math.cos(v*6.28319))+ax*r*math.sin(v*6.28319),n,m,mat)
def disc(s,c,ax,R,mat,bulge=.0,n=32):
    c=V(c); ax=V(ax).normalized(); a=ax.orthogonal().normalized(); b=ax.cross(a); s.grid(lambda u,v:c+(a*math.cos(u*6.28319)+b*math.sin(u*6.28319))*R*v+ax*bulge*(1-v*v),n,6,mat)
def pod(s,c,size,mat,e=.42,n=36):
    """A box with very round edges."""
    c=V(c); w=lambda x:math.copysign(abs(x)**e,x); s.grid(lambda u,v:c+V((w(math.cos(v*math.pi-math.pi/2))*w(math.cos(u*6.28319))*size[0]/2,w(math.cos(v*math.pi-math.pi/2))*w(math.sin(u*6.28319))*size[1]/2,w(math.sin(v*math.pi-math.pi/2))*size[2]/2)),n,n//2,mat)
