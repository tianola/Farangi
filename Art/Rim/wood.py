# Gnarled trees and roots: twisted strands of clay. The bark follows each strand, so its grain never crosses it.
from clay import *
from plants import leaf,aim,crown
class Tree:
    def __init__(s,lo,hi,h): s.c=Clay(lo,hi,h); s.lines=[]
    def strand(s,pts,rad,k): s.c.tube(pts,rad,k); s.lines.append((np.asarray(pts,F),np.broadcast_to(np.asarray(rad,F),(len(pts),)).astype(F)))
    def bundle(s,ctrl,rad,rng,strands=6,turns=1.1,n=40,k=.055,spread=.80,thick=.43,fray=0.):
        """A limb made of strands that wind around its line; rad is given for every control point."""
        P=curve(ctrl,n); r=np.interp(np.linspace(0,1,n),np.linspace(0,1,len(rad)),rad); t,u,w=frames(P); q=np.linspace(0,1,n); s.strand(P,r*.66,k)
        for i in range(strands):
            a=2*np.pi*(i/strands+turns*q+rng.uniform(-.05,.05))+.35*np.sin(q*rng.uniform(5,9)+rng.uniform(0,6)); o=r*spread*(1+.18*np.sin(q*rng.uniform(4,10)+rng.uniform(0,6))+fray*q**3); s.strand(P+(u*np.cos(a)[:,None]+w*np.sin(a)[:,None])*o[:,None],r*thick*rng.uniform(.75,1.15)*(1+.15*np.sin(q*rng.uniform(6,14)+rng.uniform(0,6))),k)
        return P,r
    def knot(s,at,out,r): s.c.ball(V(at)+unit(out)*r*.2,(r,r,r*.8),r*.8,upto(out)); s.c.ball(V(at)+unit(out)*r*1.02,(r*.52,r*.52,r*.45),r*.4,upto(out),cut=True)
    def mesh(s,mat='bark',rough=1.,uv=(.55,.9),moss=lambda p,n:ease(.25,.8,n[:,2]),ground=None,deep=None):
        c=s.c; c.shape(lambda p:rough*(.012*fbm(p*V(7,7,2.5),3)+.02*noise(p*2.1,9)),.12); p,n,e,t=c.mesh(3)
        A=np.concatenate([L[:-1] for L,_ in s.lines]); B=np.concatenate([L[1:] for L,_ in s.lines]); RA=np.concatenate([r[:-1] for _,r in s.lines]); base=np.concatenate([np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(L,axis=0),axis=1))[:-1]]) for L,_ in s.lines]); ids=np.concatenate([np.full(len(L)-1,i) for i,(L,_) in enumerate(s.lines)]); fr=[frames(L) for L,_ in s.lines]; U=np.concatenate([f[1][:-1] for f in fr]); W=np.concatenate([f[2][:-1] for f in fr])
        m=p[t].mean(1); best=np.zeros(len(m),int)
        for i in range(0,len(m),4000):
            q=m[i:i+4000,None]; E=(B-A)[None]; x=np.clip(((q-A[None])*E).sum(2)/np.maximum((E*E).sum(2),1e-9),0,1); D=np.linalg.norm(q-A[None]-E*x[...,None],axis=2)-RA[None]; best[i:i+4000]=D.argmin(1)
        def lay(q,b): E=B[b]-A[b]; L=np.maximum((E*E).sum(1),1e-9); o=q-A[b]; x=(o*E).sum(1)/L; o=o-E*np.clip(x,0,1)[:,None]; return np.arctan2((o*W[b]).sum(1),(o*U[b]).sum(1)),base[b]+x*np.sqrt(L)
        a0,_=lay(m,best); cr=t.ravel(); bb=np.repeat(best,3); a,l=lay(p[cr],bb); aa=np.repeat(a0,3); a=aa+(a-aa+np.pi)%(2*np.pi)-np.pi; rr=np.maximum(RA[bb],.03); wide=np.round(np.maximum(2*np.pi*rr/uv[0],1))/(2*np.pi); uu=np.stack([a*wide+ids[bb]*.37,l/uv[1]+ids[bb]*.21],1).astype(F)
        key=np.stack([cr,np.round(uu[:,0]*2048).astype(np.int64),np.round(uu[:,1]*2048).astype(np.int64)],1); _,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); v=cr[first]; P,N=p[v],n[v]; air=np.clip(.82+e[v]*1.2,.25,1.); col=np.stack([0*air,air,.5+.5*e[v],moss(P,N)],1); return Mesh().add(mat,P,N,inv.reshape(-1,3),uu[first],col,(0,0))
def old_tree(seed=5,h=.034):
    """The big one on the left: it leans over the gorge, and its roots hold the rim together."""
    r=np.random.default_rng(seed); T=Tree((-3.4,-3.2,-2.6),(5.2,4.4,8.6),h); up=T.bundle([(0,0,-.5),(.1,.05,.6),(-.35,.25,2.),(.1,.55,3.5),(.9,.7,4.9),(1.3,.9,6.2)],[.95,.68,.52,.46,.40,.30],r,11,.95,56,.06)
    limbs=[]
    for c,q in(([(.55,.62,4.3),(1.5,1.3,5.),(2.7,1.7,5.25),(3.9,2.2,5.05),(4.7,2.5,5.3)],[.26,.2,.15,.10,.04]),([(-.1,.5,3.1),(-1.,.7,4.1),(-1.9,1.3,4.9),(-2.7,1.7,5.9)],[.24,.18,.13,.05]),([(1.1,.8,5.6),(1.9,.2,6.5),(2.9,-.6,7.1),(3.8,-1.1,7.2)],[.22,.17,.11,.04]),([(1.25,.9,6.),(.7,1.6,7.),(.9,2.5,7.8)],[.2,.13,.04]),([(1.2,.8,5.8),(.2,-.3,6.9),(-.9,-1.2,7.5)],[.2,.13,.04])): limbs.append(T.bundle(c,q,r,6,.9,28,.045))
    for a,L,d in((-15,3.6,-.4),(28,3.,-1.6),(70,3.2,-2.),(118,2.4,-1.2),(165,2.2,-.2),(205,2.4,-.1),(250,2.6,-.1),(300,3.2,-.15),(335,2.4,-.1)):
        a=math.radians(a); d3=V(math.cos(a),math.sin(a),0); s=V(-d3[1],d3[0],0); w=r.uniform(-.35,.35,3); T.bundle([d3*.25+V(0,0,.95),d3*.75+V(0,0,.42),d3*L*.42+s*w[0]+V(0,0,.16),d3*L*.72+s*w[1]+V(0,0,.10+d*.25),d3*L+s*w[2]+V(0,0,d)],[.34,.27,.19,.13,.05],r,6,.8,28,.045)
    T.knot((-.78,.12,1.75),(-1,-.3,.1),.2); T.knot((.28,.02,2.55),(.7,-.8,.1),.17); T.knot((.1,-.32,1.15),(.25,-1,.15),.15)
    m=T.mesh(); return m,limbs+[up]
def side_tree(seed,h=.06,size=1.):
    """Grows out of a wall and turns up to the light."""
    r=np.random.default_rng(seed); T=Tree((-2.6,-1.2,-1.6),(2.6,4.8,5.),h); w=r.uniform(-.6,.6,6); up=T.bundle([(0,-.8,.1),(w[0]*.3,.6,.05),(w[1]*.6,1.6,.7),(w[2],2.2,1.9),(w[3],2.4,3.)],[.44,.36,.27,.2,.1],r,8,.9,34,.05); L=[]
    for i in range(4): q=up[0][int(16+i*4.5)]; d=V(r.uniform(-1,1),r.uniform(-.2,1),r.uniform(.4,1)); L.append(T.bundle([q,q+d*.7,q+d*1.3+V(0,0,.3),q+d*1.7+V(0,0,.7)],[.14,.10,.07,.03],r,3,.7,18,.05))
    for i in range(4): d=V(r.uniform(-1.4,1.4),-.5,r.uniform(-1.2,.9)); T.bundle([(0,.3,.05),d*.5+V(0,.35,0),d+V(0,.1,-.2)],[.22,.14,.05],r,3,.6,14,.06)
    return T.mesh(rough=1.4),L+[up]
def dress(m,limbs,rng,crowns,every=5,lift=.12,scale=(.7,1.25),tail=.45):
    """Hangs cushions of leaves on the outer part of the limbs."""
    for P,r in limbs:
        for i in range(int(len(P)*(1-tail)),len(P),every): s=rng.uniform(*scale); m.put(crowns[rng.integers(len(crowns))],P[i]+V(rng.uniform(-.25,.25),rng.uniform(-.25,.25),lift+rng.uniform(-.1,.25)),rot('z',rng.uniform(0,360)),s,rng.random())
        m.put(crowns[rng.integers(len(crowns))],P[-1],rot('z',rng.uniform(0,360)),rng.uniform(*scale)*1.05,rng.random())
    return m
