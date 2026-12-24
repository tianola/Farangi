# Shared modelling helpers for the ledge. x runs along the gorge, -y looks out over it, z is up, all in metres.
import json
SIZE.update(grey_plaster=3.4,grey_plaster_02=3,plaster_grey_04=3.4,plastered_wall_03=3,castle_wall_slates=2.6,rock_wall_08=2.6,mossy_stone_wall=2.6,lichen_rock=5,rock_face_03=3.6,gray_rocks=2,
 grey_roof_01=2.6,roof_slates_02=2.6,roof_slates_03=2.6,grey_roof_tiles_02=2.6,weathered_planks=1.7,weathered_brown_planks=2,green_rough_planks=1.2,wood_peeling_paint_weathered=1.1,worn_corrugated_iron=1.6,rusty_metal_sheet=2,
 slate_floor_02=2.2,wood_table_worn=1.2,old_wood_floor=2,fabric_pattern_05=.7,fabric_pattern_07=.7,rust_coarse_01=1.5,blue_plaster_weathered=3)
R=random.Random(7)
GREY='wood_planks_grey'
def plank(s,lo,hi,mat=GREY,r=R):
    """A single board: the grain follows its longest side, and it takes one plank of the five in the texture."""
    d=[h-l for l,h in zip(lo,hi)]; a=d.index(max(d)); k=r.randrange(5); v0=r.random(); x,y,z=lo; X,Y,Z=hi; L=2. if mat.startswith(GREY) else 1.2
    F=[[(x,y,z),(X,y,z),(X,y,Z),(x,y,Z)],[(X,Y,z),(x,Y,z),(x,Y,Z),(X,Y,Z)],[(x,Y,z),(x,y,z),(x,y,Z),(x,Y,Z)],[(X,y,z),(X,Y,z),(X,Y,Z),(X,y,Z)],[(x,y,Z),(X,y,Z),(X,Y,Z),(x,Y,Z)],[(x,Y,z),(X,Y,z),(X,y,z),(x,y,z)]]
    for q in F:
        across=[i for i in range(3) if i!=a and abs(max(p[i] for p in q)-min(p[i] for p in q))>1e-6]; uv=[]
        for p in q:
            u=(p[across[0]]-lo[across[0]])/max(d[across[0]],1e-6) if across else .5; uv.append(((k+.06+.88*u)/5 if mat.startswith(GREY) else k*.2+.18*u,v0+(p[a]-lo[a])/L))
        if all(abs(p[a]-q[0][a])<1e-6 for p in q): uv=[((k+.2+.5*i%2)/5,v0+.02*(i//2)) for i in range(4)]
        s.face(q,mat,uv)
def beam(s,a,b,w=.1,h=None,mat=GREY,roll=0.):
    a,b=V(a),V(b); d=b-a; keep=s.at; q=d.to_track_quat('X','Z').to_matrix().to_4x4(); h=h or w; s.at=keep@M.Translation(a)@q@M.Rotation(roll,4,'X'); plank(s,(0,-w/2,-h/2),(d.length,w/2,h/2),mat); s.at=keep
def lathe(s,pr,mat,n=28,at=(0,0,0),close=True):
    at=V(at); L=[0]
    for a,b in zip(pr,pr[1:]): L.append(L[-1]+math.hypot(b[0]-a[0],b[1]-a[1]))
    for j in range(len(pr)-1):
        for i in range(n):
            q=[(i/n,j),((i+1)/n,j),((i+1)/n,j+1),(i/n,j+1)]; s.face([at+V((math.cos(u*6.28319)*pr[k][0],math.sin(u*6.28319)*pr[k][0],pr[k][1])) for u,k in q],mat,[(u*3,L[k]*2) for u,k in q],True)
def disc(s,c,r,mat,n=28,up=1): p=[V(c)+V((math.cos(6.28319*i/n)*r,math.sin(6.28319*i/n)*r,0)) for i in range(n)]; s.face(p if up>0 else p[::-1],mat,[(.5+.5*math.cos(6.28319*i/n),.5+.5*math.sin(6.28319*i/n)) for i in range(n)])
def rope(s,a,b,sag=0.,r=.012,mat='rope',n=24,k=5): a,b=V(a),V(b); s.tube([a.lerp(b,i/n)-V((0,0,sag*4*(i/n)*(1-i/n))) for i in range(n+1)],r,mat,k,.4)
def cloth(s,x0,x1,y,z,h,mat,seed=0,both=True,flip=0.):
    """Washing on a line: v is 0 at the pegs and 1 at the free edge, which is what the wind shader reads."""
    r=random.Random(seed); ph=r.random()*9; w=x1-x0; n=max(6,int(w/.07)); m=max(5,int(h/.09)); k=r.uniform(.96,1.0)
    f=lambda u,v:(x0+w*(.5+(u-.5)*(1-.06*v)),y+.035*math.sin(u*w*9+ph)*(.3+v)+flip*v,z-h*v*(k+.03*math.sin(u*5+ph))-.05*math.sin(u*math.pi)*(1-v))
    s.grid(f,n,m,mat,(1,1))
    if both: s.grid(lambda u,v:f(1-u,v),n,m,mat,(1,1))
def shirt(s,x,y,z,mat,seed=0,k=1.):
    out=[(-.24,0),(-.62,.10),(-.60,.30),(-.27,.24),(-.27,.74),(.27,.74),(.27,.24),(.60,.30),(.62,.10),(.24,0)]; p=[V((x+a*k,y+.02*math.sin(a*9+seed),z-b*k)) for a,b in out]; uv=[(a+.6,b/.74) for a,b in out]
    for q in((0,1,2,3),(0,3,4,5,6,9),(9,6,7,8)): s.face([p[i] for i in q],mat,[uv[i] for i in q]); s.face([p[i] for i in q][::-1],mat,[uv[i] for i in q][::-1])
def trousers(s,x,y,z,mat,k=1.):
    out=[(-.2,0),(-.26,.95),(-.05,.95),(0,.35),(.05,.95),(.26,.95),(.2,0)]; p=[V((x+a*k,y,z-b*k)) for a,b in out]; uv=[(a+.5,b/.95) for a,b in out]
    for q in((0,1,2,3),(0,3,6),(6,3,4,5)): s.face([p[i] for i in q],mat,[uv[i] for i in q]); s.face([p[i] for i in q][::-1],mat,[uv[i] for i in q][::-1])
def washing(s,a,b,seed,sag=.18,near=False):
    r=random.Random(seed); rope(s,a,b,sag,.006,'rope',14,4); a,b=V(a),V(b); L=(b-a).length; x=.25
    while x<L-.5:
        q=x/L; c=a.lerp(b,q)-V((0,0,sag*4*q*(1-q))); kind=r.random(); w=r.uniform(.5,.95)
        mat='cloth#'+r.choice(('blue','grey','bone','dark') if near else ('white','white','bone','grey','dark','check','rust','blue'))
        keep=s.at; s.at=keep@M.Translation(c)@M.Rotation(math.atan2(b.y-a.y,b.x-a.x),4,'Z')
        if near or kind<.5: cloth(s,0,w,0,0,r.uniform(.6,1.15),mat,int(r.random()*99))
        elif kind<.8: shirt(s,w/2,0,0,mat,r.random()*9)
        else: trousers(s,w/2,0,0,mat)
        if near:
            for q in(.12,.5,.88): s.box((w*q-.006,-.012,-.035),(w*q+.006,.012,.030),'wood_table_worn#dry')
        s.at=keep; x+=w+r.uniform(.12,.5)
WIN=[0]
def pane(s,a,b,y,c,d,mat='room'):
    WIN[0]+=1; i=WIN[0]%31; j=WIN[0]%17; s.face([(a,y,c),(b,y,c),(b,y,d),(a,y,d)],mat,[(i,j),(i+.999,j),(i+.999,j+.999),(i,j+.999)])
def win(s,a,b,c,d,y,frame,trim=None,shut=None,angle=150,sill=True,bars=2):
    Y=y+.17; f=.05; pane(s,a,b,Y+.035,c,d)
    for p,q,r_,t in((a,a+f,c,d),(b-f,b,c,d),(a,b,c,c+f),(a,b,d-f,d)): s.box((p,Y,r_),(q,Y+.05,t),frame)
    for i in range(1,bars): x=a+(b-a)*i/bars; s.box((x-.02,Y+.005,c),(x+.02,Y+.045,d),frame)
    if d-c>1.1: s.box((a,Y+.005,c+(d-c)*.62),(b,Y+.045,c+(d-c)*.62+.035),frame)
    if trim:
        w=.11; s.box((a-w,y-.03,c-.02),(a,y+.02,d),trim); s.box((b,y-.03,c-.02),(b+w,y+.02,d),trim); s.box((a-w-.03,y-.05,d),(b+w+.03,y+.02,d+.15),trim)
    if sill: s.box((a-.14,y-.13,c-.07),(b+.14,y+.05,c),trim or frame)
    if shut: m=(a+b)/2; shutter(s,a,m,c+.01,d-.01,y,shut,angle,-1); shutter(s,m,b,c+.01,d-.01,y,shut,angle,1)
def slab(s,a,b,c,d,t,mat,uv=None): # a roof slope with a thickness: a,b along the eave, c,d at the ridge
    a,b,c,d=map(V,(a,b,c,d)); n=(b-a).cross(d-a).normalized()*t; L=(b-a).length; H=(d-a).length; k=SIZE.get(mat.split('#')[0],1.); s.face([a+n,b+n,c+n,d+n],mat,[(0,0),(L/k,0),(L/k,H/k),(0,H/k)]); s.face([b,a,d,c],GREY,[(0,0),(1,0),(1,H/2),(0,H/2)]); 
    for p,q in((a,b),(b,c),(c,d),(d,a)): s.face([p,q,q+n,p+n],mat,[(0,0),(.4,0),(.4,.03),(0,.03)])
THEME=[('castle_wall_slates#grey','grey_plaster#pale','grey_roof_01','wood_shutter#ash'),('rock_wall_08#light','plaster_grey_04','roof_slates_02#dim','wood_shutter#moss'),('grey_plaster_02#cool',GREY,'grey_roof_01','wood_shutter#ash'),('mossy_stone_wall#cool','grey_plaster_02#cool','roof_slates_03','wood_shutter#slate'),('castle_wall_slates#grey','weathered_planks#ash','worn_corrugated_iron#dull','wood_shutter#ash'),('plaster_grey_04','rough_plaster_broken#bone','roof_slates_02#dim','wood_shutter#moss'),('rock_wall_08#light','blue_plaster_weathered#dull','grey_roof_01','wood_shutter#slate')]
def home(s,w,floors,theme,seed,roof='gable',rich=True,deep=5.5,struts=True):
    """One house of the hanging town. Every storey may lean out a little over the one below it."""
    r=random.Random(seed); low,up,tile,shut=THEME[theme%len(THEME)]; H=2.75; z=0; out=0.; trim='painted_plaster_wall#stone'; fr='frame#'+r.choice(('bone','ash','ash')); keep=s.at
    s.box((-w/2-.12,-.95,-.24),(w/2+.12,deep,0),trim)
    for x in[-w/2+.35+i*(w-.7)/max(1,round(w/2.2)) for i in range(round(w/2.2)+1)]: (beam(s,(x,-.8,-.3),(x,2.4,-2.6),.17) if struts else None,beam(s,(x,-.9,-.32),(x,deep,-.32),.16))
    for f in range(floors):
        mat=low if f==0 else up; h=H if f else 2.95; s.at=keep@M.Translation((0,-out,z)); holes=[]; bays=max(1,round(w/2.1)); bw=w/bays; door=r.randrange(bays) if f==0 else -1; bal=r.randrange(bays) if f and r.random()<.62 else -1; todo=[]
        for b in range(bays):
            c=-w/2+bw*(b+.5)+r.uniform(-.12,.12)
            if b==door: a=(c-.48,c+.48,0.,2.1); k='door'
            elif b==bal: a=(c-.5,c+.5,.12,2.25); k='bal'
            elif r.random()<.12: continue
            else: q=r.uniform(.40,.62); t=r.uniform(1.15,1.5); a=(c-q,c+q,.85,.85+t); k='win'
            holes.append(a); todo.append((k,a))
        wall(s,-w/2,w/2,0,h,0,mat,holes,.24); s.box((-w/2,0,0),(w/2,deep,h),mat,'-y +z -z')
        if f and out>0: s.box((-w/2-.03,-.05,-.17),(w/2+.03,.5,.02),GREY); [beam(s,(x,.0,-.1),(x,.75,-.75),.1) for x in(-w/2+.2,w/2-.2)]
        for k,(a,b,c,d) in todo:
            if k=='win': win(s,a,b,c,d,0,fr,trim if r.random()<.6 else None,shut if rich and r.random()<.6 else None,r.choice((0,150,160,165,172)) if r.random()<.85 else 20)
            elif k=='bal':
                win(s,a,b,c,d,0,fr,None,shut if rich else None,165,False)
                if rich: balcony(s,a-.45,b+.45,c-.02,0,.85,'iron',trim)
            else:
                s.face([(a,.18,c),(b,.18,c),(b,.18,d),(a,.18,d)],'rough_pine_door#'+r.choice(('ash','moss','slate')),[(0,0),(.5,0),(.5,1),(0,1)]); s.box((a-.12,-.04,0),(a,.03,d+.12),trim); s.box((b,-.04,0),(b+.12,.03,d+.12),trim); s.box((a-.12,-.05,d),(b+.12,.03,d+.14),trim); s.box((a-.1,-.35,0),(b+.1,.05,.12),trim)
                if rich: s.tube([(b+.28,0,2.05),(b+.28,-.16,2.12),(b+.28,-.2,2.05)],.012,'iron',5); s.box((b+.22,-.26,1.85),(b+.34,-.14,2.05),'lamp')
        if rich and f and r.random()<.4: cwin=todo and r.choice(todo)[1]; awning(s,cwin[0]-.25,cwin[1]+.25,cwin[3]+.28,0,.75,.42,'cloth#'+r.choice(('bone','grey','rust'))) if cwin else None
        z+=h
        if f<floors-1: out+=r.choice((0,.18,.3,.42))
    s.at=keep@M.Translation((0,-out,z)); o=.35
    if roof=='gable': # the gable looks at the gorge
        p=w*r.uniform(.42,.62); fy=-o; slab(s,(-w/2-.3,deep,-.18*p/w*2),(-w/2-.3,fy,-.18*p/w*2),(0,fy,p),(0,deep,p),.07,tile); slab(s,(w/2+.3,fy,-.18*p/w*2),(w/2+.3,deep,-.18*p/w*2),(0,deep,p),(0,fy,p),.07,tile)
        a=.36; hz=p*.30; s.face([(-w/2,0,0),(w/2,0,0),(0,0,p)],up)
        if w>4.2: win(s,-a,a,hz-.05,hz+.85,-.17,fr,trim,None)
        for x0,x1 in((-w/2-.3,0),(0,w/2+.3)): beam(s,(x0,fy,(-.18*p/w*2 if x0<0 else p)-.02),(x1,fy,(p if x0<0 else -.18*p/w*2)-.02),.05,.18)
    elif roof=='lean': p=1.15; slab(s,(-w/2-.25,-.55,-.05),(w/2+.25,-.55,-.05),(w/2+.25,deep,p),(-w/2-.25,deep,p),.07,tile); s.face([(w/2,0,0),(w/2,deep,0),(w/2,deep,p)],up); s.face([(-w/2,deep,0),(-w/2,0,0),(-w/2,deep,p)],up); s.tube([(-w/2-.25,-.62,-.05),(w/2+.25,-.62,-.09)],.055,'zinc',7)
    else:
        s.face([(-w/2,0,0),(w/2,0,0),(w/2,deep,0),(-w/2,deep,0)],'concrete_pavement'); s.box((-w/2,0,0),(w/2,.18,.25),up)
        if rich: line=[(-w/2+.08,.1,.25),(w/2-.08,.1,.25)]; [s.tube([(x,.1,.25),(x,.1,1.1)],.014,'iron',4) for x in[-w/2+.08+i*(w-.16)/8 for i in range(9)]]; s.tube([(line[0][0],.1,1.1),(line[1][0],.1,1.1)],.018,'iron',5); washing(s,(-w/2+.2,.6,1.9),(w/2-.2,.6,1.9),seed); [beam(s,(x,.6,0),(x,.6,1.95),.07) for x in(-w/2+.2,w/2-.2)]
    if rich:
        cx=r.choice((-1,1))*w*.25; top=1.2+(w*.35 if roof=='gable' else .8); s.box((cx-.24,1.6,-.2),(cx+.24,2.1,top),low); s.box((cx-.29,1.55,top),(cx+.29,2.15,top+.08),trim); s.tube([(cx,1.85,top),(cx,1.85,top+.35)],.1,'planter_pot_clay',9)
        s.at=keep; s.tube([(w/2-.18,-out-.45 if roof=='lean' else -out-.02,z-.1),(w/2-.18,-out-.07,z-.45),(w/2-.18,-.07 if floors==1 else -out-.07,z-1.2),(w/2-.18,-.07,.1)],.045,'zinc',7)
        if r.random()<.5: washing(s,(-w/2+.1,-.75-out,z-1.),(w/2-.1,-.75-out,z-1.),seed+5)
    s.at=keep; return z
PUT=[]; BOX={}
def box(name,parts):
    k=(name,tuple(parts or ()))
    if k not in BOX:
        c=[mx@v.co for me,mx,n in load(name) if not parts or n in parts for v in me.vertices]
        if not c: raise Exception(f'{name}: {parts} not in {[n for _,_,n in load(name)]}')
        BOX[k]=[(min(p[i] for p in c),max(p[i] for p in c)) for i in range(3)]
    return BOX[k]
def place(name,x,y,z=None,turn=0,size=1.,tip=(0,0),parts=None,id=None,top=9.,middle=None,lift=0.,group='near'):
    """Stands a downloaded model somewhere; without z it is dropped on whatever is below 'top'."""
    b=box(name,parts); middle=bool(parts) if middle is None else middle; o=V(((b[0][0]+b[0][1])/2,(b[1][0]+b[1][1])/2,b[2][0])) if middle else V((0,0,0)); s3=size if isinstance(size,tuple) else (size,)*3
    if z is None:
        bpy.context.view_layer.update(); hit,at,*_=bpy.context.scene.ray_cast(bpy.context.evaluated_depsgraph_get(),V((x,y,top)),V((0,0,-1)))
        if not hit: raise Exception('nothing below '+name)
        z=at.z-(0 if middle else b[2][0]*s3[2])
    q=M.Rotation(math.radians(turn),4,'Z')@M.Rotation(math.radians(tip[0]),4,'X')@M.Rotation(math.radians(tip[1]),4,'Y'); T=M.Translation((x,y,z+lift))@q@M.Diagonal((*s3,1))@M.Translation(-o)
    for me,mx,n in load(name):
        if parts and n not in parts: continue
        ob=bpy.data.objects.new(n,me); bpy.context.collection.objects.link(ob); ob.matrix_world=T@mx
    e=q.to_quaternion(); PUT.append(dict(model=name,parts=','.join(parts or ()),id=id or '',group=group,at=[round(v,4) for v in(x,y,z+lift)],turn=[round(v,5) for v in e],size=list(s3),middle=[round(v,4) for v in o])); return z
