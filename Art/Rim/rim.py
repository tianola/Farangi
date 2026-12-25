# Builds the whole corner. blender -b -P Art/Rim/rim.py -- <folder with the drawings> <out> [flat]
import sys,os,json,time,bpy
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from clay import *; from plants import *; import stone,wood,huts,actors
A=sys.argv[sys.argv.index('--')+1:]; DRAW,OUT=A[0],A[1]; os.makedirs(OUT,exist_ok=True); T0=time.time(); log=lambda *a:print(f'[{time.time()-T0:6.1f}]',*a,flush=True)
R=np.random.default_rng(1970); lights=[]; info={'groups':{},'actors':{},'lights':lights,'spots':{}}
wall,wm=stone.walls(.27); log('walls',wm.count()); land,lm=stone.rim(wall); log('rim',lm.count())
def far(p): return np.where(((p>V(stone.NEAR[0])+.4)&(p<V(stone.NEAR[1])-.4)).all(-1),land.at(p),wall.at(p))
def slope(p,e=.12): return unit(np.stack([far(p+V(*[e*(i==k) for i in range(3)]))-far(p-V(*[e*(i==k) for i in range(3)])) for k in range(3)],-1))
def grounds(x,y,top=3.2):
    p=np.stack([np.ravel(x),np.ravel(y),np.full(np.size(x),top)],1).astype(F)
    for _ in range(90): p[:,2]-=np.maximum(.004,land.at(p)*.8)*(land.at(p)>-.002)
    return p[:,2].reshape(np.shape(x))
def ground(x,y): return float(grounds(np.array([x]),np.array([y]))[0])
def seat(z,deg,sink=.5):
    """Goes out from the middle of the abyss until it meets rock."""
    a=math.radians(deg); d=V(math.sin(a),math.cos(a),0); p=V(0,18.5,z)[None]
    for _ in range(400):
        v=float(wall.at(p)[0]) 
        if v<.02: break
        p=p+d*max(.03,v*.6)
    return p[0]+d*sink,math.degrees(math.atan2(d[1],d[0]))-90 # turns a hut's front (-y) to the middle
# --- trees and houses
S={}; group=lambda n:S.setdefault(n,Mesh())
CR=[crown(R,.62,120,.17) for _ in range(3)]; CL=[crown(R,.8,70,.26,seg=2) for _ in range(3)]
t,limbs=wood.old_tree(5,.030); TREE=V(-4.75,1.35,ground(-4.75,1.35)-.12); tree=Mesh(); tree.put(t); wood.dress(tree,limbs,R,CR,4,.12,(.6,1.15),.42)
for L,r_ in limbs:
    for i in range(5,len(L),3):
        if R.random()<.8: tree.put(creeper(R,R.uniform(.5,2.3),size=.075,mat=('creeper','broad')[int(R.random()<.35)],flower=.05),L[i]-V(0,0,r_[min(i,len(r_)-1)]*.8),rot('z',R.uniform(0,360)))
tree.put(bracket(R,6,.17),(.05,-.55,1.5),rot('z',180)); tree.put(bracket(R,4,.12),(-.62,-.2,2.5),rot('z',120)); group('tree').put(tree,TREE,rot('z',-18)); TRUNK=[(TREE+rot('z',-18)@V(p),r_) for p,r_ in(((0,0,0),1.),((-.05,.1,.9),.8),((-.35,.25,2.),.62),((.1,.55,3.5),.55),((.9,.7,4.9),.48),((1.3,.9,6.2),.36))]; log('tree',tree.count())
H=[huts.hut(1),huts.hut(2,2.1,2.,1.9,.85,.15,1.5),huts.hut(5,2.9,2.3,2.,1.1,.08,1.1)]; log('huts')
warm=lambda p,r=5.,i=1.,c=(1.,.52,.17):lights.append(dict(p=[float(v) for v in p],c=c,r=r,i=i))
HOMES=[(2.3,-137,0,1.12,.15),(2.75,138,1,1.18,.15),(-.9,103,2,1.,.3),(5.6,-68,1,1.1,.3),(6.4,62,0,1.2,.3),(-5.2,-112,2,1.1,.3),(-7.5,60,1,1.1,.3),(-3.0,-40,0,1.1,.3),(-13,118,0,1.2,.3),(-15,-75,2,1.2,.3),(-22,80,1,1.3,.3),(-20,-100,0,1.3,.3),(1.6,38,2,1.,.3)]
for z,deg,k,s,sink in HOMES:
    p,yaw=seat(z,deg,sink); p=p-V(math.sin(math.radians(deg)),math.cos(math.radians(deg)),0)*1.35*s; M=rot('z',yaw); group('huts').put(H[k],p,M,s,R.random()); f=M@V(0,-1,0); warm(p+f*1.1*s+V(0,0,1.15*s),6.5*s,1.); info['spots'].setdefault('huts',[]).append([float(v) for v in p])
    for _ in range(5): x=R.uniform(-1.6,1.6); group('huts').put(creeper(R,R.uniform(.7,2.),.08,.10,seg=2),p+M@V(x*s,-.9*s,-.1),M)
for z,deg,k in((4.2,-150,3),(7.5,-98,4),(7.8,112,5),(1.,72,6),(-9,-60,7),(-10,140,8)):
    p,yaw=seat(z,deg,.55); t,l=wood.side_tree(k); wood.dress(t,l,R,CL,5,.15,(.5,.95)); group('huts').put(t,p,rot('z',yaw+180),R.uniform(1.05,1.5))
log('houses',S['huts'].count())
# --- roots and vines that crawl down the rock
def crawl(p,n,step,r,drift):
    P=[]; v=V(0,0,-1); p=V(p)[None]; w=R.uniform(0,9,3)
    for i in range(n):
        q=slope(p)[0]; p=p-q*(float(far(p)[0])-r*.35); P.append(p[0].copy()); d=V(math.sin(i*step*.8+w[0])*drift,math.sin(i*step*.6+w[1])*drift,-1.); d=d-q*float(d@q); v=unit(v*.6+unit(d)*.5); p=p+v*step
    return np.array(P)
for i in range(62):
    deg=R.choice([R.uniform(-160,-25),R.uniform(25,160)]); z=R.uniform(-9,11); a=math.radians(deg); p,_=seat(z,deg,0.); r=R.choice([.05,.08,.14,.22],p=[.35,.3,.25,.1]); L=int(R.uniform(24,60)); P=crawl(p,L,.17,r,R.uniform(.2,.8)); P=curve(P[::2],L); rr=r*np.interp(np.linspace(0,1,L),[0,.1,.6,1],[.5,1,.8,.15]); pipe(group('huts'),'bark',P,rr,8,(1,.8),col=np.stack([0*rr,.8+0*rr,.62+0*rr,.35+0*rr],1),shape=lambda a:1+.12*np.sin(a*3+i))
    for j in range(2,L-1,3):
        if R.random()<.55: group('wallflora').put(creeper(R,R.uniform(.5,1.6),.14,.17,wander=.12,seg=2),P[j]+slope(P[j][None])[0]*(rr[j]+.02),rot('z',R.uniform(0,360)))
log('roots')
# --- the rim: balcony, rails, door, phone post
BAL=V(3.35,1.75,ground(4.2,1.5)+.10); b,posts=huts.balcony(R); group('props').put(b,BAL); info['spots']['balcony']=[float(v) for v in BAL]
for p in posts[:3]: warm(BAL+p,0,0) if 0 else None
x=[-3.35,-2.0,-.85,.55,1.75,2.95]; rp=[(q,min(float(stone.edge(q))-.22,3.62),0) for q in x]; rp=[(a_,b_,ground(a_,b_)) for a_,b_,_ in rp]; T=huts.rope_rail(group('props'),rp,R,.92)
for a_,b_ in zip(T,T[1:]):
    for k in range(3): q=R.uniform(.12,.9); group('props').put(creeper(R,R.uniform(.12,.42),.045,.055),a_+(b_-a_)*q-V(0,0,.13*4*q*(1-q)*float(np.linalg.norm(b_-a_))**.8),rot('z',R.uniform(0,360)))
d=ground(-1.15,-3.35); D=huts.lone_door(R); group('props').put(D,(-1.15,-3.35,d-.02),rot('z',9)@rot('x',-3)); info['spots']['door']=[-1.15,-3.35,d]; info['spots']['people']=[[a_,b_,ground(a_,b_)] for a_,b_ in((-3.75,-2.75),(-3.2,-1.75),(-2.45,-1.15),(-1.75,-.75))]; info['spots']['child']=[-3.35,2.75,ground(-3.35,2.75)]
Q=V(6.0,2.05,BAL[2]); m=group('props'); pole=curve([Q+V(.25,-.15,-.8),Q+V(.12,-.05,1.2),Q+V(-.05,.05,2.35),Q+V(-.55,.35,2.75),Q+V(-1.05,.6,2.62)],22); pipe(m,'bark',pole,np.linspace(.085,.035,22),10,(1,.9),col=(0,.9,.6,.3)); END=pole[-1]; huts.rope(m,END,END-V(0,0,.42),0.,.012,4); ph=END-V(0,0,1.72); actors.coil_cord(m,END-V(0,0,.42),ph+V(0,0,.17),.0,84,.017); info['spots']['phone']=[float(v) for v in ph]
huts.lamp(m,BAL+V(1.5,2.66,1.42),1.5); pipe(m,'wood#trim',[BAL+V(1.5,2.72,.6),BAL+V(1.5,2.74,1.50),BAL+V(1.5,2.64,1.47)],[.03,.026,.018],8); warm(BAL+V(1.5,2.5,1.25),5.5,1.1)
lx=V(-2.62,2.35,ground(-2.62,2.35)); pipe(m,'wood#trim',curve([lx-V(0,0,.2),lx+V(.05,0,1.1),lx+V(.22,.05,1.62),lx+V(.46,.05,1.58)],12),np.linspace(.04,.02,12),8); huts.lamp(m,lx+V(.46,.05,1.57),1.4); warm(lx+V(.46,-.1,1.33),5.,1.)
for s,(x_,y_,k,yaw) in enumerate(((-1.75,.95,.32,20),(2.55,.35,.42,70),(-3.05,-2.3,.55,0),(2.75,-2.35,.62,130),(1.55,2.95,.30,40),(-.75,3.1,.26,10),(4.9,-1.2,.7,60))): group('props').put(stone.stone(s+1),(x_,y_,ground(x_,y_)+k*.18),rot('z',yaw)@rot('x',R.uniform(-15,15)),k,rename=lambda n:'stone')
log('props',S['props'].count())
# --- the far side: a natural bridge, its rail and the watchers, the moon on its wires
top=[]; 
for x_ in np.linspace(-6.5,6.5,14):
    best=None
    for y_ in np.linspace(29.5,36.5,29):
        p=V(x_,y_,13.)[None]
        for _ in range(120):
            v=float(wall.at(p)[0])
            if v<.03 or p[0,2]<0: break
            p[0,2]-=max(.03,v*.6)
        if best is None or p[0,2]>best[2]+.05: best=p[0].copy() # the ridge of the bridge
    top.append(best)
huts.rope_rail(group('props'),[q-V(0,.9,0) for q in top],R,1.05); info['spots']['watch']=[[float(v) for v in q] for q in top]
fb=huts.far_bridge(R,14.); a_,_=seat(-3.2,-70,.2); b_,_=seat(-3.2,70,.2); c=(a_+b_)/2; d_=b_-a_; group('props').put(fb,c+V(0,0,.0),rot('z',math.degrees(math.atan2(d_[1],d_[0]))),V(float(np.linalg.norm(d_))/14,1,1))
a_,_=seat(-13,-60,.2); b_,_=seat(-12,75,.2); c=(a_+b_)/2; d_=b_-a_; group('props').put(huts.far_bridge(R,14.),c,rot('z',math.degrees(math.atan2(d_[1],d_[0]))),V(float(np.linalg.norm(d_))/14,1,1))
MOON=V(1.3,36.5,17.6); group('moon').put(actors.moon(2.9),MOON,rot('z',2)@rot('x',-10)); m=group('props')
for dx,to in((-2.0,(-13,30,25)),(2.1,(13.5,31,24.5)),(-.5,(-12,26,21)),(1.2,(12.5,24,20.5))): huts.rope(m,MOON+V(dx,-.1,2.0),to,.5,.030,30)
for a_,b_,s in(((-9.5,11,9.5),(9.5,14,11),1.6),((-9,20,12),(10,17,9.5),1.9),((-8.6,8,7.5),(9,10,8.2),1.2)):
    P=huts.rope(m,a_,b_,s,.017,36)
    for k in range(4,33,5): 
        if R.random()<.75: huts.rope(m,P[k],P[k]-V(0,0,.25),0,.008,2); huts.lamp(m,P[k]-V(0,0,.24),1.25); warm(P[k]-V(0,0,.5),4.,.55)
log('far side')
# --- everything that grows, placed on the stone itself
def spots(mesh,mat,n,ok,seed):
    p,nn,_,c,_,t=mesh.flat()[mat]; g=np.random.default_rng(seed); ar=np.linalg.norm(np.cross(p[t[:,1]]-p[t[:,0]],p[t[:,2]]-p[t[:,0]]),axis=1); ce=p[t].mean(1); keep=ok(ce,nn[t[:,0]],c[t[:,0],3]).astype(F); w=ar*keep; i=g.choice(len(t),n,p=w/w.sum()); u=g.random((n,2)); f=u.sum(1)>1; u[f]=1-u[f]; a,b,c_=p[t[i,0]],p[t[i,1]],p[t[i,2]]; return a+(b-a)*u[:,:1]+(c_-a)*u[:,1:],nn[t[i,0]]
def scatter(name,kinds,P,N,size,lean=.5,sink=.02,gap=0.):
    kept=[]
    for p,n in zip(P,N):
        if gap and any((abs(p[0]-q[0])<gap and abs(p[1]-q[1])<gap and abs(p[2]-q[2])<gap) for q in kept): continue
        kept.append(p); group(name).put(kinds[R.integers(len(kinds))],p-n*sink,upto(unit(n*lean+V(0,0,1-lean)+V(*R.normal(size=3))*.08),R.uniform(0,360)),R.uniform(*size),R.random())
    return len(kept)
TR=lambda p:np.hypot(p[:,0]-TREE[0],p[:,1]-TREE[1])
def walk(x,y): # where feet go: nothing tall grows there
    a=((np.abs(x)<2.6)&(y>-2.6)&(y<2.9)); b=np.hypot((x-1.9)/2.6,(y-.6)/1.3)<1; c=np.hypot(x+1.2,y+2.4)<1.2; d=(np.abs(x-.5)<1.5)&(y>-4.4)&(y<0); return a|b|c|d # the last one is where the camera waits at the start
border=lambda p,n,m:(n[:,2]>.45)&(np.abs(p[:,2])<3.4)&(~walk(p[:,0],p[:,1]))&(np.abs(p[:,0])<8.5)&(p[:,1]>-6.6)&(p[:,2]>-1.6)&(TR(p)>1.0)
inside=lambda p,n,m:(n[:,2]>.6)&(np.abs(p[:,0])<6.8)&(p[:,1]>-5.)&(p[:,2]>-.9)&(p[:,2]<2.6)
big=[fern(R,s,f,15,l_,l) for s,f,l,l_ in((1.05,11,3,4),(.85,10,0,2),(1.25,9,3,4),(.65,11,0,2))]; log('ferns',[b.count() for b in big]); small=[fern(R,.42,8,10,2),fern(R,.34,7,9,2)]
broads=[broad(R,.42,9),broad(R,.55,8,'blade'),broad(R,.36,10,'round')]; tufts=[tuft(R,.20,30,.08),tuft(R,.30,26,.07),tuft(R,.14,34,.09)]; clov=[clover(R,.17,30,.026),clover(R,.13,22,.034)]; mush=[mushrooms(R,6,.10,.05,.10),mushrooms(R,4,.16,.075,.09),mushrooms(R,9,.06,.03,.09)]; pods=[lantern_plant(R,.55,5),lantern_plant(R,.42,4)]; ground_vine=[creeper(R,1.3,.05,.06,hang=False,wander=.35) for _ in range(3)]
P,N=spots(lm,'rock',150,border,1); print('big ferns',scatter('flora',big,P,N,(.7,1.25),.45,.03,.78)); P,N=spots(lm,'rock',210,border,2); print('broad',scatter('flora',broads,P,N,(.7,1.3),.5,.02,.42)); P,N=spots(lm,'rock',150,inside,3); print('small ferns',scatter('flora',small,P,N,(.6,1.1),.6,.01,.5) if 0 else scatter('flora',small,*[q[~walk(P[:,0],P[:,1])] for q in(P,N)],(.6,1.2),.6,.01,.35))
P,N=spots(lm,'rock',900,lambda p,n,m:inside(p,n,m)&(m>.35)&(noise(p*1.2,91)>-.15),4); print('tufts',scatter('flora',tufts,P,N,(.6,1.25),.6,.01)); P,N=spots(lm,'rock',560,lambda p,n,m:inside(p,n,m)&(noise(p*1.4,92)>.05),5); print('clover',scatter('flora',clov,P,N,(.7,1.3),.85,.004)); P,N=spots(lm,'rock',70,inside,6); print('mushrooms',scatter('flora',mush,P,N,(.6,1.3),.6,.01,.4)); P,N=spots(lm,'rock',46,border,7); k=len(group('flora').parts); n0=0
for p,n in zip(P,N):
    if n0<16 and all(math.dist(p,l['p'])>1.5 for l in lights if l.get('plant')): group('flora').put(pods[n0%2],p,upto(n*.3+V(0,0,.7),R.uniform(0,360)),R.uniform(.8,1.3),R.random()); lights.append(dict(p=[float(p[0]),float(p[1]),float(p[2]+.45)],c=(.20,1.,.80),r=2.6,i=.55,plant=1)); n0+=1
P,N=spots(lm,'rock',90,inside,8); scatter('flora',ground_vine,P,N,(.6,1.2),1.,-.005,.4)
for i in range(70): x_=R.uniform(-7,6.6); y_=float(stone.edge(x_))+R.uniform(-.25,.02); z_=ground(x_,y_); group('flora').put(creeper(R,R.uniform(.6,2.6),.07,.09,wander=.16,seg=3),(x_,y_+.12,z_+.02),rot('z',R.uniform(-60,60)))
log('rim flora',S['flora'].count())
lf=[fern(R,.95,7,8,1),fern(R,1.2,7,9,1),fern(R,.7,6,7,1)]; lb=[broad(R,.6,6),broad(R,.5,7,'blade')]; lc=[crown(R,.45,34,.26,seg=2),crown(R,.6,40,.30,seg=2)]
see=lambda p,n,m:(p[:,1]>5.)&(p[:,1]<37)&(np.abs(p[:,0])<17)&(((V(0,18.5,0)-p)*n).sum(1)>-3)
P,N=spots(wm,'wall',900,lambda p,n,m:see(p,n,m)&(n[:,2]>.35)&(p[:,2]>-16)&(p[:,2]<15),11); print('wall ferns',scatter('wallflora',lf,P,N,(.7,1.5),.5,.03,.7)); P,N=spots(wm,'wall',420,lambda p,n,m:see(p,n,m)&(n[:,2]>.2)&(p[:,2]>-12),12); print('wall broad',scatter('wallflora',lb,P,N,(.7,1.4),.6,.03,.6)); P,N=spots(wm,'wall',800,lambda p,n,m:see(p,n,m)&(n[:,2]>.1)&(noise(p*.35,93)>-.1)&(p[:,2]>-20),13); print('wall bushes',scatter('wallflora',lc,P,N,(.7,1.6),.8,.05,.5))
P,N=spots(lm,'rock',330,lambda p,n,m:(p[:,1]>5.2)&(n[:,2]>.25),14); scatter('wallflora',lf+lb,P,N,(.7,1.3),.5,.03,.5)
P,N=spots(wm,'wall',500,lambda p,n,m:see(p,n,m)&(n[:,2]<.25)&(p[:,2]>-14),15); [group('wallflora').put(creeper(R,R.uniform(.9,3.4),.17,.19,wander=.2,seg=2),p+n*.10,rot('z',R.uniform(0,360))) for p,n in zip(P,N)]
P,N=spots(wm,'wall',60,lambda p,n,m:see(p,n,m)&(n[:,2]>.3)&(p[:,2]>-30),16)
for i,(p,n) in enumerate(zip(P,N)):
    if i%2==0: group('wallflora').put(pods[i//2%2],p,upto(V(0,0,1),R.uniform(0,360)),R.uniform(1.6,2.8),R.random()); lights.append(dict(p=[float(p[0]),float(p[1]),float(p[2]+1.)],c=((.2,1.,.8),(.55,.30,1.))[i//2%3==0],r=6.,i=.7,plant=1))
log('wall flora',S['wallflora'].count())
# --- deep moss on the ground: the rock's own skin, many layers
p,n,_,c,_,t=lm.flat()['rock']; ce=p[t].mean(1); ok=(c[t,3].mean(1)>.30)&(np.abs(ce[:,0])<6.8)&(ce[:,1]>-5.2)&(ce[:,1]<4.6)&(ce[:,2]>-1.2)&(ce[:,2]<3.); u,inv=np.unique(t[ok],return_inverse=True); q,nq,ms=p[u],n[u],c[u,3]; L=(.055*ease(.30,.75,ms)*(.75+.45*noise(q*2.1,95))).astype(F)
for i in range(1,15): h=i/14; group('moss').add('fur#moss',q+nq*(L*h)[:,None],nq,inv.reshape(-1,3),q[:,:2]*3.2,np.stack([0*L,.45+.55*h+0*L,L/.12,.5+.5*noise(q*1.3,96)],1),(0,h))
log('moss',S['moss'].count()); S['land']=lm; S['wall']=wm
# --- open air: how much stands around every point, at three sizes
allp=np.concatenate([q[0] for n,g in S.items() if n!='moss' for L_ in g.parts.values() for q in L_])
def blocked(h,lo,hi,s,weight):
    N_=np.ceil((V(hi)-V(lo))/h).astype(int)+1; i=np.floor((allp-V(lo))/h).astype(int); ok=((i>=0)&(i<N_)).all(1); g=np.zeros(N_,F); i=i[ok]; np.add.at(g,(i[:,0],i[:,1],i[:,2]),1); X,Y,Z=np.meshgrid(*[V(lo)[k]+(np.arange(N_[k])+.5)*h for k in range(3)],indexing='ij'); q=np.stack([X.ravel(),Y.ravel(),Z.ravel()],1).astype(F); solid=np.concatenate([far(q[k:k+500000])<0 for k in range(0,len(q),500000)]).reshape(N_); g=np.maximum(np.clip(g*weight,0,.75),solid)
    for _ in range(s):
        for a in range(3): g=(np.roll(g,1,a)+2*g+np.roll(g,-1,a))*F(.25)
    C=Clay(lo,hi,h); C.lo=V(lo)+h*.5; C.n=N_; return lambda p:C.at(p,g)
B1=blocked(.16,(-9,-7,-4),(9,7,8),2,.05); B2=blocked(.45,(-21,-8,-34),(21,42,22),2,.02); B3=blocked(1.3,(-21,-8,-46),(21,42,24),2,.002); log('air')
for n,g in S.items():
    if n=='moon': continue
    for L_ in g.parts.values():
        for q in L_:
            p,nn,c=q[0],q[1],q[3]; near=((p>V(-8.8,-6.8,-3.8))&(p<V(8.8,6.8,7.8))).all(1); a=np.clip(1.25-1.15*B2(p+nn*.55),.18,1)*np.clip(1.25-1.05*B3(p+nn*1.8),.22,1); a[near]*=np.clip(1.2-1.0*B1(p[near]+nn[near]*.2),.2,1); c[:,1]*=np.clip(a,.10,1)
for n,g in S.items():
    big=dict(land=5.,wall=11.,wallflora=9.,huts=9.,flora=3.4,moss=3.4,props=9.,tree=99.,moon=99.)[n]; parts=g.split(big); info['groups'][n]=[]; [(m_.save(f'{OUT}/{n}_{k}.msh'),info['groups'][n].append(f'{n}_{k}')) for k,m_ in parts.items()]; log(n,g.count(),len(parts))
# --- the actors, each part around its own joint (stored as x, height, depth)
flip=lambda j:[float(j[0]),float(j[2]),float(j[1])]
def actor(n,P): info['actors'][n]={k:flip(j) for k,(m_,j) in P.items()}; [m_.save(f'{OUT}/{n}@{k}.msh') for k,(m_,j) in P.items()]
actor('hero',actors.hero()); actor('creature',actors.creature()); actors.phone().save(f'{OUT}/phone@body.msh')
for k in range(7): im=bpy.data.images.load(f'{DRAW}/p{k}f.png'); w,h=im.size; a=np.array(im.pixels[:],F).reshape(h,w,4)[::-1,:,3]; actors.paper(k,a,1.78).save(f'{OUT}/paper@{k}.msh')
# --- where one can stand
xs=np.arange(-8,8.01,.1); ys=np.arange(-7,6.01,.1); X,Y=np.meshgrid(xs,ys,indexing='ij'); g=grounds(X,Y).astype(F); gx,gy=np.gradient(g,.1); ok=(np.hypot(gx,gy)<1.15)&(np.abs(X)<6.)&(Y>-4.2)&(g>-.8)&(g<2.0)&(np.hypot(X-TREE[0],Y-TREE[1])>1.15)
for i,x_ in enumerate(xs): ok[i]&=ys<float(np.interp(x_,[q[0] for q in rp],[q[1] for q in rp]))-.26
for x_,y_,k in((-1.75,.95,.36),(2.55,.35,.46),(-3.05,-2.3,.6),(2.75,-2.35,.65),(4.9,-1.2,.75),(-1.15,-3.35,.5),(-2.62,2.35,.2)): ok&=np.hypot(X-x_,Y-y_)>k+.12
on=(X>BAL[0]+.12)&(X<BAL[0]+2.85)&(Y>BAL[1]-.25)&(Y<BAL[1]+2.42); g[on]=BAL[2]+.05; ok[on]=True; step=(X>BAL[0]-.3)&(X<BAL[0]+2.9)&(Y>BAL[1]-1.1)&(Y<=BAL[1]-.2); ok[step]=True; ok&=~((X<BAL[0]+.12)&(X>BAL[0]-.25)&(Y>BAL[1]+.0)&(Y<BAL[1]+2.6)); g[step]=np.maximum(g[step],BAL[2]+.05-np.abs(Y[step]-(BAL[1]-.2))*.6)
lo=V(-9,-7.5,-3); n3=(73,65,45); q=np.stack(np.meshgrid(*[lo[k]+np.arange(n3[k])*.25 for k in range(3)],indexing='ij'),-1).reshape(-1,3).astype(F); sd=np.concatenate([far(q[i:i+100000]) for i in range(0,len(q),100000)])
for (a_,ra),(b_,rb) in zip(TRUNK,TRUNK[1:]): e_=b_-a_; t_=np.clip(((q-a_)@e_)/float(e_@e_),0,1); sd=np.minimum(sd,np.linalg.norm(q-a_-e_*t_[:,None],axis=1)-(ra+(rb-ra)*t_))
sd.astype('<f2').tofile(f'{OUT}/solid.bin'); info['solid']=dict(lo=[float(v) for v in lo],n=list(n3),step=.25); info['walk']=dict(x0=-8,y0=-7,step=.1,nx=len(xs),ny=len(ys)); g.astype('<f4').tofile(f'{OUT}/walk_height.bin'); ok.astype(np.uint8).tofile(f'{OUT}/walk_ok.bin'); info['spots']['tree']=[float(v) for v in TREE]; info['spots']['moon']=[float(v) for v in MOON]; json.dump(info,open(f'{OUT}/rim.json','w'),indent=0); log('all',sum(g_.count() for g_ in S.values()),'lights',len(lights))
