# Clay for the rim: solids described by distance, meshed smooth, and the small mesh bookkeeping everything else uses.
# x goes right, y goes out over the abyss, z goes up, all in metres. Vertex colour: sway, open air, edge (.5 is flat), moss.
import math,struct,numpy as np
F=np.float32
def V(*a): return np.array(a if len(a)>1 else a[0],F)
def unit(a): a=np.asarray(a,F); return a/np.maximum(np.linalg.norm(a,axis=-1,keepdims=True),1e-9)
def ease(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def _hash(ix,iy,iz,seed):
    with np.errstate(over='ignore'):
        h=(ix.astype(np.uint32)*np.uint32(374761393))^(iy.astype(np.uint32)*np.uint32(668265263))^(iz.astype(np.uint32)*np.uint32(2147483647))^np.uint32((seed*974711+12345)&0xffffffff)
        h=(h^(h>>np.uint32(13)))*np.uint32(1274126177); h^=h>>np.uint32(16); h=h*np.uint32(2246822519); h^=h>>np.uint32(13); return h
def _f(h): return (h&np.uint32(0xffffff)).astype(F)*F(1/16777216)
def noise(p,seed=0):
    """Smooth value noise, -1 to 1."""
    p=np.asarray(p,F); i=np.floor(p); f=p-i; i=i.astype(np.int64); f=f*f*f*(f*(f*6-15)+10); r=0
    for a in(0,1):
        for b in(0,1):
            for c in(0,1): r=r+_f(_hash(i[...,0]+a,i[...,1]+b,i[...,2]+c,seed))*(f[...,0] if a else 1-f[...,0])*(f[...,1] if b else 1-f[...,1])*(f[...,2] if c else 1-f[...,2])
    return r*2-1
def fbm(p,seed=0,n=3,gain=.5): r=0; a=1; s=0; p=np.asarray(p,F); return sum(noise(p*2.03**i+i*7.1,seed+i)*gain**i for i in range(n))/sum(gain**i for i in range(n))
def facets(p,size,seed=0,crisp=9.,tilt=.45):
    """Chiselled stone: every cell is a flat cut with its own height and lean, and the cuts meet in soft edges. Returns -1 to 1."""
    out=np.zeros(len(p),F); size=V(size)
    for s in range(0,len(p),400000):
        q=p[s:s+400000]/size; i=np.floor(q).astype(np.int64); D=[];H=[]
        for a in(-1,0,1):
            for b in(-1,0,1):
                for c in(-1,0,1):
                    x,y,z=i[:,0]+a,i[:,1]+b,i[:,2]+c; h=_hash(x,y,z,seed); h2=_hash(x,y,z,seed+1); h3=_hash(x,y,z,seed+2); h4=_hash(x,y,z,seed+3)
                    o=q-np.stack([x+.12+.76*_f(h),y+.12+.76*_f(h2),z+.12+.76*_f(h3)],1).astype(F); D.append(np.sqrt((o*o).sum(1)))
                    H.append((_f(h4)*2-1)*.55+tilt*((_f(h>>np.uint32(7))*2-1)*o[:,0]+(_f(h2>>np.uint32(7))*2-1)*o[:,1]+(_f(h3>>np.uint32(7))*2-1)*o[:,2])*1.7)
        D=np.stack(D); H=np.stack(H); w=np.exp(-crisp*(D-D.min(0))); out[s:s+400000]=(w*H).sum(0)/w.sum(0)
    return out
def smin(a,b,k): h=np.maximum(k-np.abs(a-b),0)/k; return np.minimum(a,b)-h*h*k*.25
def smax(a,b,k): return -smin(-a,-b,k)
class Clay:
    def __init__(s,lo,hi,h): s.lo=V(lo); s.h=h; s.n=np.ceil((V(hi)-s.lo)/h).astype(int)+1; s.d=np.full(s.n,9.,F); s.ax=[(s.lo[i]+np.arange(s.n[i])*h).astype(F) for i in range(3)]
    def _box(s,lo,hi): return tuple(slice(max(0,int((lo[i]-s.lo[i])/s.h)),min(s.n[i],int((hi[i]-s.lo[i])/s.h)+2)) for i in range(3))
    def grid(s,box=None): b=box or (slice(None),)*3; return np.meshgrid(*[s.ax[i][b[i]] for i in range(3)],indexing='ij',copy=False,sparse=True)
    def put(s,fn,k=.1,lo=None,hi=None,cut=False):
        b=s._box(lo,hi) if lo is not None else (slice(None),)*3
        if any(q.stop is not None and q.stop<=q.start for q in b): return s
        v=fn(*s.grid(b)).astype(F); s.d[b]=smax(s.d[b],-v,k) if cut else smin(s.d[b],v,k); return s
    def tube(s,pts,rad,k=.08,cut=False,flat=None):
        pts=np.asarray(pts,F); rad=np.broadcast_to(np.asarray(rad,F),(len(pts),))
        for a,b,ra,rb in zip(pts,pts[1:],rad,rad[1:]):
            m=max(ra,rb)+k+2*s.h; lo=np.minimum(a,b)-m; hi=np.maximum(a,b)+m; e=b-a; L=max(float(e@e),1e-9)
            def f(x,y,z,a=a,e=e,L=L,ra=ra,rb=rb):
                x,y,z=x-a[0],y-a[1],z-a[2]; t=np.clip((x*e[0]+y*e[1]+z*e[2])/L,0,1); return np.sqrt((x-e[0]*t)**2+(y-e[1]*t)**2+(z-e[2]*t)**2)-(ra+(rb-ra)*t)
            s.put(f,k,lo,hi,cut)
        return s
    def ball(s,c,r,k=.08,turn=None,cut=False,power=2.):
        c=V(c); r=np.broadcast_to(np.asarray(r,F),(3,)); R=np.eye(3,dtype=F) if turn is None else turn; m=float(r.max())+k+2*s.h; q=float(r.min())
        def f(x,y,z):
            x,y,z=x-c[0],y-c[1],z-c[2]; u=[(R[0,i]*x+R[1,i]*y+R[2,i]*z)/r[i] for i in range(3)]
            if power!=2: return ((np.abs(u[0])**power+np.abs(u[1])**power+np.abs(u[2])**power)**(1/power)-1)*q
            a=np.sqrt(u[0]**2+u[1]**2+u[2]**2); g=np.sqrt((u[0]/r[0])**2+(u[1]/r[1])**2+(u[2]/r[2])**2); return a*(a-1)/np.maximum(g,1e-6)
        return s.put(f,k,c-m,c+m,cut)
    def shape(s,fn,band=1.):
        """Adds fn(points) to the distance, near the surface only."""
        m=np.abs(s.d)<band; i=np.nonzero(m); p=np.stack([s.ax[a][i[a]] for a in range(3)],1); s.d[m]+=fn(p).astype(F); return s
    def smooth(s,n=1):
        for _ in range(n):
            for a in range(3): s.d=(np.roll(s.d,1,a)+2*s.d+np.roll(s.d,-1,a))*F(.25)
        return s
    def at(s,p,g=None):
        g=s.d if g is None else g; q=(np.asarray(p,F)-s.lo)/s.h; i=np.clip(np.floor(q).astype(int),0,s.n-2); f=np.clip(q-i,0,1); r=0
        for a in(0,1):
            for b in(0,1):
                for c in(0,1): r=r+g[i[:,0]+a,i[:,1]+b,i[:,2]+c]*(f[:,0] if a else 1-f[:,0])*(f[:,1] if b else 1-f[:,1])*(f[:,2] if c else 1-f[:,2])
        return r
    def mesh(s,wide=3):
        import openvdb
        h=s.h; d=s.d.copy(); c=3*h; full=np.clip(d,-c,c)
        for a in range(3): # close the block where the solid leaves it
            for e in(0,-1): j=[slice(None)]*3; j[a]=e; full[tuple(j)]=c
        g=openvdb.FloatGrid(c); g.copyFromArray(full,tolerance=0); p,q=g.convertToQuads(0.); p=p.astype(F)*h+s.lo; q=q.astype(np.int64)
        e=h; ax=np.eye(3,dtype=F)*e; n=unit(np.stack([s.at(p+ax[i])-s.at(p-ax[i]) for i in range(3)],1)); b=np.clip(d,-c*2,c*2)
        for _ in range(wide):
            for a in range(3): b=(np.roll(b,1,a)+b*2+np.roll(b,-1,a))*F(.25)
        edge=np.clip(s.at(p,b)/h*.55/wide**.5,-1,1) ; tri=np.concatenate([q[:,[0,1,2]],q[:,[0,2,3]]]); fn=np.cross(p[tri[:,1]]-p[tri[:,0]],p[tri[:,2]]-p[tri[:,0]]); 
        if (fn*n[tri[:,0]]).sum(1).mean()<0: tri=tri[:,::-1]
        return p,n,edge,tri
class Mesh:
    def __init__(s): s.parts={}
    def add(s,mat,p,n,tri,uv=None,col=None,ext=None):
        p=np.asarray(p,F); m=len(p); n=np.broadcast_to(np.asarray(n,F),(m,3)); uv=np.zeros((m,2),F) if uv is None else np.asarray(uv,F); col=np.broadcast_to(V(0,1,.5,0),(m,4)) if col is None else np.broadcast_to(np.asarray(col,F),(m,4)); ext=np.zeros((m,2),F) if ext is None else np.broadcast_to(np.asarray(ext,F),(m,2))
        t=np.array(tri,np.int64); back=(np.cross(p[t[:,1]]-p[t[:,0]],p[t[:,2]]-p[t[:,0]])*(n[t[:,0]]+n[t[:,1]]+n[t[:,2]])).sum(1)<0; t[back]=t[back][:,::-1] # every face looks where its normals look
        s.parts.setdefault(mat,[]).append((p,n.copy(),uv,col.copy(),ext.copy(),t)); return s
    def flat(s):
        r={}
        for m,L in s.parts.items():
            o=0; T=[]
            for q in L: T.append(q[5]+o); o+=len(q[0])
            r[m]=tuple(np.concatenate([q[i] for q in L]) for i in range(5))+(np.concatenate(T),)
        return r
    def join(s): s.parts={m:[q] for m,q in s.flat().items()}; return s
    def put(s,other,at=(0,0,0),turn=None,size=1.,seed=None,sway=1.,col=None,rename=None):
        """Adds a copy. turn is a 3x3 matrix; seed replaces the per-plant number; col multiplies the open-air channel."""
        R=np.eye(3,dtype=F) if turn is None else np.asarray(turn,F); z=np.broadcast_to(np.asarray(size,F),(3,))
        for m,L in other.parts.items():
            for p,n,uv,c,e,t in L:
                c=c.copy(); c[:,0]*=sway
                if col is not None: c[:,1]*=col
                e=e.copy()
                if seed is not None: e[:,0]=seed
                s.parts.setdefault(rename(m) if rename else m,[]).append(((p*z)@R.T+V(at),unit(n/z)@R.T,uv,c,e,t if z.prod()>0 else t[:,::-1]))
        return s
    def warp(s,fn):
        for m,L in s.parts.items():
            for i,(p,n,uv,c,e,t) in enumerate(L):
                e_=1e-3; q=fn(p); a=unit(np.cross(n,np.where(np.abs(n[:,2:3])<.9,V(0,0,1),V(1,0,0)))); b=np.cross(n,a); L[i]=(q,unit(np.cross(fn(p+a*e_)-q,fn(p+b*e_)-q)),uv,c,e,t)
        return s
    def split(s,size):
        """Cuts into blocks of about this many metres, so that what is out of view costs nothing."""
        r={}
        for m,(p,n,uv,c,e,t) in s.flat().items():
            k=np.floor(p[t].mean(1)/size).astype(int); keys,inv=np.unique(k,axis=0,return_inverse=True); inv=inv.ravel()
            for i,key in enumerate(keys): q=t[inv==i]; u,j=np.unique(q,return_inverse=True); r.setdefault('_'.join(map(str,key)),Mesh()).add(m,p[u],n[u],j.reshape(-1,3),uv[u],c[u],e[u])
        return r
    def count(s): return sum(len(q[5]) for L in s.parts.values() for q in L)
    def bounds(s): p=np.concatenate([q[0] for L in s.parts.values() for q in L]); return p.min(0),p.max(0)
    def save(s,path):
        A=s.flat()
        with open(path,'wb') as f:
            f.write(struct.pack('<i',len(A)))
            for m,(p,n,uv,c,e,t) in A.items():
                b=m.encode(); f.write(struct.pack('<iii',len(b),len(p),len(t))); f.write(b)
                f.write(p[:,[0,2,1]].astype('<f4').tobytes()); f.write(n[:,[0,2,1]].astype('<f4').tobytes()); f.write(uv.astype('<f4').tobytes()); f.write(e.astype('<f4').tobytes()); f.write((np.clip(c,0,1)*255+.5).astype(np.uint8).tobytes()); f.write(t[:,::-1].astype('<i4').tobytes())
def rot(axis,deg):
    a=math.radians(deg); c,s=math.cos(a),math.sin(a); return np.array({'x':[[1,0,0],[0,c,-s],[0,s,c]],'y':[[c,0,s],[0,1,0],[-s,0,c]],'z':[[c,-s,0],[s,c,0],[0,0,1]]}[axis],F)
def upto(n,spin=0.):
    """Turns z onto n, after a spin about z."""
    n=unit(n); a=unit(np.cross(V(0,1,0) if abs(n[1])<.95 else V(1,0,0),n)); b=np.cross(n,a); return np.stack([a,b,n],1)@rot('z',spin)
def curve(ctrl,n):
    """A smooth line through the points; every column is interpolated."""
    c=np.asarray(ctrl,F); m=len(c); c=np.concatenate([2*c[:1]-c[1:2],c,2*c[-1:]-c[-2:-1]]); t=np.linspace(0,m-1,n); i=np.minimum(t.astype(int),m-2); f=(t-i)[:,None].astype(F); a,b,d,e=c[i],c[i+1],c[i+2],c[i+3]
    return .5*(2*b+(d-a)*f+(2*a-5*b+4*d-e)*f*f+(3*b-a-3*d+e)*f**3)
def frames(p):
    t=unit(np.gradient(p,axis=0)); u=np.zeros_like(p); v=unit(np.cross(t[0],V(0,0,1) if abs(t[0][2])<.9 else V(1,0,0)))
    for i in range(len(p)): v=unit(v-t[i]*(v@t[i])); u[i]=v
    return t,u,np.cross(t,u)
def pipe(m,mat,p,r,k=8,uv=(1,1),col=(0,1,.5,0),ext=(0,0),caps=True,shape=None):
    """A tube along p. shape(angle) can scale its cross-section."""
    p=np.asarray(p,F); n=len(p); r=np.broadcast_to(np.asarray(r,F),(n,)); t,u,w=frames(p); a=np.linspace(0,2*np.pi,k+1); ca,sa=np.cos(a),np.sin(a); s=np.ones(k+1) if shape is None else shape(a); L=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))])
    N=u[:,None]*ca[None,:,None]+w[:,None]*sa[None,:,None]; P=p[:,None]+N*(r[:,None]*s[None])[...,None]; U=np.stack(np.broadcast_arrays((a/(2*np.pi))[None]*uv[0],L[:,None]*uv[1]),-1); i,j=np.mgrid[0:n-1,0:k]; q=i*(k+1)+j; T=np.stack([q,q+1,q+k+2,q+k+1],-1).reshape(-1,4); tri=np.concatenate([T[:,[0,1,2]],T[:,[0,2,3]]])
    c=np.asarray(col,F); c=np.repeat(c,k+1,0) if c.ndim==2 else c; e=np.asarray(ext,F); e=np.repeat(e,k+1,0) if e.ndim==2 else e; m.add(mat,P.reshape(-1,3),N.reshape(-1,3),tri,U.reshape(-1,2),c,e)
    if caps:
        for e_,sg in((0,-1),(n-1,1)):
            if r[e_]<.0015: continue
            q=np.concatenate([P[e_,:k],p[e_:e_+1]]); f=np.stack([np.arange(k),(np.arange(k)+1)%k,np.full(k,k)],1); m.add(mat,q,t[e_]*sg,f if sg>0 else f[:,::-1],np.concatenate([np.stack([.5+.4*ca[:k],.5+.4*sa[:k]],1),[[.5,.5]]]),c[e_*(k+1)] if c.ndim==2 else c,e[e_*(k+1)] if e.ndim==2 else e)
    return m
def lathe(m,mat,prof,k=24,at=(0,0,0),turn=None,col=(0,1,.5,0),ext=(0,0),wob=None,uv=(1,1)):
    pr=np.asarray(prof,F); n=len(pr); a=np.linspace(0,2*np.pi,k+1); g=np.gradient(pr,axis=0); nr=unit(np.stack([g[:,1],-g[:,0]],1)); L=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(pr,axis=0),axis=1))]); s=1+(0 if wob is None else wob(a[None],pr[:,1:2]))
    R=pr[:,:1]*s; P=np.stack([R*np.cos(a),R*np.sin(a),np.broadcast_to(pr[:,1:2],(n,k+1))],-1).reshape(-1,3); N=np.stack([nr[:,:1]*np.cos(a),nr[:,:1]*np.sin(a),np.broadcast_to(nr[:,1:2],(n,k+1))],-1).reshape(-1,3); i,j=np.mgrid[0:n-1,0:k]; q=i*(k+1)+j; T=np.stack([q,q+1,q+k+2,q+k+1],-1).reshape(-1,4); tri=np.concatenate([T[:,[0,1,2]],T[:,[0,2,3]]]); U=np.stack(np.broadcast_arrays(a[None]/(2*np.pi)*uv[0],L[:,None]*uv[1]),-1).reshape(-1,2)
    c=np.asarray(col,F); c=np.repeat(c,k+1,0) if c.ndim==2 else c; Rm=np.eye(3,dtype=F) if turn is None else turn; m.add(mat,P@Rm.T+V(at),N@Rm.T,tri,U,c,ext); return m
def grid(m,mat,f,nu,nv,uv=(1,1),col=None,ext=(0,0),two=False):
    """A sheet: f(u,v) gives points for arrays of u and v from 0 to 1."""
    u,v=np.meshgrid(np.linspace(0,1,nu+1,dtype=F),np.linspace(0,1,nv+1,dtype=F)); u,v=u.ravel(),v.ravel(); p=f(u,v).astype(F); e=1e-3; N=unit(np.cross(f(u+e,v)-f(u-e,v),f(u,v+e)-f(u,v-e))); i,j=np.mgrid[0:nv,0:nu]; q=i*(nu+1)+j; T=np.stack([q,q+1,q+nu+2,q+nu+1],-1).reshape(-1,4); tri=np.concatenate([T[:,[0,1,2]],T[:,[0,2,3]]]); c=None if col is None else col(u,v) if callable(col) else col
    m.add(mat,p,N,tri,np.stack([u*uv[0],v*uv[1]],1),c,ext)
    if two: m.add(mat,p,-N,tri[:,::-1],np.stack([u*uv[0],v*uv[1]],1),c,ext)
    return m
def board(m,mat,size,at=(0,0,0),turn=None,rng=None,bevel=.18,wear=1.,seg=5,ext=None,moss=0.,ao=1.):
    """One hand-cut board, longest along x: rounded corners, a slight bend, chipped ends, grain along its length."""
    r=rng if rng is not None else np.random; L,W,H=size; b=min(W,H)*bevel; q=[(W/2-b,-H/2),(W/2,-H/2+b),(W/2,H/2-b),(W/2-b,H/2),(-W/2+b,H/2),(-W/2,H/2-b),(-W/2,-H/2+b),(-W/2+b,-H/2)]; q=np.array(q+[q[0]],F); per=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))]); xs=np.concatenate([[-L/2,-L/2+b],np.linspace(-L/2+b,L/2-b,seg+1)[1:-1],[L/2-b,L/2]]); s=np.array([1-1.4*b/W]+[1]*(len(xs)-2)+[1-1.4*b/W]); h=np.array([1-1.4*b/H]+[1]*(len(xs)-2)+[1-1.4*b/H]); ph=r.random(6)*9
    n=len(xs); w=1+.05*wear*np.sin(xs/L*5+ph[0]); P=np.zeros((n,9,3),F); P[...,0]=xs[:,None]+wear*.012*np.sin(q[:,0]/W*7+ph[1])[None]*np.sign(xs)[:,None]*(np.abs(xs)>L/2-b*1.01)[:,None]; P[...,1]=q[None,:,0]*(s*w)[:,None]+(wear*.010*L*np.sin(xs/L*3+ph[2]))[:,None]; P[...,2]=q[None,:,1]*h[:,None]+(wear*.008*L*np.sin(xs/L*4+ph[3]))[:,None]
    N=np.zeros((9,3),F); c=np.array([(1,-1),(1,-1),(1,1),(1,1),(-1,1),(-1,1),(-1,-1),(-1,-1),(1,-1)],F); mix=np.array([(0.35,1),(1,.35),(1,.35),(.35,1),(.35,1),(1,.35),(1,.35),(.35,1),(.35,1)]); N[:,1:]=c*mix; N=unit(N); N=np.broadcast_to(N,(n,9,3)).copy(); N[0,:,0]=-.7; N[-1,:,0]=.7; N=unit(N)
    k=int(r.random()*5); v0=r.random(); U=np.zeros((n,9,2),F); U[...,0]=(k+.08+.84*np.clip((q[None,:,0]/W+.5)*.8+.2*(np.abs(q[None,:,1])/H),0,1))/5; U[...,1]=v0+xs[:,None]/2.; i,j=np.mgrid[0:n-1,0:8]; a=i*9+j; T=np.stack([a,a+1,a+10,a+9],-1).reshape(-1,4); tri=np.concatenate([T[:,[0,2,1]],T[:,[0,3,2]]]); C=np.zeros((n,9,4),F); C[...,1]=ao; C[...,2]=.62; C[...,3]=moss; C[[0,-1],:,2]=.8
    R=np.eye(3,dtype=F) if turn is None else turn; at=V(at); e=(r.random(),0) if ext is None else ext; f=lambda X:X.reshape(-1,3)@R.T; m.add(mat,f(P)+at,f(N),tri,U.reshape(-1,2),C.reshape(-1,4),e)
    for z,sg in((0,-1),(n-1,1)): # end grain
        o=np.arange(8); tr=np.stack([np.zeros(6,int),o[1:7],o[2:8]],1); m.add(mat,f(P[z,:8])+at,R@V(sg,0,0),tr if sg>0 else tr[:,::-1],np.stack([(k+.5+q[:8,0]*.2)/5,v0+q[:8,1]*.4],1),(0,ao*.85,.45,moss),e)
    return m
def between(m,mat,a,b,w,h,roll=0.,side=None,**kw):
    """A board from a to b, w wide and h thick; side says which way the width goes."""
    a,b=V(a),V(b); x=unit(b-a); y=unit(np.cross(V(0,0,1) if abs(x[2])<.97 else V(0,1,0),x)) if side is None else unit(V(side)-x*float(V(side)@x)); R=np.stack([x,y,np.cross(x,y)],1)@rot('x',roll); return board(m,mat,(float(np.linalg.norm(b-a)),w,h),(a+b)/2,R,**kw)
