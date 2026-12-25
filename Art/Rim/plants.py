# Everything that grows: ferns, broad leaves, creepers, grass, mushrooms, canopies. Real geometry, leaves are folded and cupped.
# In plants the vertex colour is: sway, open air, how close to the tip, light that comes through.
from clay import *
def leaf(m,mat,L,W,at,turn,rng,shape='round',curl=.25,cup=.18,n=6,sway=(0,.2),tip=(0,1),air=(.75,1.),stem=0.,lobes=0,seed=None):
    """One leaf along +y, facing +z: two halves folded along the vein."""
    t=np.linspace(0,1,n+1,dtype=F); t=(.5-.5*np.cos(np.pi*t)).astype(F) if shape=='round' else t; w={'round':np.sqrt(np.clip(1-(2*t-1)**2,0,1))*(1.08-.16*t),'heart':np.abs(np.sin(np.pi*np.clip(t*.93+.07,0,1)**.62))**.8,'blade':np.abs(np.sin(np.pi*np.clip(t*.9+.1,0,1)**.7))**1.1,'fern':(1-t**2.2)*np.minimum(1,t*9+.35)}[shape]*W/2
    if lobes: w=w*(1+.28*np.sin(t*lobes*6.283))
    y=t*L; z=-curl*L*t*t+cup*W*0; r=np.zeros((3,n+1,3),F); r[1,:,1]=y; r[1,:,2]=z-cup*w; r[0,:,0]=-w; r[2,:,0]=w; r[0,:,1]=r[2,:,1]=y+.05*L*np.sin(t*3.14); r[0,:,2]=r[2,:,2]=z+cup*w
    p=r.reshape(-1,3); q=n+1; T=[]
    for s in(0,1):
        a=s*q+np.arange(n); T+=[np.stack([a,a+q,a+q+1],1),np.stack([a,a+q+1,a+1],1)]
    tri=np.concatenate(T); N=np.zeros((3,q,3),F); d=unit(np.stack([0*t,np.ones_like(t),-2*curl*t],1)); up=np.stack([0*t,-d[:,2],d[:,1]],1); N[1]=up; N[0]=unit(up+V(cup*2.2,0,0)); N[2]=unit(up-V(cup*2.2,0,0)); uv=np.stack([np.repeat([0,.5,1],q),np.tile(t,3)],1); g=np.tile(t,3)
    c=np.stack([sway[0]+(sway[1]-sway[0])*g,air[0]+(air[1]-air[0])*g,tip[0]+(tip[1]-tip[0])*g,np.repeat([1,.55,1],q)],1); R=np.asarray(turn,F); m.add(mat,p@R.T+V(at),N.reshape(-1,3)@R.T,tri,uv,c,(rng.random() if seed is None else seed,0)); return m
def aim(d,up=(0,0,1)):
    """+y along d, +z as near to up as it goes."""
    y=unit(d); x=unit(np.cross(y,V(up)) if abs(y@unit(V(up)))<.98 else np.cross(y,V(1,.2,0))); return np.stack([x,y,np.cross(x,y)],1)
def frond(m,mat,L,W,rng,at,yaw,rise=62.,bend=95.,pairs=17,seg=5,twist=0.,seed=None,lobes=0,start=.12):
    n=pairs*2; a=np.radians(rise-bend*np.linspace(0,1,n+1)**1.25); s=L/n; y=np.concatenate([[0],np.cumsum(np.cos(a[:-1])*s)]); z=np.concatenate([[0],np.cumsum(np.sin(a[:-1])*s)]); x=twist*L*np.linspace(0,1,n+1)**2; P=np.stack([x,y,z],1).astype(F)@rot('z',yaw).T+V(at); t=np.linspace(0,1,n+1); pipe(m,'stem',P,.0085*L*(1-.85*t)+.0012,5,col=np.stack([t*t*.55,.55+.45*t,t,0*t],1),caps=False,ext=(seed or 0,0)); T,_,_=frames(P)
    for i in range(int(start*n),n):
        q=t[i]; w=W*.5*np.sin(np.pi*min(1,.1+q*.9)**.72)**.85*(1.02-.35*q)
        for sd in(-1,1):
            side=unit(np.cross(T[i],V(0,0,1)))*sd; d=unit(side+T[i]*(.35+.55*q)+V(0,0,-.12)); up=unit(np.cross(side*sd,T[i])); leaf(m,mat,w,max(.012,L/n*2.05*(1-.35*q)),P[i],aim(d,up),rng,'fern',.22+.2*rng.random(),.16,seg,(q*q*.5,q*q*.5+.10),(q*.75,.25+q*.75),(.45+.5*q,.65+.35*q),seed=seed,lobes=lobes)
def fern(rng,size=.75,fronds=11,pairs=15,seg=4,lobes=0):
    m=Mesh()
    for i in range(fronds): k=rng.uniform(.75,1.1)*(1 if i<fronds*.7 else .62); frond(m,'fern',size*k,size*k*.42,rng,(0,0,.01),i*137.5+rng.uniform(-12,12),(58 if i<fronds*.7 else 80)+rng.uniform(-8,8),92+rng.uniform(-18,25),pairs,seg,rng.uniform(-.12,.12),rng.random(),lobes)
    for i in range(rng.integers(2,5)): coil(m,rng,size*rng.uniform(.25,.5),rng.uniform(0,360))
    return m.join()
def coil(m,rng,h,yaw): # a young frond, still rolled up
    t=np.linspace(0,1,34); lean=.12*h; stem=np.stack([0*t,lean*t**2,h*t],1)[:16]; a=np.linspace(0,1,24)*2.6*2*np.pi; r=h*.16*(1-np.linspace(0,1,24)*.86); top=np.stack([0*a,lean+h*.16-r*np.cos(a)*1.,h+r*np.sin(a)],1)[1:]; top[:,1]+=-(top[0,1]-stem[-1,1]); P=np.concatenate([stem,top])@rot('z',yaw).T; q=np.linspace(0,1,len(P)); P=np.concatenate([P[:15:4],P[15::2]]); q=np.linspace(0,1,len(P)); pipe(m,'coil',P,h*.032*(1-.6*q),4,col=np.stack([q*.25,.5+.5*q,q,0*q+.2],1),ext=(rng.random(),0))
def broad(rng,size=.4,n=8,shape='heart',mat='broad'):
    m=Mesh()
    for i in range(n):
        y=i*137.5+rng.uniform(-15,15); h=size*rng.uniform(.55,1.25)*(1.1-.5*i/n); o=size*(.12+.75*i/n); d=V(math.cos(math.radians(y)),math.sin(math.radians(y)),0); top=d*o+V(0,0,h); pts=curve([V(0,0,0),d*o*.25+V(0,0,h*.55),top],9); q=np.linspace(0,1,9); s=rng.random(); pipe(m,'stem',pts,size*.018*(1-.4*q),5,col=np.stack([q*.3,.5+.5*q,q*.5,0*q],1),ext=(s,0),caps=False)
        l=size*rng.uniform(.75,1.1); fall=rng.uniform(-.75,-.1); leaf(m,mat,l,l*rng.uniform(.68,.86),top-d*l*.08,aim(d+V(0,0,fall),(0,0,1)),rng,shape,.32,.16,8,(.3,.55),(.1,1),(.7,1.),seed=s)
    return m.join()
def tuft(rng,h=.22,n=26,spread=.07,mat='grass'):
    m=Mesh(); 
    for i in range(n):
        a=rng.uniform(0,6.283); r=spread*math.sqrt(rng.random()); L=h*rng.uniform(.5,1.15); lean=rng.uniform(.15,.75); w=L*.035+.0025; t=np.linspace(0,1,5); y=L*lean*t**1.8; z=L*(t-.22*lean*t**2.4); W=w*(1-t**1.6)+.0004; P=np.concatenate([np.stack([-W,y,z],1),np.stack([W,y,z],1)]); R=rot('z',math.degrees(a)+rng.uniform(-60,60)); j=np.arange(4); T=np.concatenate([np.stack([j,j+5,j+6],1),np.stack([j,j+6,j+1],1)]); N=np.tile(np.stack([0*t,-.55-0*t,.8+0*t],1),(2,1)); N[:5,0]-=.35; N[5:,0]+=.35; g=np.tile(t,2); m.add(mat,P@R.T+V(r*math.cos(a),r*math.sin(a),0),unit(N)@R.T,T,np.stack([np.repeat([0,1],5),g],1),np.stack([g*g*.45,.35+.65*g,g,.9+0*g],1),(rng.random(),0))
    return m.join()
def clover(rng,r=.16,n=34,size=.028,mat='clover'):
    m=Mesh()
    for i in range(n):
        a=i*2.39996; q=math.sqrt((i+.5)/n)*r; h=size*rng.uniform(.9,2.4)*(1.15-.6*q/r); c=V(q*math.cos(a),q*math.sin(a),h); s=rng.random(); y0=rng.uniform(0,120)
        for k in range(3): d=rot('z',y0+k*120)@V(0,1,rng.uniform(-.15,.25)); leaf(m,mat,size*rng.uniform(.8,1.1),size*.95,c,aim(d),rng,'round',.2,.2,2,(.05,.12),(.2,1),(.6,1.),seed=s)
    return m.join()
def creeper(rng,L=1.6,gap=.055,size=.075,mat='creeper',hang=True,wander=.10,flower=0,seg=4):
    """A vine that hangs down from its origin, or lies along +y."""
    n=int(L/gap); t=np.linspace(0,1,n+1); ph=rng.random(4)*6; x=wander*np.sin(t*L*2.1+ph[0])*t+wander*.4*np.sin(t*L*5+ph[1])*t; y=wander*np.sin(t*L*1.7+ph[2])*t; P=np.stack([x,y,-t*L],1) if hang else np.stack([x,t*L,.02+.012*np.sin(t*L*9)],1); m=Mesh(); j=np.unique(np.append(np.arange(0,n+1,2 if seg>2 else 3),n)); u=t[j]; pipe(m,'stem',P[j],.0065*(1-.7*u)+.0016,4 if seg>2 else 3,col=np.stack([u*u if hang else 0*u,.7+.3*u,u*.4,0*u],1),caps=False); s=rng.random()
    for i in range(1,n+1):
        a=i*2.39996+rng.uniform(-.4,.4); o=V(math.cos(a),math.sin(a),0) if hang else unit(V(math.cos(a),.35,abs(math.sin(a))*.8+.3)); k=size*(1-.55*t[i]**2)*rng.uniform(.7,1.15); d=unit(o+V(0,0,-.75 if hang else .05)); leaf(m,mat,k,k*.92,P[i]+o*.012,aim(d,o+V(0,0,.6)),rng,'heart' if mat!='creeper' else 'round',.28,.16,seg,((t[i]**2 if hang else .04),(t[i]**2+.08 if hang else .12)),(.15,1),(.65,1.),seed=s*.6+rng.random()*.4)
        if flower and rng.random()<flower: bell(m,P[i]+o*.03+V(0,0,-.02),rng,.028,t[i]**2 if hang else .05)
    return m.join()
def bell(m,at,rng,r=.03,sway=.2,mat='glow'): lathe(m,mat,[(.002,0),(r*.55,-r*.25),(r*.8,-r*.9),(r*.72,-r*1.5),(r*1.05,-r*2.1)],9,at,rot('x',rng.uniform(-14,14)),(sway,1,.5,1),(rng.random(),0),lambda a,z:.08*np.sin(a*5)*np.clip(-z/r,0,2))
def lantern_plant(rng,h=.55,n=5):
    """Our own light in the dark: a bent stalk with closed paper-like pods that glow."""
    m=Mesh(); 
    for i in range(n):
        y=rng.uniform(0,360); H=h*rng.uniform(.55,1.1); pts=curve([V(0,0,0),V(0,H*.08,H*.6),V(0,H*.28,H),V(0,H*.5,H*.86)],16)@rot('z',y).T; q=np.linspace(0,1,16); pipe(m,'stem',pts,.007*(1-.6*q)+.001,6,col=np.stack([q*q*.5,.5+.5*q,q*.6,0*q],1),caps=False); r=h*rng.uniform(.06,.10); lathe(m,'glow',[(.001,0),(r*.7,-r*.35),(r,-r*1.1),(r*.82,-r*1.9),(r*.25,-r*2.5),(.001,-r*2.7)],14,pts[-1],None,(.5,1,.5,1),(rng.random(),0),lambda a,z:.10*np.cos(a*6))
        for k in range(3): leaf(m,'broad',H*.36,H*.12,(0,0,0),aim(rot('z',y+k*120+20)@V(0,1,.7)),rng,'blade',.4,.2,5,(0,.2))
    return m.join()
def mushroom(m,rng,h=.09,r=.05,at=(0,0,0),lean=0.,yaw=0.,mat='cap'):
    b=r*.22; P=curve([V(0,0,-.01),V(0,lean*h*.4,h*.5),V(0,lean*h,h)],8)@rot('z',yaw).T+V(at); q=np.linspace(0,1,8); pipe(m,'foot',P,b*(1.35-.6*q),9,col=np.stack([0*q,.4+.6*q,.5+0*q,0*q],1)); R=upto(P[-1]-P[-2]); s=rng.random()
    lathe(m,mat,[(r*.98,-r*.18),(r*1.03,-r*.06),(r*.98,r*.10),(r*.8,r*.32),(r*.5,r*.50),(r*.2,r*.58),(.0005,r*.60)],18,P[-1],R,np.stack([np.zeros(7),np.ones(7),np.linspace(0,1,7),np.zeros(7)],1),(s,0),lambda a,z:.035*np.sin(a*3+s*9)); lathe(m,'gill',[(b*.5,-r*.02),(r*.6,-r*.08),(r*.98,-r*.18)],18,P[-1],-R@np.diag(V(-1,-1,-1)),(0,.45,.5,.6),(s,0))
def mushrooms(rng,n=6,h=.10,r=.05,spread=.10):
    m=Mesh(); [mushroom(m,rng,h*k,r*k**.8,(math.cos(a)*q,math.sin(a)*q,0),rng.uniform(.05,.4),math.degrees(a)-90) for k,a,q in [(rng.uniform(.4,1.1),rng.uniform(0,6.28),spread*math.sqrt((i+.2)/n)) for i in range(n)]]; return m.join()
def bracket(rng,n=5,r=.14):
    """Shelves of fungus on a trunk: grows out along +y, stacked along z."""
    m=Mesh()
    for i in range(n):
        k=r*rng.uniform(.5,1.1); z=i*r*.55+rng.uniform(-.02,.02); x=rng.uniform(-.4,.4)*r; s=rng.random(); f=lambda u,v,k=k,z=z,x=x:np.stack([x+np.cos(u*3.1416)*k*v,np.sin(u*3.1416)*k*v*.85-.02,z+.10*k*(1-v**4)-.16*k*v+.02*k*np.sin(u*16+s*9)*v],1); grid(m,'cap',f,16,6,col=lambda u,v:np.stack([0*u,.6+.4*v,1-v,0*u],1),ext=(s,0)); g=lambda u,v,k=k,z=z,x=x:np.stack([x+np.cos((1-u)*3.1416)*k*v,np.sin(u*3.1416)*k*v*.85-.02,z-.16*k*v-.03*k*(1-v)],1); grid(m,'gill',g,16,3,col=(0,.4,.5,.6),ext=(s,0))
    return m.join()
def crown(rng,r=.8,n=150,size=.16,mat='crown',squash=.7,shape='round',seg=3):
    """A cushion of leaves. Its shading follows the cushion, so it reads soft from afar."""
    m=Mesh(); s=rng.random()
    for i in range(n):
        d=unit(rng.normal(size=3)); 
        if d[2]<-.55: d[2]*=-1
        k=rng.uniform(.72,1.04); p=d*V(1,1,squash)*r*k; g=unit(V(rng.normal(size=3))*.55+d*.55+V(0,0,-.55)); z=size*rng.uniform(.7,1.25); leaf(m,mat,z,z*.88,p,aim(g,d+V(0,0,.5)),rng,shape,.25,.14,seg,(.25,.42),(max(0,(d[2]+.4)*.55),min(1,.35+(d[2]+.4)*.6)),(.35+.65*ease(.7,1.,k),.5+.5*ease(.7,1.,k)),seed=s*.5+rng.random()*.5)
    for q in m.parts[mat]: q[1][:]=unit(q[1]*.45+unit(q[0]/V(1,1,squash))*.75)
    return m.join()
