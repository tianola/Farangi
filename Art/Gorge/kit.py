# Everything that is repeated in the gorge: grass, ferns, flowers, stones, crags, roots, trees. Each shape is written three times,
# full for near the eye, light for the middle, a few triangles for afar. blender -b --factory-startup -P Art/Gorge/kit.py -- <out> [only]
import sys,os,json,time
H_=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,os.path.join(H_,'..','Rim'))
from clay import *; from plants import *; import wood,stone
A=sys.argv[sys.argv.index('--')+1:]; OUT=A[0]; ONLY=A[1].split(',') if len(A)>1 else None; os.makedirs(OUT,exist_ok=True); T0=time.time(); BOOK=f'{OUT}/kit.json'; INFO=json.load(open(BOOK)) if ONLY and os.path.exists(BOOK) else {}
def write(kind,k,levels):
    row=[]
    for i,m in enumerate(levels): m.join(); m.save(f'{OUT}/{kind}_{k}_{i}.msh'); row.append(m.count())
    lo,hi=levels[0].bounds(); INFO[f'{kind}_{k}']=dict(tris=row,lo=[float(v) for v in lo],hi=[float(v) for v in hi]); print(f'[{time.time()-T0:6.1f}] {kind} {k}',row,flush=True)
def wants(kind): return ONLY is None or kind in ONLY

def chips(m,mat,P,D,U,L,W,sway,air,tip,through,seed,N=None):
    """Many small leaves at once, two triangles each, bent a little along the vein."""
    P=np.asarray(P,F); n=len(P); D=unit(D); S=unit(np.cross(D,U)); up=np.cross(S,D); L=np.broadcast_to(np.asarray(L,F),(n,))[:,None]; W=np.broadcast_to(np.asarray(W,F),(n,))[:,None]
    q=np.stack([P,P+D*L*.45-S*W*.5+up*W*.12,P+D*L-up*L*.12,P+D*L*.45+S*W*.5+up*W*.12],1).reshape(-1,3); nn=np.repeat(up if N is None else unit(N),4,0); i=np.arange(n)[:,None]*4; t=np.concatenate([i+[[0,1,2]],i+[[0,2,3]]])
    f=lambda v:np.broadcast_to(np.asarray(v,F),(n,)); c=np.stack([np.repeat(f(sway),4),np.repeat(f(air),4),np.clip(np.stack([f(tip)-.35,f(tip),f(tip)+.25,f(tip)],1),0,1).ravel(),np.repeat(f(through),4)],1); m.add(mat,q,nn,t,np.tile(np.array([[.5,0],[0,.45],[.5,1],[1,.45]],F),(n,1)),c,np.stack([np.repeat(f(seed),4),np.zeros(n*4)],1)); return m
def cushion(rng,r,n,size,squash=.7,mat='crown'):
    m=Mesh(); d=unit(rng.normal(size=(n,3))); d[:,2]=np.where(d[:,2]<-.5,-d[:,2],d[:,2]); k=rng.uniform(.70,1.04,n); p=d*V(1,1,squash)*r*k[:,None]; g=unit(rng.normal(size=(n,3))*.55+d*.55+V(0,0,-.55)); z=size*rng.uniform(.7,1.25,n); top=np.clip((d[:,2]+.4)*.6,0,1)
    return chips(m,mat,p,g,d+V(0,0,.5),z,z*.86,.33,(.35+.65*ease(.7,1.,k)),.3+.7*top,.5+.5*ease(.7,1.,k),rng.random(n)*.5+rng.random()*.5,unit(g*.1+d/V(1,1,squash)*.8+V(0,0,.2)))
def blades(rng,h,n,spread,parts,wide,lean=(.15,.75),mat='grass',heads=0.):
    m=Mesh(); a=rng.uniform(0,6.283,n); r=spread*np.sqrt(rng.random(n)); L=h*rng.uniform(.5,1.15,n); le=rng.uniform(*lean,n); w=L*.035*wide+.0025*wide; t=np.linspace(0,1,parts+1); y=(L*le)[:,None]*t**1.8; z=L[:,None]*(t-.22*le[:,None]*t**2.4); W=w[:,None]*(1-t**1.6)+.0004; q=parts+1
    P=np.concatenate([np.stack([-W,y,z],2),np.stack([W,y,z],2)],1); face=a+rng.uniform(-1,1,n); c,s=np.cos(face)[:,None],np.sin(face)[:,None]; P=np.stack([P[...,0]*c-P[...,1]*s,P[...,0]*s+P[...,1]*c,P[...,2]],2); P[...,0]+=(r*np.cos(a))[:,None]; P[...,1]+=(r*np.sin(a))[:,None]
    N=np.stack([-s*.0+s*.45,-c*.45,np.ones_like(c)],2); N=unit(np.repeat(N,2*q,1)); j=np.arange(parts); T=np.concatenate([np.stack([j,j+q,j+q+1],1),np.stack([j,j+q+1,j+1],1)]); T=(T[None]+(np.arange(n)*2*q)[:,None,None]).reshape(-1,3); tt=np.tile(t,2)[None].repeat(n,0)
    col=np.stack([tt**2*.55,.35+.65*tt,tt,.5+.5*tt],2).reshape(-1,4); m.add(mat,P.reshape(-1,3),N.reshape(-1,3),T,np.stack([np.repeat([0,1],q)[None].repeat(n,0),tt],2).reshape(-1,2),col,np.stack([np.repeat(rng.random(n),2*q),np.zeros(n*2*q)],1))
    if heads: # ears of seed on the longest ones
        k=np.argsort(-L)[:max(1,int(n*heads))]; e=P[k][:,parts]; b=P[k][:,parts-1]; d=unit(e-b); reps=5 if parts>2 else 2
        for i in range(reps): f=rng.normal(size=(len(k),3))*.5; chips(m,'straw',e-d*(i*.018/ (reps/5)),d+f,V(0,0,1)+f*.3,.035*5/reps**.8*.6,.013*5/reps**.8,.55,1.,.9,.8,rng.random(len(k)))
    return m
def soft(m,k): # sway for everything that hangs or stands free
    for L in m.parts.values():
        for q in L: q[3][:,0]*=k
    return m

R=lambda s:np.random.default_rng(s)
if wants('grass'):
    for k,(h,n,sp,le,hd) in enumerate(((.17,30,.15,(.2,.9),0),(.30,26,.13,(.15,.7),0),(.44,22,.12,(.1,.55),.35),(.24,34,.20,(.4,1.2),0))): write('grass',k,[blades(R(k),h,n,sp,4,1.,le,heads=hd),blades(R(k),h,max(8,n//3),sp,2,1.9,le,heads=hd*.6),blades(R(k),h,5,sp*1.2,1,4.2,le)])
if wants('clover'):
    for k in range(2):
        def cl(n,s,seg): return clover(R(k),.20,n,s) if seg else None
        r=R(40+k); n=22; a=np.arange(n)*2.39996; q=np.sqrt((np.arange(n)+.5)/n)*.2; P=np.stack([q*np.cos(a),q*np.sin(a),r.uniform(.03,.07,n)],1); low=lambda n_,s:chips(Mesh(),'clover',P[:n_],np.stack([np.cos(a*3),np.sin(a*3),0*a+.1],1)[:n_],np.tile(V(0,0,1),(n_,1)),s,s*.95,.08,.9,.6,.6,r.random(n_)); write('clover',k,[clover(R(40+k),.20,30,.030),low(22,.06),low(9,.11)])
def fronds(r,s,n,per,wide=.21):
    """A fern of small two-sided leaflets along bent ribs."""
    m=Mesh()
    for i in range(n):
        y=i*2.39996+r.uniform(-.2,.2); k=s*r.uniform(.72,1.08)*(1 if i<n*.7 else .65); rise=math.radians((56 if i<n*.7 else 78)+r.uniform(-8,8)); bend=math.radians(92+r.uniform(-18,25)); t=np.linspace(0,1,per+1); an=rise-bend*t**1.25; q=np.concatenate([[0],np.cumsum(np.cos(an[:-1]))])/per*k; z=np.concatenate([[0],np.cumsum(np.sin(an[:-1]))])/per*k+.01; d=V(math.cos(y),math.sin(y),0); P=d*q[:,None]+V(0,0,1)*z[:,None]; T=unit(np.gradient(P,axis=0)); sd=r.random(); o=np.linspace(0,per,max(4,per//3)).astype(int)
        if per>5: pipe(m,'stem',P[o],.0085*k*(1-.85*t[o])+.0012,3,col=np.stack([t[o]**2*.5,.5+.5*t[o],t[o],0*o],1),caps=False,ext=(sd,0))
        j=np.arange(1,per); u=t[j]; w=s*wide*np.sin(np.pi*np.minimum(1,.1+u*.9)**.72)**.85*(k/s)
        for e in(-1,1): S=unit(np.cross(T[j],V(0,0,1)))*e; chips(m,'fern',P[j],S+T[j]*(.35+.5*u)[:,None]+V(0,0,-.14),V(0,0,1)+0*S,w,np.maximum(.012,k/per*1.55*(1-.3*u)),u*u*.5+.05,.45+.5*u,.25+.7*u,.8,sd)
        chips(m,'fern',P[-2:-1],T[-1:],V(0,0,1)[None],k/per*2,k/per*1.2,.55,1.,1.,.9,sd)
    return m
if wants('fern'):
    for k,(s,f,p) in enumerate(((.55,11,17),(.85,11,20),(1.15,9,22),(.38,9,13))):
        def full(): m=fronds(R(10+k),s,f,p); r=R(100+k); [coil(m,r,s*r.uniform(.25,.5),r.uniform(0,360)) for _ in range(2)]; return m
        write('fern',k,[full(),fronds(R(10+k),s,max(6,f-3),8,.23),fronds(R(10+k),s,5,4,.25)])
if wants('broad'):
    for k,(s,n,sh) in enumerate(((.42,9,'heart'),(.62,8,'blade'),(.30,11,'round'))):
        r=R(20+k); a=np.arange(n)*2.39996; o=s*(.12+.5*np.arange(n)/n); hi=s*(1.05-.5*np.arange(n)/n); d=np.stack([np.cos(a),np.sin(a),0*a],1); low=chips(Mesh(),'broad',d*o[:,None]+V(0,0,1)*hi[:,None],d+V(0,0,-.45),np.tile(V(0,0,1),(n,1)),s*.78,s*.55,.4,.85,.6,.8,r.random(n)); full=broad(R(20+k),s,n,sh); write('broad',k,[full,low,low])
def flower(r,k,parts):
    """Our own: a thin stalk with a head of folded paper petals, white, violet or a low yellow star."""
    m=Mesh(); mat=('petal#white','petal#violet','petal#yellow')[k]; n=(5,6,7)[k] if parts else 4; hi=(.34,.46,.13)[k]
    for i in range(n):
        a=r.uniform(0,6.28); o=r.uniform(.02,.13); h=hi*r.uniform(.6,1.15); b=V(math.cos(a)*o,math.sin(a)*o,0); top=b*1.9+V(0,0,h); s=r.random()
        if parts: pipe(m,'stem',curve([b*.4,b+V(0,0,h*.55),top],6),.0035,4,col=np.stack([np.linspace(0,.5,6)**1.,np.linspace(.5,1,6),np.linspace(.2,.8,6),0*np.linspace(0,1,6)],1),caps=False,ext=(s,0))
        up=unit(b*2.5+V(0,0,(.7,.25,1.6)[k])); e=unit(np.cross(up,V(.3,1,.1))); f=np.cross(up,e)
        heads=[(top,1.)] if k!=1 else [(top-V(0,0,.035*j),1-.10*j) for j in range(6 if parts else 2)]
        for q,z in heads:
            c=7 if parts==2 else 5 if parts else 3; w=np.arange(c)*6.283/c+s*9; d=e*np.cos(w)[:,None]+f*np.sin(w)[:,None]+up*(.45,.15,.35)[k]; size=(.040,.026,.026)[k]*z*(1 if parts==2 else 1.35 if parts else 2.4); chips(m,mat,np.repeat(q[None],c,0),d,np.repeat(up[None],c,0),size,size*.62,.5,1.,.65,.9,s)
        if parts: x=np.repeat(top[None],3,0); chips(m,'straw',x,r.normal(size=(3,3))*.5+up,V(1,.2,.1)+0*x,.014,.012,.5,1.,.9,.5,s)
    if parts==2:
        for i in range(5): a=r.uniform(0,6.28); leaf(m,'broad',hi*.42,hi*.10,(0,0,.005),aim(V(math.cos(a),math.sin(a),.8)),r,'blade',.4,.2,3,(0,.2))
    return m
if wants('flower'):
    for k in range(3): write('flower',k,[flower(R(50+k),k,2),flower(R(50+k),k,1),flower(R(50+k),k,0)])
if wants('mushroom'):
    for k,(n,h,r) in enumerate(((7,.11,.05),(4,.22,.10))):
        a=mushrooms(R(60+k),n,h,r,.12+.05*k); q=R(60+k); c=q.uniform(-.1,.1,(n,2)); low=Mesh(); [lathe(low,'cap',[(r,h*.8),(r*.75,h*1.02),(.001,h*1.1)],6,(x,y,0)) for x,y in c]; write('mushroom',k,[a,low,low])
if wants('lantern'):
    m=lantern_plant(R(70),.6,5); r=R(70); low=Mesh(); [lathe(low,'glow',[(.001,0),(.05,-.07),(.001,-.15)],5,(r.uniform(-.2,.2),r.uniform(-.2,.2),r.uniform(.35,.6))) for _ in range(5)]; write('lantern',0,[m,low,low])
if wants('bush'):
    for k,(r_,n,sq,mat) in enumerate(((.5,3,.75,'crown'),(.7,4,.6,'creeper'))):
        def bush(per,size):
            r=R(80+k); m=Mesh()
            for i in range(n): a=i*2.4; m.put(cushion(r,r_*r.uniform(.6,1.),per,size,sq,mat),(math.cos(a)*r_*.65*(i>0),math.sin(a)*r_*.65*(i>0),r_*sq*.55))
            return soft(m,.5)
        write('bush',k,[bush(150,.10),bush(45,.19),bush(14,.36)])
def low_rock(seed,h,mat): m=stone.stone(seed,h); return Mesh().put(m,rename=lambda n:mat)
if wants('stone'):
    for k in range(4): write('stone',k,[low_rock(k+1,.085,'stone'),low_rock(k+1,.18,'stone'),low_rock(k+1,.36,'stone')])
def crag(k,h):
    """A piece of cliff: flat broken blocks piled on each other, each with a level top. The wall it grows from is behind it, at y = 0."""
    r=np.random.default_rng(300+k); lo,hi=V(-2.7,-1.,-2.7),V(2.7,2.3,2.3); c=Clay(lo,hi,h); X,Y,Z=c.grid(); d=np.full(c.n,9.,F); z=-2.3; blocks=[]
    while z<1.5: e=r.uniform(.38,.80); blocks+= [(r.uniform(-1.5,1.5)*(.35+.65*(i>0)),z+e+r.uniform(-.1,.1),r.uniform(.7,1.6)*(1. if i==0 else .7),r.uniform(.55,1.35)*(1 if z>-1.2 else .75),e*1.12) for i in range(2+(r.random()<.5))]; z+=e*1.75
    for x,zz,a,b,e in blocks:
        t=math.radians(r.uniform(-24,24)); ca,sa=math.cos(t),math.sin(t); lean=r.uniform(-.10,.10,2); x0,y0,z0=X-x,Y,Z-zz; u=ca*x0+sa*y0; w=-sa*x0+ca*y0; v=z0+lean[0]*x0+lean[1]*y0; g=np.maximum(np.maximum(np.abs(u)-a,np.abs(w)-b),np.abs(v)-e)
        for _ in range(5): # corners broken off
            n=unit(V(r.uniform(-1,1),r.uniform(.2,1),r.uniform(-.9,.5))); far=a*abs(n[0])+b*abs(n[1])+e*abs(n[2]); g=np.maximum(g,n[0]*u+n[1]*w+n[2]*v-far*r.uniform(.62,.86))
        d=smin(d,g,.05)
    c.d=d.astype(F); c.shape(lambda p:-.055*facets(p,(.55,.55,.30),k*3+2,22.,.8)-.022*fbm(p*3.1,k),.5); p,n,e,t=c.mesh(2); air=np.clip(.80+e*1.1+.12*n[:,2],.25,1); back=ease(-.6,.4,p[:,1]); m=Mesh().add('wall',p,n,t,p[:,:2]*.4,np.stack([0*air,air*(.55+.45*back),np.clip(.5+.85*e,0,1),ease(.55,.95,n[:,2]+.25*noise(p*1.1,k))],1),(0,0)); return m
if wants('crag'):
    for k in range(6): write('crag',k,[crag(k,.085),crag(k,.18),crag(k,.38)])
if wants('vine'):
    for k,L in enumerate((1.1,2.2,3.8,5.5)):
        def vine(gap,size,seg):
            r=R(90+k); m=Mesh()
            for i in range(3): m.put(creeper(r,L*r.uniform(.55,1.),gap,size,wander=.14,seg=seg,flower=.03 if seg>2 else 0),(r.uniform(-.25,.25),r.uniform(-.02,.08),0),rot('z',r.uniform(0,360)))
            return m
        def far(n,s):
            r=R(90+k); z=r.random(n)**1.2; P=np.stack([r.uniform(-.25,.25,n),r.uniform(0,.12,n),-z*L*.9],1); return chips(Mesh(),'creeper',P,V(0,.4,-1.)+r.normal(size=(n,3))*.3,V(0,1,.3)+0*P,s,s*.8,z*z*.8,.85,.65,.8,r.random(n))
        write('vine',k,[vine(.075,.095,2),far(int(16*L),.17),far(int(6*L),.30)])
if wants('root'):
    for k in range(3):
        def root(n,side):
            r=R(110+k); m=Mesh()
            for i in range(5):
                L=r.uniform(1.4,3.6); x=r.uniform(-.8,.8); w=r.uniform(-.5,.5,4); P=curve([V(x*.6,-.4,.15),V(x,.12,-.1),V(x+w[0],.16,-L*.4),V(x+w[1],.08,-L*.75),V(x+w[2],.0,-L)],n); t=np.linspace(0,1,n); rr=r.uniform(.05,.12)*(1-.8*t)+.012; pipe(m,'bark',P,rr,side,(1,.8),col=np.stack([0*t,.8+0*t,.6+0*t,.3+0*t],1),shape=lambda a:1+.12*np.sin(a*3+i))
            return m
        write('root',k,[root(22,8),root(9,5),root(5,3)])

# --- trees: the same clay at three grains, with cushions of leaves of three finenesses
LEVEL=((.06,95,.17),(.15,60,.21),(.17,16,.42))
def light_limbs(limbs,side,n):
    m=Mesh()
    for P,r in limbs: i=np.linspace(0,len(P)-1,n).astype(int); t=np.linspace(0,1,n); pipe(m,'bark',P[i],np.asarray(r)[i]*1.25,side,(1,.9),col=np.stack([0*t,.8+0*t,.55+0*t,.3+0*t],1),caps=False)
    return m
def whole(make,crown_at,lv,**kw):
    h,n,size=LEVEL[lv]; trunk,limbs=make(h); m=Mesh(); m.put(trunk if lv<2 else light_limbs(limbs,4,6)); crown_at(m,limbs,lv,n,size); return m
def leafy(seed,every,scale,tail,r_=.62,squash=.7,lift=.12):
    def f(m,limbs,lv,n,size):
        r=R(seed); C=[cushion(r,r_,n,size,squash) for _ in range(4)]; step=every if lv<2 else every*2
        for P,q in limbs:
            for i in list(range(int(len(P)*(1-tail)),len(P),step))+[len(P)-1]: m.put(C[r.integers(4)],P[i]+V(r.uniform(-.25,.25),r.uniform(-.25,.25),lift+r.uniform(-.1,.25)),rot('z',r.uniform(0,360)),r.uniform(*scale)*(1.25 if lv==2 else 1),r.random())
    return f
def pine(h):
    """Tall and leaning, with flat clouds of needles on its arms."""
    r=R(7); T=wood.Tree((-3.4,-3.4,-1.),(3.8,3.4,10.6),h); up=T.bundle([(0,0,-.5),(.1,0,1.2),(-.25,.15,3.2),(.25,.2,5.4),(.9,.0,7.6),(1.2,.1,9.6)],[.52,.36,.30,.24,.17,.07],r,7,.7,60,.05); L=[]
    for i,(z,a,l) in enumerate(((22,20,2.7),(27,170,2.4),(33,280,2.2),(38,75,2.1),(43,200,1.9),(48,330,1.6),(53,120,1.2))): q=up[0][z]; d=V(math.cos(math.radians(a)),math.sin(math.radians(a)),0); L.append(T.bundle([q,q+d*l*.35+V(0,0,.12),q+d*l*.7-V(0,0,.05),q+d*l+V(0,0,.22)],[.12,.09,.06,.025],r,4,.8,20,.04))
    for a in (10,95,190,285): d=V(math.cos(math.radians(a)),math.sin(math.radians(a)),0); T.bundle([(0,0,.5),d*.6+V(0,0,.12),d*1.4-V(0,0,.25)],[.24,.16,.05],r,4,.7,16,.05)
    return T.mesh(rough=1.2),L+[(up[0][30:],up[1][30:])]
def willow(h):
    """Low and wide; long threads of leaves hang from its arms."""
    r=R(8); T=wood.Tree((-3.6,-3.6,-1.),(3.6,3.6,6.8),h); up=T.bundle([(0,0,-.5),(.15,-.1,.9),(-.3,.1,2.2),(.1,.2,3.6)],[.75,.55,.46,.34],r,9,1.,40,.06); L=[]
    for i in range(7): a=i*.9+r.uniform(-.2,.2); d=V(math.cos(a),math.sin(a),0); l=r.uniform(1.8,2.9); q=up[0][28+i%3*5]; L.append(T.bundle([q,q+d*l*.3+V(0,0,1.1),q+d*l*.7+V(0,0,1.7),q+d*l+V(0,0,1.35)],[.22,.16,.10,.03],r,5,.8,24,.045))
    for a in range(0,360,60): d=V(math.cos(math.radians(a)),math.sin(math.radians(a)),0); T.bundle([(0,0,.6),d*.7+V(0,0,.15),d*1.7-V(0,0,.3)],[.3,.2,.05],r,5,.7,18,.05)
    return T.mesh(),L
def threads(m,limbs,lv,n,size):
    r=R(88); leafy(89,5,(.55,.9),.6,squash=.55)(m,limbs,lv,int(n*.75),size); per=(26,10,5)[lv]
    for P,q in limbs:
        for i in range(8,len(P),1 if lv<2 else 2):
            for _ in range(2):
                L=r.uniform(1.1,3.); z=(np.arange(per)+r.random(per))/per; b=P[i]+V(r.uniform(-.3,.3),r.uniform(-.3,.3),0); w=r.uniform(-.15,.15,2); X=b+np.stack([w[0]*z**2,w[1]*z**2,-z*L],1); D=r.normal(size=(per,3))*.45+V(0,0,-1.); s=(.16,.30,.55)[lv]; chips(m,'willow',X,D,r.normal(size=(per,3))+V(0,0,.2),s,s*.26*(1+lv*.25),z*.9,.6+.4*z,.35+.5*z,.9,r.random())
def slim(h):
    """Three thin stems from one root."""
    r=R(9); T=wood.Tree((-2.2,-2.2,-.8),(2.2,2.2,7.2),min(h,.07)); L=[]
    for i in range(3): a=i*2.1+.4; d=V(math.cos(a),math.sin(a),0); l=r.uniform(.6,1.4); z=r.uniform(5.,6.7); P=T.bundle([d*.05-V(0,0,.4),d*.2+V(0,0,z*.3),d*(.2+l*.5)+V(0,0,z*.65),d*l+V(0,0,z)],[.17,.12,.085,.025],r,4,.8,34,.03); L.append(P); [L.append(T.bundle([P[0][k],P[0][k]+V(r.uniform(-.5,.5),r.uniform(-.5,.5),.35),P[0][k]+V(r.uniform(-1,1),r.uniform(-1,1),.6)],[.05,.04,.015],r,2,.6,10,.02)) for k in (18,23,28)]
    return T.mesh(rough=.6),L
def snag(h):
    """Dead, hollow and mossy; what grows on it is alive."""
    r=R(11); T=wood.Tree((-2.6,-2.6,-1.),(2.8,2.6,6.4),h); up=T.bundle([(0,0,-.5),(-.1,0,.8),(.25,.1,2.2),(.05,-.1,3.7),(.5,-.2,5.2)],[.7,.5,.42,.32,.10],r,8,1.2,46,.05); L=[up]
    for z,a,l in ((24,30,1.9),(30,200,1.6),(36,110,1.1)): q=up[0][z]; d=V(math.cos(math.radians(a)),math.sin(math.radians(a)),.35); L.append(T.bundle([q,q+d*l*.4,q+d*l*.75+V(0,0,.35),q+d*l+V(.2,0,.3)],[.17,.12,.07,.015],r,4,1.,18,.04))
    for a in (0,80,150,230,300): d=V(math.cos(math.radians(a)),math.sin(math.radians(a)),0); T.bundle([(0,0,.5),d*.6+V(0,0,.12),d*1.5-V(0,0,.3)],[.28,.18,.05],r,4,.7,16,.05)
    T.knot((.1,-.4,1.6),(.1,-1,.1),.2); return T.mesh(rough=1.6),L
def drape(m,limbs,lv,n,size):
    r=R(77)
    if lv==0: m.put(bracket(r,5,.17),(.12,.36,1.2)); m.put(bracket(r,4,.13),(-.3,.0,2.4),rot('z',95))
    for P,q in limbs[1:]:
        for i in range(4,len(P),3): L=r.uniform(.5,1.6); c=(18,8,3)[lv]; z=(np.arange(c)+r.random(c))/c; s=(.09,.16,.32)[lv]; chips(m,'creeper',P[i]+np.stack([.05*np.sin(z*9),.05*np.cos(z*7),-z*L],1),r.normal(size=(c,3))*.6+V(0,0,-.8),r.normal(size=(c,3))*.4+V(0,0,1.),s,s*.85,z*.8,.85,.4+.5*z,.8,r.random())
for k,(make,crowns) in enumerate(((lambda h:wood.old_tree(5,h),leafy(5,4,(.6,1.15),.42)),(pine,leafy(6,3,(.75,1.25),.62,.72,.30,.10)),(willow,threads),(slim,leafy(9,4,(.5,.85),.55,.55,.8)),(snag,drape))):
    if wants('tree') and (len(A)<3 or str(k) in A[2]): write('tree',k,[whole(make,crowns,lv) for lv in range(3)])
if wants('ledgetree'):
    for k in range(3): write('ledgetree',k,[whole(lambda h:wood.side_tree(3+k,h),leafy(30+k,5,(.55,1.),.5,.66,.62,.14),lv) for lv in range(3)])
json.dump(INFO,open(BOOK,'w'),indent=1); print('all',round(time.time()-T0),'s')
