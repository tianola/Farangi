# Crooked wooden houses on the walls, the hanging balcony, rope rails, the bridge far away, the door with no house.
from clay import *
from plants import *
def shingle(m,p,x,up,L,W,r,moss): board(m,'shingle',(L,W,.022),p,np.stack([up,-x,np.cross(up,-x)],1),r,.3,2.2,1,moss=moss,ao=r.uniform(.7,1.))
def roof(m,a,b,c,d,r,row=.24,wide=.17,moss=.6):
    """Rows of split shingles from the eave a-b up to the ridge d-c."""
    a,b,c,d=map(V,(a,b,c,d)); H=float(np.linalg.norm(d-a)); n=max(2,int(H/row)); nr=unit(np.cross(b-a,d-a)); grid(m,'wood#dark',lambda u,v:((1-v)[:,None]*(a+(b-a)*u[:,None])+v[:,None]*(d+(c-d)*u[:,None]))-nr*.03,2,2,two=True,col=(0,.3,.5,0))
    for i in range(n+1):
        q=min(1,(i+.15)/n); s,e=a+(d-a)*q,b+(c-b)*q; L=float(np.linalg.norm(e-s)); x=unit(e-s); k=0
        while k<L-.04:
            w=min(wide*r.uniform(.65,1.35),L-k); up=unit(unit(d-a)+x*r.uniform(-.05,.05)+nr*r.uniform(.02,.12)*-1); shingle(m,s+x*(k+w/2)+nr*(.012+.022*(i%2)+r.uniform(0,.012))-up*r.uniform(-.02,.05),x,up,row*1.75,w*.94,r,moss*r.uniform(.2,1.4)); k+=w
def planks(m,a,b,z0,z1,out,r,holes=(),w=.17,mat='wood',th=.045):
    """A wall of upright boards from a to b (seen from outside), with openings (from,to,low,high) measured along it. z1 may be a function of the distance."""
    a,b=V(a),V(b); L=float(np.linalg.norm(b-a)); x=unit(b-a); n=V(out); k=0
    while k<L-.02:
        q=min(w*r.uniform(.75,1.3),L-k); mid=k+q/2; top=z1(mid) if callable(z1) else z1; cuts=[(z0-r.uniform(0,.06),top)]
        for h0,h1,l,u in holes:
            if h0-.03<mid<h1+.03: cuts=[c for s,e in cuts for c in((s,min(e,l)),(max(s,u),e)) if c[1]-c[0]>.05]
        for s,e in cuts: board(m,mat,(e-s,q*.965,th),a+x*mid+V(0,0,(s+e)/2)+n*(th/2+r.uniform(-.008,.012)),np.stack([V(0,0,1),-x,np.cross(V(0,0,1),-x)],1),r,.2,1.2,3,moss=.55*max(0,1-(s-z0)*1.4)*r.uniform(.2,1),ao=r.uniform(.78,1))
        c=a+x*mid; y=n*-.045; grid(m,'wood#dark',lambda u,v:c+y+x*((u-.5)*q*1.3)[:,None]+V(0,0,1)*(z0+(top-z0)*v)[:,None],1,1,two=True,col=(0,.35,.5,0)); k+=q
def window(m,c,x,n,w,h,r,lit=True,arch=.0,shut=True):
    c,x,n=V(c),V(x),V(n); z=V(0,0,1); q=lambda u,v,o:c+x*u+z*v+n*o; e=(r.random(),0); grid(m,'warm' if lit else 'pane',lambda u,v:c+x*((u-.5)*w)[:,None]+z*((v-.5)*h)[:,None]-n*.02,1,1,ext=e)
    f=lambda a,b,t,d:between(m,'wood#trim',a,b,t,d,rng=r,bevel=.25,seg=3)
    f(q(-w/2-.09,-h/2-.03,.07),q(w/2+.09,-h/2-.03,.07),.15,.07); f(q(-w/2-.07,h/2+.04,.065),q(w/2+.07,h/2+.04,.065),.08,.10); f(q(-w/2-.03,-h/2,.055),q(-w/2-.03,h/2,.055),.08,.08); f(q(w/2+.03,-h/2,.055),q(w/2+.03,h/2,.055),.08,.08); f(q(0,-h/2,.03),q(0,h/2,.03),.035,.04); f(q(-w/2,.06*h,.03),q(w/2,.06*h,.03),.035,.04)
    if shut:
        for s in(-1,1):
            a=math.radians(r.uniform(12,55)); d=x*s*math.cos(a)+n*math.sin(a); o=q(s*(w/2+.07),0,.09)
            for i in range(3): between(m,'wood#shutter',o+d*(.045+i*w*.165)-z*h*.5,o+d*(.045+i*w*.165)+z*h*.5,w*.155,.022,side=d,rng=r,bevel=.3,seg=3)
            for v in(-.32,.32): between(m,'wood#trim',o+z*h*v+np.cross(d,z)*.022,o+d*w*.5+z*h*v+np.cross(d,z)*.022,.05,.02,side=z,rng=r,seg=2)
def rail(m,pts,r,h=.85,gap=.32,moss=.4):
    pts=[V(p) for p in pts]
    for a,b in zip(pts,pts[1:]):
        L=float(np.linalg.norm(b-a)); n=max(1,round(L/gap))
        for i in range(n+1): p=a+(b-a)*(i/n); between(m,'wood#trim',p-V(0,0,.05),p+V(r.uniform(-.03,.03),r.uniform(-.03,.03),h),.05,.05,rng=r,bevel=.3,seg=3)
        between(m,'wood#trim',a+V(0,0,h),b+V(0,0,h),.08,.06,rng=r,bevel=.3,moss=moss); between(m,'wood#trim',a+V(0,0,h*.45),b+V(0,0,h*.45),.05,.04,rng=r,bevel=.3)
def lamp(m,at,size=1.):
    """A small storm lamp hanging from its ring."""
    s=size; a=V(at); z=lambda v:a+V(0,0,v*s); lathe(m,'iron',[(.001,-.055*s),(.02*s,-.06*s),(.06*s,-.095*s),(.075*s,-.10*s),(.07*s,-.108*s),(.001,-.108*s)][::-1],14,a); lathe(m,'warm',[(.001,-.255*s),(.042*s,-.25*s),(.052*s,-.20*s),(.05*s,-.15*s),(.034*s,-.108*s)],14,a,ext=(.5,1)); lathe(m,'iron',[(.001,-.305*s),(.058*s,-.302*s),(.064*s,-.285*s),(.05*s,-.262*s),(.046*s,-.25*s)],14,a)
    for k in range(4): d=V(math.cos(k*1.5708),math.sin(k*1.5708),0)*.062*s; pipe(m,'iron',[z(-.28)+d*.95,z(-.18)+d*1.08,z(-.10)+d],.0042*s,5)
    pipe(m,'iron',[a+V(math.cos(t)*.022*s,0,-.034*s+math.sin(t)*.022*s) for t in np.linspace(0,6.283,13)],.0035*s,5)
def hut(seed,W=2.5,D=2.2,H=2.1,deck=1.,lean=.10,tall=1.25,lit=(1,1)):
    """Front looks along -y and stands at y=0; the back goes into the rock. The door side has a deck."""
    r=np.random.default_rng(seed); m=Mesh(); P=H+tall; gable=lambda k:H+tall*(1-abs(k-W/2)/(W/2))-.06; win=(W*.5-.30,W*.5+.30,.72,1.55); door=None
    planks(m,(-W/2,0,0),(W/2,0,0),0,gable,(0,-1,0),r,[win]); window(m,(0,0,1.135),(1,0,0),(0,-1,0),.60,.83,r,lit[0]); window(m,(0,-.02,H+tall*.36),(1,0,0),(0,-1,0),.30,.36,r,lit[1],shut=False)
    planks(m,(W/2,0,0),(W/2,D,0),0,H,(1,0,0),r,[(D*.35,D*.35+.5,.8,1.45)]); window(m,(W/2,D*.35+.25,1.125),(0,1,0),(1,0,0),.5,.65,r,lit[1],shut=False); planks(m,(-W/2,D,0),(-W/2,0,0),0,H,(-1,0,0),r,[(D*.3,D*.3+.5,.8,1.45)]); window(m,(-W/2,D*.7-.25,1.125),(0,-1,0),(-1,0,0),.5,.65,r,lit[0],shut=False)
    for x in(-W/2,W/2): between(m,'wood#trim',(x,-.03,-.1),(x,-.03,H+.05),.13,.13,rng=r)
    o=.42; ev=.30; k=tall/(W/2); z0=H-ev*k
    roof(m,(-W/2-ev,D+.1,z0),(-W/2-ev,-o,z0),(0,-o,P),(0,D+.1,P),r); roof(m,(W/2+ev,-o,z0),(W/2+ev,D+.1,z0),(0,D+.1,P),(0,-o,P),r)
    for s in(-1,1): between(m,'wood#trim',(s*(W/2+ev),-o-.02,z0-.02),(0,-o-.02,P+.02),.17,.05,side=(0,0,1),rng=r,moss=.3); between(m,'wood#trim',(s*(W/2+ev*.6),-o+.1,z0+.03),(s*(W/2+ev*.6),D,z0+.03),.08,.08,rng=r)
    between(m,'wood#trim',(0,-o-.12,P+.05),(0,D+.1,P+.05),.14,.10,rng=r,moss=1.); board(m,'wood#dark',(W+.3,D+.2,.12),(0,D/2,-.08),None,r,.2)
    if deck:
        y0=-deck; n=int((W+1.1)/.16)
        for i in range(n): x=-W/2-.55+(i+.5)*(W+1.1)/n; between(m,'wood',(x,y0+r.uniform(-.06,.03),-.05),(x,.15,-.05),(W+1.1)/n*.94,.05,rng=r,moss=r.uniform(0,.5))
        for y in(y0+.12,-.1): between(m,'wood#trim',(-W/2-.62,y,-.15),(W/2+.62,y,-.15),.12,.14,rng=r)
        rail(m,[(-W/2-.5,-.02,0),(-W/2-.5,y0+.06,0),(W/2+.5,y0+.06,0),(W/2+.5,-.02,0)],r)
        for x in(-W/2-.35,0,W/2+.35): between(m,'wood#trim',(x,y0+.15,-.2),(x*.85,.9,-1.9-.4*r.random()),.13,.14,rng=r)
        lamp(m,(W/2+.2,-o+.02,z0-.05),1.15); lamp(m,(-W/2+.15,y0+.3,H*.93),1.) if r.random()<0 else None
    pipe(m,'iron',[(W*.27,D*.55,H+tall*.3),(W*.27,D*.55,P+.35),(W*.29,D*.53,P+.62)],[.085,.08,.075],12); lathe(m,'iron',[(.001,.17),(.15,.07),(.16,.055),(.001,.06)][::-1],14,(W*.29,D*.53,P+.62))
    for i in range(3): m.put(creeper(r,r.uniform(.5,1.4),size=.07),(r.uniform(-W/2-.4,W/2+.4),y0+.02 if deck else -.05,-.05))
    s1,s2=r.uniform(-lean,lean,2); sag=r.uniform(.02,.05); m.warp(lambda p:np.stack([p[:,0]+s1*np.clip(p[:,2],0,9)*.8+.05*np.sin(p[:,2]*1.7+p[:,1]),p[:,1]-.05*np.clip(p[:,2],0,9)-.04*np.sin(p[:,0]*1.4+seed),p[:,2]+s2*p[:,0]*.7-sag*np.cos(p[:,1]*1.6)*(p[:,2]>H-.4)],1)); return m.join()
def rope(m,a,b,sag=.12,r=.016,n=20,strand=True,col=None):
    a,b=V(a),V(b); t=np.linspace(0,1,n+1); P=a+(b-a)*t[:,None]-V(0,0,1)*(sag*4*t*(1-t))[:,None]; L=float(np.linalg.norm(b-a)); pipe(m,'rope',P,r,8,(1,1/(r*14)),caps=True); return P
def post(m,at,r,h=.95,w=.10,knob=True):
    a=V(at); t=V(r.uniform(-.09,.09),r.uniform(-.09,.09),h); P=a-V(0,0,.25)+t*np.linspace(0,1.26,9)[:,None]; q=np.linspace(0,1,9); pipe(m,'bark',P,w*.5*(1.15-.25*q)*(1+.08*np.sin(q*9+r.uniform(0,6))),10,(1.,.9),col=np.stack([0*q,.5+.5*q,.5+0*q,ease(.3,0,q)],1),shape=lambda a:1+.07*np.sin(a*3+1)); top=a+t; 
    for k in range(4): z=h*.80+k*.030; c=a+t*(z/h); pipe(m,'rope',[c+V(math.cos(x)*w*.60,math.sin(x)*w*.60,.012*math.sin(x+k)) for x in np.linspace(0,6.283,15)],.015,6,(1,6),caps=False)
    return a+t*.86
def rope_rail(m,pts,r,h=.95): 
    T=[post(m,p,r,h*r.uniform(.92,1.08)) for p in pts]
    for a,b in zip(T,T[1:]): rope(m,a,b,.13*float(np.linalg.norm(b-a))**.8); rope(m,a-V(0,0,.36),b-V(0,0,.36),.10*float(np.linalg.norm(b-a))**.8,.012)
    return T
def balcony(r):
    """The planked corner on the right that hangs out over the gorge: x 0 to 3.1, y 0 to 2.7."""
    m=Mesh(); n=18
    for i in range(n): x=(i+.5)*3.1/n; between(m,'wood',(x,-.25+r.uniform(-.08,.08),.02+r.uniform(-.006,.006)),(x,2.7+r.uniform(-.10,.06),.02+r.uniform(-.006,.006)),3.1/n*.95,.06,rng=r,moss=r.uniform(0,.45),wear=1.6)
    for y in(.1,1.35,2.5): between(m,'wood#trim',(-.1,y,-.09),(3.25,y,-.09),.14,.16,rng=r)
    for x in(.25,1.6,2.9): between(m,'wood#trim',(x,2.45,-.2),(x*.9,-.2,-2.2),.15,.16,rng=r); 
    T=rope_rail(m,[(3.05,-.1,0),(3.05,1.3,0),(3.0,2.62,0),(1.5,2.66,0),(.05,2.6,0)],r,1.0); return m,T
def far_bridge(r,L=15.,w=1.3):
    """Rope and planks between the far walls; the watchers stand on it."""
    m=Mesh(); z=lambda q:-1.1*4*q*(1-q); n=int(L/.24)
    for i in range(n): q=(i+.5)/n; x=(q-.5)*L; board(m,'wood',(w,.19,.05),(x,0,z(q)),rot('z',90+r.uniform(-4,4)),r,.2,1.5,1,moss=r.random()*.5) if r.random()>.05 else None
    for y in(-w/2,w/2):
        rope(m,(-L/2,y,1.0),(L/2,y,1.0),1.1,.035,40); rope(m,(-L/2,y,0),(L/2,y,0),1.1,.04,40)
        for i in range(0,n,5): q=(i+.5)/n; x=(q-.5)*L; rope(m,(x,y,z(q)),(x,y,z(q)+1.),0,.012,2)
    return m
def lone_door(r):
    m=Mesh(); 
    for i in range(5): between(m,'wood#shutter',(-.4+i*.2,0,.04),(-.4+i*.2,0,2.02),.19,.045,side=(1,0,0),rng=r,wear=1.4)
    for z in(.35,1.05,1.75): between(m,'wood#trim',(-.46,-.045,z),(.46,-.045,z),.13,.035,side=(0,0,1),rng=r); between(m,'wood#trim',(-.46,.045,z),(.46,.045,z),.13,.035,side=(0,0,1),rng=r)
    for x in(-.58,.58): between(m,'wood#trim',(x,0,-.3),(x*1.02,0,2.16),.17,.15,rng=r,moss=.3)
    between(m,'wood#trim',(-.78,0,2.2),(.78,0,2.23),.22,.17,rng=r,moss=.8); lathe(m,'brass',[(.001,-.055),(.03,-.05),(.036,-.03),(.02,-.012),(.018,.0)],14,(.33,-.05,1.),rot('x',-90)@np.diag(V(1,1,1))); lathe(m,'brass',[(.001,-.055),(.03,-.05),(.036,-.03),(.02,-.012),(.018,.0)],14,(.33,.05,1.),rot('x',90)); return m
