# The people of the hanging town and the player's own hand, from the MakeHuman base body (CC0): posed, dressed in its clothing shells.
# blender -b --factory-startup -P Art/Ledge/people.py -- <Art/Corner> <out> <makehuman folder> [picture]
import sys,os; ARG=sys.argv[sys.argv.index('--')+1:]; CORNERPY,OUTDIR,MH=ARG[:3]
src=open(CORNERPY+'/sets.py',encoding='utf-8').read(); exec(src[:src.index('bpy.ops.wm.read_factory_settings(use_empty=True)')]); bpy.ops.wm.read_factory_settings(use_empty=True); os.makedirs(out,exist_ok=True)
P=[];UV=[];F={};g=None
for l in open(MH+'/base.obj'):
    t=l.split()
    if not t: continue
    if t[0]=='v': P.append([float(x)*.1 for x in t[1:4]])
    elif t[0]=='vt': UV.append([float(x) for x in t[1:3]])
    elif t[0]=='g': g=t[1]
    elif t[0]=='f': q=[x.split('/') for x in t[1:]]; F.setdefault(g,[]).append(([int(x[0])-1 for x in q],[int(x[1])-1 for x in q]))
P=np.array(P); SK=json.load(open(MH+'/default.mhskel')); WT=json.load(open(MH+'/default_weights.mhw'))['weights']; J={k:P[i].mean(0) for k,i in SK['joints'].items()}; B=SK['bones']; NB=list(B); BI={b:i for i,b in enumerate(NB)}
W=np.zeros((len(P),len(NB)))
for b,l in WT.items():
    for v,x in l:
        if v<len(P): W[v,BI[b]]=x
W/=np.maximum(W.sum(1,keepdims=True),1e-6); H=lambda b:J[B[b]['head']]; T_=lambda b:J[B[b]['tail']]
def up(b):
    r=[]
    while b: r.append(b); b=B[b]['parent']
    return r
def turn(a,b): return np.array(V(a).rotation_difference(V(b)).to_matrix())
def rx(d): return np.array(M.Rotation(math.radians(d),3,'X'))
def ry(d): return np.array(M.Rotation(math.radians(d),3,'Y'))
SIDE={s:(1 if H('upperarm01.'+s)[0]>0 else -1) for s in 'LR'}
def pose(lean=0,twist=0,head=(0,0),arms=None,legs=None,hip=(0,0,0),curl=25):
    """Directions are (outwards, up, forwards) for upper arm, forearm, thigh and shin."""
    G={}; pivot=H('spine05'); base=np.eye(3); mv=np.array(hip,float); torso=ry(twist)@rx(lean); tt=lambda A,p,q:(A,q-A@p)
    root=(base,mv); chest=tt(torso,pivot,pivot+mv); nk=H('neck01'); hd=tt(torso@ry(head[1])@rx(head[0]),nk,chest[0]@nk+chest[1]); half=tt(ry(twist*.4)@rx(lean*.4),pivot,pivot+mv)
    at=lambda g,p:g[0]@p+g[1]
    limb={}
    for s in 'LR':
        k=SIDE[s]; d=lambda v:np.array([v[0]*k,v[1],v[2]])/np.linalg.norm(v)
        a,b=(arms or {}).get(s,((.25,-1,.02),(.1,-1,.22))); sh,el,wr=H('upperarm01.'+s),H('lowerarm01.'+s),H('wrist.'+s); A=turn(el-sh,d(a)); gA=tt(A,sh,at(chest,sh)); Bm=turn(wr-el,d(b)); gB=tt(Bm,el,at(gA,el)); limb['upperarm','%s'%s]=gA; limb['lowerarm',s]=gB; limb['wrist',s]=gB
        a,b=(legs or {}).get(s,((.07,-1,.0),(.03,-1,-.03))); hp,kn,an=H('upperleg01.'+s),H('lowerleg01.'+s),H('foot.'+s); A=turn(kn-hp,d(a)); gA=tt(A,hp,at(root,hp)); Bm=turn(an-kn,d(b)); gB=tt(Bm,kn,at(gA,kn)); limb['upperleg',s]=gA; limb['lowerleg',s]=gB; tilt=math.degrees(math.atan2(-b[2],-b[1])) if b[1]<0 else 0; limb['foot',s]=tt(rx(max(0,tilt)*.55),an,at(gB,an))
    for b in NB:
        chain=up(b); g=root
        for c in chain:
            s=c[-1]; n=c.split('.')[0]
            if n.startswith(('finger','metacarpal')) and n.startswith('finger') and '1-' not in n: continue
            hit=next((limb[k,s] for k in('upperarm','lowerarm','wrist','upperleg','lowerleg','foot') if n.startswith(k) and (k,s) in limb),None)
            if hit is not None: g=hit; break
            if n in('neck01','neck02','neck03','head'): g=hd; break
            if n in('spine05',): g=half; break
            if n.startswith(('spine','clavicle','shoulder','breast')): g=chest; break
        G[b]=g
    Q=np.zeros_like(P)
    for b in NB:
        w=W[:,BI[b]:BI[b]+1]
        if w.any(): A,t=G[b]; Q+=w*(P@A.T+t)
    return Q
def person(name,Q,coat='cloth#dark',legs='cloth#grey',skirt=None,hat=None,hair='hair',thick=1.,item=None,seed=0):
    """Q: posed points. Clothing is the base mesh's own shell pushed out and creased."""
    s=Set(); w=lambda p:V((p[0],-p[2],p[1])); n=np.zeros_like(Q)
    for grp in('helper-tights','helper-skirt','helper-hair','body'):
        for a,_ in F[grp]:
            c=np.cross(Q[a[1]]-Q[a[0]],Q[a[2]]-Q[a[0]]); 
            for i in a: n[i]+=c
    n/=np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-9); hipz=H('upperleg01.L')[1]; wristx=abs(H('wrist.L')[0]); ank=H('foot.L')[1]
    def shell(grp,mat,keep,off,fold=.012,f=9.):
        o=np.zeros(len(Q)); ids={i for a,_ in F[grp] for i in a}
        for i in ids: o[i]=off(P[i])+fold*(noise.noise(V(P[i])*f+V((seed,0,0)))+.6*noise.noise(V(P[i])*f*2.7))
        for a,u in F[grp]:
            if keep(P[a].mean(0)): s.face([w(Q[i]+n[i]*o[i]) for i in a],mat,[(UV[j][0]*3,UV[j][1]*3) for j in u],True)
    neck=H('neck01')[1]
    shell('helper-tights',legs,lambda p:p[1]<hipz+.10 and p[1]>ank+.0 and abs(p[0])<.32,lambda p:(.016+.022*max(0,1-(p[1]-ank)/.42))*thick)
    shell('helper-tights',coat,lambda p:p[1]>hipz+.02 and p[1]<neck+.02 and abs(p[0])<wristx-.015,lambda p:(.020+(.008 if abs(p[0])>.2 else .006))*thick,.011)
    if skirt: top,cut,mat=skirt; shell('helper-skirt',mat,lambda p:cut<p[1]<top,lambda p:.030*thick+.02*max(0,(hipz-p[1])),.018,7.)
    shell('helper-tights','leather',lambda p:p[1]<=ank+.035,lambda p:.012,.0)
    for a,u in F['body']:
        c=P[a].mean(0)
        if c[1]>neck-.045 and abs(c[0])<.2 or abs(c[0])>wristx-.05: s.face([w(Q[i]) for i in a],'skin',[tuple(UV[j]) for j in u],True)
    for e in('helper-l-eye','helper-r-eye'):
        for a,u in F[e]: s.face([w(Q[i]) for i in a],'eye',[tuple(UV[j]) for j in u],True)
    if hair: shell('helper-hair',hair,lambda p:p[1]>neck+(.05 if hat else -.02) and (p[2]<H('head')[2]+.045 or p[1]>P[:,1].max()-.05),lambda p:.004,.006,40.)
    if hat:
        top=[i for a,_ in F['body'] for i in a if P[i][1]>P[:,1].max()-.02]; hd=[i for a,_ in F['body'] for i in a if P[i][1]>neck+.10]; c=Q[hd].mean(0); t=Q[top].mean(0); d=(t-c)/np.linalg.norm(t-c); k=s.at; q=V((0,0,1)).rotation_difference(w(d)).to_matrix().to_4x4(); s.at=M.Translation(w(c+d*.055))@q
        if hat=='cap': L=[(.112,.0),(.122,.03),(.118,.06),(.085,.085),(.0,.095)]
        else: L=[(.108,-.02),(.114,.02),(.108,.065),(.075,.098),(.0,.108)]
        for i in range(len(L)-1): s.grid(lambda u,v:((L[i][0]+(L[i+1][0]-L[i][0])*v)*math.cos(u*6.2832)*.90,(L[i][0]+(L[i+1][0]-L[i][0])*v)*math.sin(u*6.2832)*1.12+.004*math.sin(u*31),L[i][1]+(L[i+1][1]-L[i][1])*v),22,2,'cloth#'+('dark' if hat=='cap' else 'rust'))
        if hat=='cap': s.grid(lambda u,v:(-.085+.17*u,-.11-.075*v*math.sin(u*math.pi)**.6,.005-.022*v),10,3,'cloth#dark'); s.grid(lambda u,v:(.085-.17*u,-.11-.075*v*math.sin(u*math.pi)**.6,.003-.022*v),10,3,'cloth#dark')
        s.at=k
    low=min(v.z for v in s.v); s.v=[v-V((0,0,low)) for v in s.v]
    if item: item(s,Q,w,low)
    o=s.build(name); save(name,[o]); return o
def lantern(s,Q,w,low):
    p=w(Q[[i for i in range(len(P)) if W[i,BI['finger3-2.R']]>.5]].mean(0))-V((0,0,low)); 
    s.tube([p+V((math.sin(t)*.05,0,-.055+math.cos(t)*.055)) for t in[-2.4+4.8*i/14 for i in range(15)]],.004,'iron',5); lathe_(s,[(.0,-.10),(.05,-.105),(.052,-.12)],'iron',p); lathe_(s,[(.036,-.12),(.046,-.17),(.036,-.225)],'lamp',p); lathe_(s,[(.052,-.225),(.06,-.24),(.06,-.275),(.0,-.277)],'iron',p)
def lathe_(s,L,mat,p):
    for i in range(len(L)-1): s.grid(lambda u,v:tuple(p+V(((L[i][0]+(L[i+1][0]-L[i][0])*v)*math.cos(-u*6.2832),(L[i][0]+(L[i+1][0]-L[i][0])*v)*math.sin(-u*6.2832),L[i][1]+(L[i+1][1]-L[i][1])*v))),14,1,mat)
rest=((.25,-1,.02),(.1,-1,.22)); stand=dict(L=((.08,-1,.0),(.03,-1,-.03)),R=((.10,-1,.05),(.06,-1,-.02))); Z=H('upperleg01.L')[1]; DONE=[]
def add(*a,**k): DONE.append(person(*a,**k))
hatch=dict(L=((.22,-.80,.60),(-.45,-.18,.90)),R=((.22,-.80,.60),(-.45,-.18,.90)))
add('person_rail',pose(30,0,(-22,0),hatch,stand,(0,0,-.05)),'cloth#dark','cloth#grey',None,'cap',seed=1)
add('person_smoke',pose(24,8,(-14,20),dict(L=hatch['L'],R=((.25,-.75,.6),(-.35,.95,.35))),stand,(0,0,-.04)),'cloth#grey','cloth#dark',None,'beanie',seed=2)
add('person_arms',pose(-3,0,(6,-15),dict(L=((.12,-1,.25),(-.92,.12,.45)),R=((.12,-1,.22),(-.92,.02,.55))),stand),'cloth#rust','cloth#dark',(Z+.16,H('foot.L')[1]+.22,'cloth#dark'),None,thick=1.25,seed=3)
sit=dict(L=((.14,-.16,1),(.02,-1,.10)),R=((.16,-.16,1),(.03,-1,-.05)))
add('person_sit',pose(-8,0,(14,10),dict(L=((.2,-.9,.35),(-.4,-.25,.9)),R=((.2,-.9,.35),(-.4,-.25,.9))),sit,(0,-.46,0)),'cloth#bone','cloth#dark',None,'cap',seed=4)
add('person_low',pose(3,0,(4,0),dict(L=rest,R=((.16,-1,.12),(.05,-1,.32))),stand),'cloth#dark','cloth#dark',(Z+.12,H('foot.L')[1]+.42,'cloth#dark'),'beanie',item=lantern,seed=5)
add('person_high',pose(0,-6,(-6,0),dict(L=rest,R=((.42,.42,.45),(.10,1,.30))),stand),'cloth#dark','cloth#dark',(Z+.12,H('foot.L')[1]+.42,'cloth#dark'),'beanie',item=lantern,seed=5)
for i in range(8):
    a=i/8*2*math.pi; l=lambda ph:((.05,-1,.42*math.sin(ph)),(.02,-1,.42*math.sin(ph)-.12-.55*max(0,math.cos(ph)))); r=lambda ph:((.16,-1,.38*math.sin(ph)),(.04,-1,.38*math.sin(ph)+.30))
    add(f'walk_{i}',pose(5,4*math.sin(a),(2,0),dict(L=r(a+math.pi),R=r(a)),dict(L=l(a),R=l(a+math.pi)),(0,-.02+.018*math.cos(2*a),0)),'cloth#grey','cloth#dark',None,'cap',seed=6)
# --- the player's right hand: closed around a handle, and open, about to pick something up. The handle runs through the origin along x.
mh=MH; h=Hand(MH); k=h.palm
def glove(o,h,cut=.21):
    # a knitted glove without fingertips, up the arm and into the sleeve: the faces of the hand up to the first joints, a little thicker than the skin
    me=o.data; me.materials.append(bpy.data.materials.get('knit') or bpy.data.materials.new('knit')); wr=h.head['wrist.R']; arm=h.head['lowerarm01.R']-wr; far=(h.P-wr)@(arm/np.linalg.norm(arm)); tip=sum(h.W[:,h.names.index(b)] for b in('finger1-2.R','finger1-3.R')); F=[a for a,u in h.F if max(far[i] for i in a)<=cut]; uv=me.uv_layers[0].data; grown=set()
    for f,a in zip(me.polygons,F):
        if max(h.P[i][1] for i in a)>.034 or max(tip[i] for i in a)>.55: continue
        f.material_index=1; grown|=set(f.vertices)
        for l,i in zip(f.loop_indices,a): q=h.P[i]; uv[l].uv=((q[0]+q[2]*.8)/.07,q[1]/.07)
    n=[v.normal.copy() for v in me.vertices]
    for i in grown: me.vertices[i].co+=n[i]*.0022
def own(name,g,o,elbow,ix=(-1,0,0),fg=(0,1,0)):
    ix,fg=V(ix).normalized(),V(fg); fg=(fg-ix*fg.dot(ix)).normalized(); pm=-ix.cross(fg); T=M.Translation(V(o))@frame(ix,fg,pm).to_4x4(); e=T.inverted()@V(elbow); q=h.pose(g,(e.x,e.y,e.z*k)); m=h.mesh(name,q,T,det=-1,cut=.21); m.data.materials.append(bpy.data.materials.get('skin') or bpy.data.materials.new('skin')); glove(m,h); w=h.head['wrist.R']; w=T@V((w[0],w[1],w[2]*k)); L=(V(elbow)-w).normalized(); sl=sleeve(name+' sleeve',w,w+L*.3,'fabric_pattern_07#sleeve',.095,.50,.052,.082); save(name,[m,sl]); return m,sl
g=curl(h,66,82,48); g['finger1-1.R']=[(Y,12*k),(X,-24*k)]; g['finger1-2.R']=[(Y,16*k),(X,18*k)]; g['finger1-3.R']=[(X,30*k)]
HANDS=[own('hand_grip',g,(0,-.018,-.030),(-.02,-.28,-.02))]
g=curl(h,30,34,20); g['finger1-1.R']=[(Y,34*k),(X,8*k)]; g['finger1-2.R']=[(Y,10*k)]; g['finger1-3.R']=[(X,14*k)]
HANDS.append(own('hand_open',g,(0,-.02,-.05),(-.02,-.29,-.02)))
if len(ARG)>3:
    x=-6.
    for o in DONE: o.hide_set(False); o.location=(x,0,0); x+=.95
    for i,(m,sl) in enumerate(HANDS):
        for o in(m,sl): o.hide_set(False); o.matrix_world=M.Translation((-3+i*3,-1.2,2.35))@M.Scale(3,4)@M.Rotation(math.radians(90),4,'X')
    lm=bpy.data.materials
    for m in lm:
        m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=dict(skin=(.55,.36,.27,1),leather=(.05,.04,.03,1),hair=(.06,.04,.03,1),lamp=(1,.6,.2,1)).get(m.name.split('#')[0],dict(dark=(.06,.06,.07,1),grey=(.22,.22,.22,1),rust=(.32,.15,.08,1),bone=(.45,.4,.33,1)).get(m.name.split('#')[-1],(.3,.3,.3,1)))
    s=bpy.context.scene; s.world=bpy.data.worlds.new('w'); s.world.use_nodes=True; s.world.node_tree.nodes['Background'].inputs[0].default_value=(.6,.65,.7,1); l=bpy.data.objects.new('l',bpy.data.lights.new('l','SUN')); l.data.energy=3; l.rotation_euler=(.8,.3,.4); bpy.context.collection.objects.link(l)
    c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); bpy.context.collection.objects.link(c); c.location=(0,-15,2.1); c.rotation_euler=(math.radians(88),0,0); c.data.lens=36; s.camera=c; s.render.engine='BLENDER_EEVEE'; s.render.resolution_x,s.render.resolution_y=1920,560; s.render.filepath=ARG[3]; bpy.ops.render.render(write_still=True)
