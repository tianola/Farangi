import bpy,sys,os,math,random,numpy as np
from mathutils import Vector as V, Matrix as M, noise
sys.path.insert(0,sys.argv[sys.argv.index('--')+1]); out,mh=sys.argv[sys.argv.index('--')+2:][:2]
from handlib import *
SIZE=dict(asphalt_02=5,clay_roof_tiles_02=2.5,cobblestone_floor_04=2,concrete_pavement=2.2,dry_ground_rocks=4,leafy_grass=3,rustic_stone_wall_02=2.4,
 rough_pine_door=2,wood_shutter=1,rough_plaster_broken=3.4,yellow_plaster=4,red_plaster_weathered=4,worn_mossy_plasterwall=4,plaster_stone_wall_01=3.2,painted_plaster_wall=3,
 painted_metal_shutter=2,brown_mud_02=2,rough_linen=.6,denim_fabric=.35,damaged_plaster=3)
class Set:
    """Collects faces per material; uv is metres divided by the real size of the texture."""
    def __init__(s): s.v=[];s.f=[];s.uv=[];s.m=[];s.sm=[];s.at=M.Identity(4)
    def face(s,p,mat,uv=None,smooth=False,turn=False):
        p=[V(q) for q in p]; k=SIZE.get(mat.split('#')[0],1.)
        if uv is None:
            n=(p[1]-p[0]).cross(p[2]-p[0]); a=[abs(x) for x in n]
            if a[2]>=max(a[0],a[1]): uv=[(q.x/k,q.y/k) for q in p]
            elif a[0]>a[1]: uv=[(q.y/k,q.z/k) for q in p]
            else: uv=[(q.x/k,q.z/k) for q in p]
            if turn: uv=[(b,a) for a,b in uv]
        i=len(s.v); s.v+=[s.at@q for q in p]; s.f.append(tuple(range(i,i+len(p)))); s.uv+=uv; s.m.append(mat); s.sm.append(smooth)
    def box(s,lo,hi,mat,skip='',turn=False,bevel=0):
        x,y,z=lo;X,Y,Z=hi
        F={'-y':[(x,y,z),(X,y,z),(X,y,Z),(x,y,Z)],'+y':[(X,Y,z),(x,Y,z),(x,Y,Z),(X,Y,Z)],'-x':[(x,Y,z),(x,y,z),(x,y,Z),(x,Y,Z)],'+x':[(X,y,z),(X,Y,z),(X,Y,Z),(X,y,Z)],'+z':[(x,y,Z),(X,y,Z),(X,Y,Z),(x,Y,Z)],'-z':[(x,Y,z),(X,Y,z),(X,y,z),(x,y,z)]}
        for k,q in F.items():
            if k not in skip.split(): s.face(q,mat,turn=turn)
    def grid(s,fn,nu,nv,mat,uvs=(1,1),smooth=True,both=False):
        P=[[V(fn(i/nu,j/nv)) for j in range(nv+1)] for i in range(nu+1)]
        for i in range(nu):
            for j in range(nv):
                q=[P[i][j],P[i+1][j],P[i+1][j+1],P[i][j+1]]; u=[(a/nu*uvs[0],b/nv*uvs[1]) for a,b in((i,j),(i+1,j),(i+1,j+1),(i,j+1))]
                s.face(q,mat,u,smooth)
    def tube(s,pts,r,mat,n=8,uvl=1.):
        pts=[V(p) for p in pts]; R=[]; up=V((.01,.02,1))
        for i,p in enumerate(pts):
            d=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized(); a=d.cross(up if abs(d.z)<.95 else V((1,0,0))).normalized(); b=a.cross(d); rr=r[i] if isinstance(r,(list,tuple)) else r
            R.append([p+(a*math.cos(t)+b*math.sin(t))*rr for t in[2*math.pi*k/n for k in range(n)]])
        for i in range(len(R)-1):
            for k in range(n): s.face([R[i][k],R[i+1][k],R[i+1][(k+1)%n],R[i][(k+1)%n]][::-1],mat,[(k/n,i*uvl),(k/n,(i+1)*uvl),((k+1)/n,(i+1)*uvl),((k+1)/n,i*uvl)][::-1],True)
    def build(s,name,export=True):
        me=bpy.data.meshes.new(name); me.from_pydata(s.v,[],s.f); mats=sorted(set(s.m)); ix={}
        for k in mats: me.materials.append(bpy.data.materials.get(k) or bpy.data.materials.new(k)); ix[k]=len(ix)
        me.polygons.foreach_set('material_index',[ix[k] for k in s.m]); me.polygons.foreach_set('use_smooth',s.sm)
        l=me.uv_layers.new(name='UVMap'); l.data.foreach_set('uv',[c for u in s.uv for c in u]); me.update(); me.validate()
        import bmesh
        bm=bmesh.new(); bm.from_mesh(me); 
        bmesh.ops.remove_doubles(bm,verts=[v for f in bm.faces if f.smooth for v in f.verts],dist=1e-4); bm.to_mesh(me); bm.free()
        o=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(o); return o
def save(name,objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx',use_selection=True,object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,mesh_smooth_type='OFF',use_mesh_modifiers=True,path_mode='STRIP')
    n=0; dg=bpy.context.evaluated_depsgraph_get()
    for o in objs: e=o.evaluated_get(dg).data; e.calc_loop_triangles(); n+=len(e.loop_triangles)
    print('SET',name,n,'tris',sorted({m.name for o in objs for m in o.data.materials}))
    for o in objs: o.hide_set(True)

def tiles(s,x0,x1,y0,z0,y1,z1,mat='clay_roof_tiles_02'):
    """One slope of a barrel tiled roof from the eave (y0,z0) to the ridge (y1,z1): real waves and courses."""
    L=math.hypot(y1-y0,z1-z0); pitch=.2; course=.36; n=max(1,round((x1-x0)/pitch)); m=max(1,round(L/course)); dy,dz=(y1-y0)/L,(z1-z0)/L; sg=1 if y1>y0 else -1
    N=V((0,-dz*sg,dy*sg)); k=8; rnd=random.Random(int(x0*31+y0*7))
    for i in range(n):
        for j in range(m):
            jx=rnd.uniform(-.008,.008); lift=rnd.uniform(0,.012); a0,a1=j*L/m,(j+1)*L/m+.03; u0,v0=rnd.random(),rnd.random()
            def P(t,a,h): 
                x=x0+(i+t)*(x1-x0)/n+jx; w=math.sin(t*2*math.pi+math.pi/2)*.045+h; return V((x,y0+dy*a,z0+dz*a))+N*w
            for q in range(k):
                t0,t1=q/k,(q+1)/k; p=[P(t0,a0,.03+lift),P(t1,a0,.03+lift),P(t1,a1,0),P(t0,a1,0)]; uv=[(t0*.09+i*.0889,j*.0667),(t1*.09+i*.0889,j*.0667),(t1*.09+i*.0889,j*.0667+.0667),(t0*.09+i*.0889,j*.0667+.0667)]
                if sg<0: p=p[::-1]; uv=uv[::-1]
                s.face(p,mat,uv,True)
                e=[P(t0,a0,-.0),P(t1,a0,-.0),p[1] if sg>0 else P(t1,a0,.03+lift),p[0] if sg>0 else P(t0,a0,.03+lift)]
                s.face(e if sg>0 else e[::-1],mat,[(.3,.3)]*4)
def wall(s,x0,x1,z0,z1,y,mat,holes,depth=.28,inner=None):
    """Front wall (facing -y) with rectangular recesses."""
    xs=sorted({x0,x1,*[h[0] for h in holes],*[h[1] for h in holes]}); zs=sorted({z0,z1,*[h[2] for h in holes],*[h[3] for h in holes]})
    for a,b in zip(xs,xs[1:]):
        for c,d in zip(zs,zs[1:]):
            mx,mz=(a+b)/2,(c+d)/2
            if any(h[0]<mx<h[1] and h[2]<mz<h[3] for h in holes): continue
            s.face([(a,y,c),(b,y,c),(b,y,d),(a,y,d)],mat)
    for a,b,c,d in[h[:4] for h in holes]:
        Y=y+depth; m=inner or mat
        
        for q in([(a,y,c),(a,Y,c),(a,Y,d),(a,y,d)],[(b,y,c),(b,Y,c),(b,Y,d),(b,y,d)],[(a,y,d),(a,Y,d),(b,Y,d),(b,y,d)],[(a,y,c),(b,y,c),(b,Y,c),(a,Y,c)]): s.face(q,m); s.face(q[::-1],m)
def shutter(s,x0,x1,z0,z1,y,mat,open_=0.,side=-1):
    """A louvred leaf hinged at one side; open_ in degrees."""
    w=x1-x0; hinge=x0 if side<0 else x1; keep=s.at; s.at=keep@M.Translation((hinge,y,0))@M.Rotation(math.radians(-open_*(-side) if side<0 else open_*(side)*1),4,'Z')
    a,b=(0,w) if side<0 else (-w,0); t=.04; f=.07
    s.box((a,-t,z0),(a+f,0,z1),mat); s.box((b-f,-t,z0),(b,0,z1),mat)
    for z in(z0,(z0+z1)/2-f/2,z1-f): s.box((a+f,-t,z),(b-f,0,z+f),mat,turn=True)
    z=z0+f+.01
    while z<z1-f-.03:
        if abs(z-(z0+z1)/2)>.05: s.face([(a+f,-t+.003,z),(b-f,-t+.003,z),(b-f,-.004,z+.045),(a+f,-.004,z+.045)],mat,turn=True)
        z+=.05
    s.at=keep
def window(s,a,b,c,d,y,shut,trim,angle,glass='glass'):
    Y=y+.2; f=.055
    s.face([(a,Y+.03,c),(b,Y+.03,c),(b,Y+.03,d),(a,Y+.03,d)],glass)
    for p,q,r,t in((a,a+f,c,d),(b-f,b,c,d),(a,b,c,c+f),(a,b,d-f,d),((a+b)/2-f/2,(a+b)/2+f/2,c,d),(a,b,c+(d-c)*.68,c+(d-c)*.68+.04)): s.box((p,Y,r),(q,Y+.05,t),'frame#white')
    if trim:
        w=.14; s.box((a-w,y-.05,d),(b+w,y+.02,d+w+.04),trim); s.box((a-w,y-.035,c),(a,y+.02,d),trim); s.box((b,y-.035,c),(b+w,y+.02,d),trim); s.box((a-w-.05,y-.1,c-.09),(b+w+.05,y+.02,c),trim); s.box((a-w-.06,y-.12,d+w+.04),(b+w+.06,y+.02,d+w+.1),trim)
    if shut:
        m=(a+b)/2; shutter(s,a,m,c+.01,d-.01,y+(.0 if angle>5 else .1),shut,angle,-1); shutter(s,m,b,c+.01,d-.01,y+(.0 if angle>5 else .1),shut,angle,1)
def balcony(s,a,b,z,y,deep=1.05,rail='iron',stone='painted_plaster_wall#stone'):
    s.box((a,y-deep,z-.16),(b,y+.05,z),stone); s.box((a-.04,y-deep-.04,z-.05),(b+.04,y,z+.02),stone)
    n=max(2,round((b-a)/1.1))
    for i in range(n+1):
        x=a+.15+(b-a-.3)*i/n
        for k in range(4): s.box((x-.09,y-deep*.75*(1-k/4),z-.16-.09*(k+1)),(x+.09,y+.02,z-.16-.09*k),stone)
    h=1.0
    def line(p,q):
        p=V(p);q=V(q);L=(q-p).length; s.tube([p+V((0,0,h)),q+V((0,0,h))],.022,rail,6); s.tube([p+V((0,0,.1)),q+V((0,0,.1))],.012,rail,4); s.tube([p+V((0,0,h-.14)),q+V((0,0,h-.14))],.01,rail,4)
        m=round(L/.115)
        for i in range(m+1): c=p+(q-p)*i/m; s.tube([c,c+V((0,0,h))],.02 if i in(0,m) else .008,rail,5)
    e=.06; line((a+e,y-deep+e,z),(b-e,y-deep+e,z)); line((a+e,y-deep+e,z),(a+e,y,z)); line((b-e,y-deep+e,z),(b-e,y,z))
def awning(s,a,b,z,y,deep=1.5,drop=.65,mat='rough_linen#sand'):
    rnd=random.Random(int(a*10))
    def f(u,v): x=a+(b-a)*u; sag=.05*math.sin(u*math.pi*round((b-a)/1.2))**2*math.sin(v*math.pi)+.012*noise.noise(V((x*3,v*4,z))); return (x,y-deep*v,z-drop*v-sag)
    s.grid(f,36,10,mat,((b-a)/.6,deep/.6)); s.grid(lambda u,v:(f(u,v)[0],f(u,v)[1],f(u,v)[2]-.012),36,10,mat,((b-a)/.6,deep/.6))
    def g(u,v): x,yy,zz=f(u,1); return (x,yy-.004-.02*math.sin(u*40)*v,zz-.2*v-.05*v*abs(math.sin(u*math.pi*(b-a)/.32)))
    s.grid(g,int((b-a)/.05),3,mat,((b-a)/.6,.3)); s.grid(lambda u,v:g(1-u,v),int((b-a)/.05),3,mat,((b-a)/.6,.3))
    s.tube([(a,y-deep,z-drop-.02),(b,y-deep,z-drop-.02)],.02,'iron',6)
    for x in(a+.1,b-.1): s.tube([(x,y,z-drop-.35),(x,y-deep,z-drop-.03)],.016,'iron',6)
def house(s,x0,x1,H,deep,mat,trim,shut,floors,bays,shop,seed,roof=True,bal=()):
    """Facade on y=0 facing -y."""
    r=random.Random(seed); holes=[]; F=3.35; ground=3.7; W=x1-x0; bw=W/bays; todo=[]
    for b in range(bays):
        c=x0+bw*(b+.5)
        kind=shop[b%len(shop)]
        w,h=dict(gate=(2.5,2.9),door=(1.15,2.35),window=(1.1,1.5))[kind]; z=0. if kind!='window' else 1.05
        holes.append((c-w/2,c+w/2,z,z+h)); todo.append((kind,c,w,z,h))
        for f in range(1,floors):
            z=ground+(f-1)*F; b_=(b,f) in bal; w,h=(1.15,2.3) if b_ else (1.05,1.65); z0=z+.22 if b_ else z+.95
            holes.append((c-w/2,c+w/2,z0,z0+h)); todo.append(('bal' if b_ else 'win',c,w,z0,h))
    wall(s,x0,x1,0,H,0,mat,holes)
    s.box((x0,0,0),(x1,deep,H),mat,'-y +z')
    # base course, floor band and cornice, cut around the openings
    for a,b in cut(x0,x1,[(h[0]-.02,h[1]+.02) for h in holes if h[2]<.5]): s.box((a,-.05,0),(b,.01,.62),'worn_mossy_plasterwall')
    s.box((x0,-.07,ground-.32),(x1,.01,ground-.16),trim); s.box((x0-.05,-.16,H-.28),(x1+.05,.01,H-.12),trim); s.box((x0-.08,-.28,H-.12),(x1+.08,.01,H),trim)
    for kind,c,w,z,h in todo:
        a,b=c-w/2,c+w/2
        if kind=='gate': s.face([(a,.22,z),(b,.22,z),(b,.22,z+h),(a,.22,z+h)],'painted_metal_shutter#'+r.choice(('grey','green'))); s.box((a-.16,-.04,0),(a,.02,h+.16),trim); s.box((b,-.04,0),(b+.16,.02,h+.16),trim); s.box((a-.16,-.05,h),(b+.16,.02,h+.18),trim)
        elif kind=='door': s.face([(a,.2,z),(b,.2,z),(b,.2,z+h),(a,.2,z+h)],'rough_pine_door#'+r.choice(('dark','green')),[(0,0),(.5,0),(.5,1),(0,1)]); s.box((a-.15,-.04,0),(a,.02,h+.15),trim); s.box((b,-.04,0),(b+.15,.02,h+.15),trim); s.box((a-.15,-.06,h),(b+.15,.02,h+.17),trim); s.box((a-.1,-.3,0),(b+.1,.1,.14),'painted_plaster_wall#stone')
        else: window(s,a,b,z,z+h,0,shut,trim,r.choice((0,0,18,150,165)) if kind!='window' else 0)
        if kind=='bal': balcony(s,c-1.15,c+1.15,z-.02,0)
    if roof:
        o=.45; ridge=H+deep*.5*.42; tiles(s,x0-.15,x1+.15,-o,H-o*.42+.05,deep/2,ridge+.05); tiles(s,x0-.15,x1+.15,deep+o,H-o*.42+.05,deep/2,ridge+.05)
        for x,f in((x0,1),(x1,-1)): p=[(x,0,H),(x,deep,H),(x,deep/2,ridge)]; s.face(p[::-1] if f>0 else p,mat)
        for i in range(int(W/.35)): X=x0+i*.35; s.tube([(X,deep/2,ridge+.07),(X+.38,deep/2,ridge+.09)],.1,'clay_roof_tiles_02',8,.1)
        s.box((x0-.1,-o,H-o*.42-.02),(x1+.1,-o+.03,H-o*.42+.05),'wood_shutter#dark',turn=True)
        s.tube([(x0-.12,-o-.04,H-o*.42+.0),(x1+.12,-o-.04,H-o*.42-.03)],.06,'zinc',8)
        s.tube([(x1-.2,-o-.04,H-o*.42-.03),(x1-.2,-.12,H-.75),(x1-.2,-.1,.3),(x1-.2,-.25,.12)],.045,'zinc',8)
    else: s.box((x0,0,H),(x1,.25,H+.9),mat,'-z'); s.face([(x0,0,H),(x1,0,H),(x1,deep,H),(x0,deep,H)],'concrete_pavement'); s.box((x0-.04,-.05,H+.9),(x1+.04,.3,H+.98),trim)
def cut(a,b,gaps):
    r=[];p=a
    for g in sorted(gaps):
        if g[0]>p: r.append((p,g[0]))
        p=max(p,g[1])
    if p<b: r.append((p,b))
    return r
fall=lambda y: -.05*max(0,y-8) if y<74 else -3.3
def street():
    """A street along +y that runs down to the sea. Left row at x=-6.6, right row at x=6.6."""
    s=Set()
    P='rough_plaster_broken';Y_='yellow_plaster#pale';R='red_plaster_weathered#ochre';G='worn_mossy_plasterwall#warm';T='painted_plaster_wall#stone'
    left=[(11,10.6,R,'wood_shutter#brown',3,3,('gate','door','gate'),{(0,1),(1,1),(2,2)}),(9,8.3,G,'wood_shutter#green',2,3,('door','window','gate'),{(1,1)}),(10,9.9,P,'wood_shutter#brown',3,3,('gate','window','door'),{(0,1),(2,1)}),(9,7.4,Y_,'wood_shutter#blue',2,2,('gate','door'),{(0,1)}),(12,10.4,R,'wood_shutter#green',3,3,('gate','window','door'),{(1,1)}),(10,7.6,P,'wood_shutter#brown',2,3,('door','gate','window'),set())]
    right=[(10,10.4,P,'wood_shutter#brown',3,3,('door','window','gate'),{(0,1),(1,1),(1,2)}),(11,8.1,Y_,'wood_shutter#green',2,3,('gate','gate','door'),{(1,1)}),(9,10.2,G,'wood_shutter#brown',3,2,('door','gate'),{(0,1),(1,2)}),(12,7.8,R,'wood_shutter#blue',2,3,('window','door','gate'),{(2,1)}),(10,10.1,Y_,'wood_shutter#brown',3,3,('gate','window','door'),set())]
    for side,row,y in((-1,left,-14.),(1,right,-12.)):
        for n,(w,H,mat,sh,fl,bays,shop,bal) in enumerate(row):
            # rows face the street: turn the facade's -y to +x (left) or -x (right)
            s.at=M.Translation((side*6.6,y,fall(y+w/2)))@(M.Rotation(math.radians(90),4,'Z') if side<0 else M.Translation((0,w,0))@M.Rotation(math.radians(-90),4,'Z'))
            house(s,0,w,H,8,mat,T,sh,fl,bays,shop,n*7+side,True,bal)
            s.box((-.02,-.03,-.7),(w+.02,.3,.02),'worn_mossy_plasterwall')
            bw=w/bays
            for b in range(bays):
                if shop[b]=='gate' and (n+b)%2==0: awning(s,bw*b+.2,bw*(b+1)-.2,3.35,0,1.45,.6,('rough_linen#sand','rough_linen#rust','rough_linen#sand')[n%3])
            s.at=M.Identity(4); y+=w
            if n==2 and side>0: y+=4
    # road with a crown, kerbs, pavements
    def road(u,v): x=-4.2+8.4*u; return (x,-22+112*v,fall(-22+112*v)+.07*(1-(x/4.2)**2)+.012*noise.noise(V((x*.7,v*80,0))))
    s.grid(road,14,110,'asphalt_02',(8.4/5,112/5))
    for sd in(-1,1):
        n=0; y=-22.
        while y<90:
            L=.98; a,b=sorted((sd*4.2,sd*4.36)); j=.006*math.sin(n*12.9); s.box((a,y,fall(y)-.12),(b,y+L,fall(y)+.135+j),'painted_plaster_wall#kerb','-z'); y+=1.; n+=1
        a,b=sorted((sd*4.36,sd*6.7))
        for n in range(56):
            y0,y1=-22+n*2,-20+n*2; s.face([(a,y0,fall(y0)+.135),(b,y0,fall(y0)+.135),(b,y1,fall(y1)+.135),(a,y1,fall(y1)+.135)],'concrete_pavement')
    for i in range(24): # worn centre line
        y=-20+i*4.5
        s.grid(lambda u,v:(-.06+.12*u,y+2.2*v,fall(y+2.2*v)+.07+.016),1,6,'paint_line')
    for i in range(7): s.grid(lambda u,v:(-3.5+i*1.05+.5*u,13+2.6*v,fall(13+2.6*v)+.075*(1-((-3.5+i*1.05+.5*u)/4.2)**2)+.02),2,3,'paint_white')
    for cx,cy in((1.6,3.2),(-1.9,6)): s.tube([(cx,cy,.05),(cx,cy,.088)],.33,'iron_cover',24); s.face([(cx+.33*math.cos(t*math.pi/12),cy+.33*math.sin(t*math.pi/12),.088) for t in range(24)],'iron_cover')
    # cables across the street
    for y,z0,z1 in((6,7.3,6.6),(17,6.9,7.4),(30,7.2,6.8)):
        for d in(0,.25): s.tube([(-6.6+13.2*t/20,y+d+2*t/20,z0+(z1-z0)*t/20-1.1*(1-(t/10-1)**2)) for t in range(21)],.011,'iron',4)
    # quay wall at the end
    s.box((-30,90,-6),(30,90.6,-2.5),'rustic_stone_wall_02'); s.box((-30,89.9,-2.5),(30,90.7,-2.4),T)
    s.face([(-30,74,-3.31),(30,74,-3.31),(30,90,-3.31),(-30,90,-3.31)],'cobblestone_floor_04')
    return s.build('Street')
def farm():
    """The farmhouse front on y=0 facing -y, 9 m wide, yard in front."""
    s=Set(); ST='rustic_stone_wall_02'; H=3.0; x0,x1=-4.6,4.6
    holes=[(-.6,.6,0,2.15),(-3.3,-2.2,.95,2.05),(2.2,3.3,.95,2.05)]
    wall(s,x0,x1,0,H,0,ST,holes,.4); s.box((x0,0,0),(x1,6.4,H),ST,'-y +z')
    s.face([(-.6,.3,0),(.6,.3,0),(.6,.3,2.15),(-.6,.3,2.15)],'rough_pine_door#dark',[(0,0),(.5,0),(.5,1),(0,1)])
    s.box((-.85,-.06,2.15),(.85,.25,2.38),'wood_shutter#dark',turn=True); s.box((-.9,-.45,0),(.9,.2,.13),'painted_plaster_wall#stone')
    for a,b,c,d in holes[1:]: window(s,a,b,c,d,.08,None,None,0); s.box((a-.2,-.05,d),(b+.2,.3,d+.18),'wood_shutter#dark',turn=True); s.box((a-.12,-.1,c-.1),(b+.12,.3,c),'painted_plaster_wall#stone'); shutter(s,a-.56,a-.01,c,d,-.01,'wood_shutter#green',0,1); shutter(s,b+.01,b+.56,c,d,-.01,'wood_shutter#green',0,-1)
    ridge=H+3.2*.5; o=.55
    tiles(s,x0-.35,x1+.35,-o,H-o*.5+.06,3.2,ridge+.06); tiles(s,x0-.35,x1+.35,6.4+o,H-o*.5+.06,3.2,ridge+.06)
    for i in range(int(9.9/.35)): X=x0-.35+i*.35; s.tube([(X,3.2,ridge+.08),(X+.38,3.2,ridge+.1)],.1,'clay_roof_tiles_02',8,.1)
    for x,f in((x0,1),(x1,-1)): p=[(x,0,H),(x,6.4,H),(x,3.2,ridge)]; s.face(p[::-1] if f>0 else p,ST)
    for i in range(14): x=x0+.1+i*.69; s.box((x,-o+.02,H-.27),(x+.1,.1,H-.14),'wood_shutter#dark',turn=True)
    s.box((2.7,2.2,ridge-1),(3.4,2.9,ridge+.75),ST); s.box((2.62,2.12,ridge+.75),(3.48,2.98,ridge+.85),'painted_plaster_wall#stone'); s.tube([(3.05,2.55,ridge+.85),(3.05,2.55,ridge+1.2)],.13,'clay_roof_tiles_02',10,.2)
    # ground: grass field, trodden yard and track, ploughed bed
    g=lambda x,y:.05*noise.noise(V((x*.35,y*.35,1)))+.02*noise.noise(V((x*1.7,y*1.7,4)))
    s.grid(lambda u,v:(-60+120*u,-45+110*v,g(-60+120*u,-45+110*v)-.05+max(0,(-45+110*v)-25)*.05*(1+.5*noise.noise(V((u*5,v*5,0))))),120,110,'leafy_grass',(40,36.7))
    s.grid(lambda u,v:(-7+15*u+1.0*noise.noise(V((v*4,u,7))),-20+20.4*v,g(-7+15*u,-20+20.4*v)+.0+.045*min(1,6*min(u,1-u,v+.2))),40,50,'dry_ground_rocks',(15/4,20.4/4))
    def bed(u,v):
        x=-7.6+4.6*u; y=-13+9*v; return (x,y,.05+g(x,y)+.13*(.5+.5*math.cos((x+7.6)*2*math.pi/1.15+math.pi))*min(1,8*min(v,1-v))+.03*noise.noise(V((x*5,y*5,2))))
    s.grid(bed,70,110,'brown_mud_02',(2.3,4.5))
    for i in range(9): # fence
        x=6.9; y=-19+i*2.3; s.box((x,y,-.1),(x+.13,y+.13,1.25),'wood_shutter#grey')
        for z in(.45,.95): s.box((x+.02,y,z),(x+.07,y+2.3,z+.12),'wood_shutter#grey',turn=True)
    return s.build('Farm')
def lettuce():
    s=Set(); r=random.Random(3)
    for ring,(n,L,open_) in enumerate(((7,.2,1.25),(7,.18,.95),(6,.14,.6),(5,.1,.3))):
        for i in range(n):
            a=2*math.pi*(i+ring*.5)/n+r.uniform(-.2,.2); q=r.uniform(.9,1.1); ph=r.random()*9
            def f(u,v):
                w=(u-.5)*2; wid=L*.62*q*math.sin(min(1,.12+v*.95)*math.pi*.62); ruff=.022*v*abs(w)*math.sin(w*13+ph+v*6)+.012*v*v*math.sin(w*23+ph)
                bend=open_*(.35+.75*v); d=L*q*v; rad=.012+d*math.sin(bend); z=.02+d*math.cos(bend)*.9+ruff+.02*w*w*(1-v); side=w*wid*(1-.2*w*w)
                return (math.cos(a)*rad-math.sin(a)*side,math.sin(a)*rad+math.cos(a)*side,max(.004,z))
            s.grid(f,12,9,'lettuce',(1,1))
    return s.build('Lettuce')
def tomato(s,c,r,seed):
    rnd=random.Random(seed); q=M.Rotation(rnd.uniform(-.5,.5),3,'X')@M.Rotation(rnd.uniform(-.5,.5),3,'Y')
    def f(u,v):
        t=u*2*math.pi; p=v*math.pi; R=r*(1+.045*math.cos(5*t)*math.sin(p)**2); z=.86*r*math.cos(p)-.16*r*math.exp(-(p/.45)**2); return V(c)+q@V((R*math.sin(p)*math.cos(t),R*math.sin(p)*math.sin(t),z))
    s.grid(lambda u,v:f(u,1-v),28,16,'tomato')
    for i in range(5):
        a=i*2*math.pi/5
        def l(u,v): w=(u-.5)*2*.0075*(1-v)*1.6*(r/.035); d=r*.75*v; return V(c)+q@V((math.cos(a)*d-math.sin(a)*w,math.sin(a)*d+math.cos(a)*w,r*.74+.006+.006*math.sin(v*4)-r*.28*v*v))
        s.grid(l,2,6,'calyx'); s.grid(lambda u,v:l(1-u,v),2,6,'calyx')
    s.tube([V(c)+q@V((0,0,r*.7)),V(c)+q@V((.004,.002,r*.95))],.0028,'calyx',5)
def crate():
    """Harvest crate, 0.5 x 0.34 x 0.24, origin at its middle, full of tomatoes."""
    s=Set(); X,Y_,Z=.25,.17,.12; W='wood_shutter#crate'; t=.012
    for sy in(-1,1):
        for z in(-.12,-.04,.04): s.box((-X,min(sy*Y_,sy*(Y_-t)),z),(X,max(sy*Y_,sy*(Y_-t)),z+.072),W,turn=True)
    for sx in(-1,1):
        for z in(-.12,-.04,.04): s.box((min(sx*X,sx*(X-t)),-Y_+t,z),(max(sx*X,sx*(X-t)),Y_-t,z+.072),W,turn=True)
        for sy in(-1,1): s.box((min(sx*(X-t),sx*(X-t-.03)),min(sy*(Y_-t),sy*(Y_-t-.03)),-.12),(max(sx*(X-t),sx*(X-t-.03)),max(sy*(Y_-t),sy*(Y_-t-.03)),.125),W)
    s.box((-X+t,-Y_+t,-.12),(X-t,Y_-t,-.108),W,turn=True)
    k=0
    for z,dx in((-.02,0),(.045,.04)):
        for i in range(6):
            for j in range(4): k+=1; r=random.Random(k); tomato(s,(-.195+i*.078+(dx if j%2 else 0)*.6+r.uniform(-.006,.006),-.115+j*.077+r.uniform(-.006,.006),z+r.uniform(-.008,.012)),r.uniform(.034,.041),k)
    return s.build('Crate')
def frame(x,y,z): return M(((x[0],y[0],z[0]),(x[1],y[1],z[1]),(x[2],y[2],z[2])))
def sleeve(name,wrist,elbow,mat='denim_fabric#shirt',start=.12,end=.42,r0=.056,r1=.078):
    """A rolled up sleeve around the forearm."""
    s=Set(); w=V(wrist); d=(V(elbow)-w).normalized(); a=d.cross(V((0,0,1))).normalized(); b=a.cross(d); sd=sum(wrist)*37
    def tube(l0,l1,ra,rb,n,fold,flip=False):
        def f(u,v):
            t=u*2*math.pi; l=l0+(l1-l0)*v; r=ra+(rb-ra)*v; q=V((math.cos(t)*1.7,math.sin(t)*1.7,l*26+sd)); r+=fold*(noise.noise(q)+.6*noise.noise(q*2.3)); return w+d*l+(a*math.cos(t)*1.04+b*math.sin(t))*r
        s.grid(f if not flip else (lambda u,v:f(1-u,v)),40,n,mat,(1.1,(l1-l0)/.35))
    tube(start+.045,end,r0+.004,r1+.012,30,.0075); tube(start,start+.06,r0+.006,r0+.013,8,.004); tube(start+.004,start+.05,r0+.012,r0+.017,8,.003); tube(start,start+.03,r0+.006,r0-.004,3,.002,True)
    tube(start+.0,start+.004,r0+.006,r0+.012,1,.004); tube(start+.05,start+.062,r0+.017,r0+.006,2,.003)
    return s.build(name)
def hands():
    h=Hand(mh); k=h.palm
    def one(name,right,o,ix,fg,pm,rot,elbow):
        ix,fg,pm=V(ix).normalized(),V(fg).normalized(),None if pm is None else V(pm)
        fg=(fg-ix*fg.dot(ix)).normalized(); pm=ix.cross(fg)*(-1 if right else 1)
        T=M.Translation(V(o))@frame(ix,fg,pm).to_4x4(); e=T.inverted()@V(elbow); raw=(e.x,e.y,e.z*k)
        P=h.pose(rot,raw); m=h.mesh(name,P,T,det=-1 if right else 1,cut=.24); m.data.materials.append(bpy.data.materials.get('skin') or bpy.data.materials.new('skin'))
        w=h.head['wrist.R']; w=T@V((w[0],w[1],w[2]*k)); return m,sleeve(name+' sleeve',w,elbow)
    # wheel: centre and radius of the pickup's own steering wheel; the hands hold it at ten past nine
    c=V((.32,-.57,1.02)); n=V((0,.94,.34)).normalized(); up=V((0,-.34,.94)); R=.141; objs=[]
    for right in(True,False):
        side=V((-1,0,0)) if right else V((1,0,0)); t=math.radians(14); out_=side*math.cos(t)+up*math.sin(t); tan=(up*math.cos(t)-side*math.sin(t)); p=c+n*.035+out_*R
        g=curl(h,58,72,42); g['finger1-1.R']=[(Y,10*k),(X,-26*k)]; g['finger1-2.R']=[(Y,12*k),(X,14*k)]; g['finger1-3.R']=[(X,22*k)]
        fg=(-n*.86+out_*.42); pm=-tan.cross(fg)
        inward=(-out_*.8-n*.5).normalized(); o=p-inward*.024-fg.normalized()*.004
        objs+=one('Hand wheel '+('R' if right else 'L'),right,o,-tan,fg,None,g,c+side*.27+V((0,.36,-.16)))
    save('hands_wheel',objs)
    # harvest: the crate stands on something, the left hand rests on its rim, the right one lifts a tomato out
    objs=[]; g=curl(h,38,40,24); g['finger1-1.R']=[(Y,34*k),(X,12*k)]; g['finger1-2.R']=[(Y,10*k)]; g['finger1-3.R']=[(X,16*k)]
    o=V((-.085,.02,.275)); fg=V((.38,-.86,.30)); ix=V((.86,.30,-.22))
    objs+=one('Hand tomato R',True,o,ix,fg,None,g,(-.25,.38,.13))
    m=objs[0]; pts=[m.matrix_world@v.co for v in m.data.vertices]
    i_=V(ix).normalized(); f_=(V(fg).normalized()-i_*V(fg).normalized().dot(i_)).normalized(); n_=i_.cross(f_)*-1
    t=Set(); tomato(t,o+f_*.004+n_*.047,.037,77); objs.append(t.build('Tomato'))
    g=curl(h,14,26,16); g['finger1-1.R']=[(Y,16*k),(X,4*k)]; g['finger1-3.R']=[(X,18*k)]
    objs+=one('Hand rim L',False,(.272,.03,.105),(.0,1,.0),(-.10,-.1,-1),None,g,(.33,.44,.30))
    save('hands_harvest',objs)
bpy.ops.wm.read_factory_settings(use_empty=True); os.makedirs(out,exist_ok=True)
save('street',[street()]); save('farm',[farm()]); save('lettuce',[lettuce()]); save('crate_tomatoes',[crate()]); hands()
