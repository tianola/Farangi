# The rim we stand on, the walls of the abyss, and loose stones.
from clay import *
MOUND=(.35,2.35)
def height(x,y):
    """The ground, before the stone is chiselled."""
    p=np.stack([x,y,0*x],-1); h=.10*noise(p*.55,3)+.05*noise(p*1.5,4); d=np.sqrt(((x-MOUND[0])/1.25)**2+((y-MOUND[1])/1.0)**2); h=h+.50*np.clip(1-d*.62,0,1)**.8*ease(1.62,.55,d)
    h=h+1.5*ease(-3.4,-5.6,y+.35*np.sin(x*.8))+1.2*ease(5.2,7.5,x)*ease(1.5,-2,y)+.8*ease(-4.6,-6.4,x); return h
def edge(x): return 3.55+.45*np.sin(x*.9+.4)+.22*np.sin(x*2.3+1)-.045*x*x
NEAR=((-12.6,-8.6,-8.),(12.6,8.6,8.6))
def rim(wall,h=.088):
    """The ground, joined with the part of the walls that is close enough to need the same detail."""
    c=Clay(*NEAR,h); X,Y,Z=np.meshgrid(*c.ax,indexing='ij',copy=False,sparse=True); hx=height(*np.meshgrid(c.ax[0],c.ax[1],indexing='ij'))[:,:,None]
    under=.55*np.sin(np.clip(-Z,0,9)*1.15)*np.exp(-np.clip(-Z,0,9)*.12)+np.clip(-Z-3,0,9)*.35; out=(Y-(edge(X)-under))*.8; c.d[:]=smax((Z-hx)*.92,out,.55)
    q=np.stack(np.broadcast_arrays(X,Y,Z),-1).reshape(-1,3); w=np.concatenate([wall.at(q[i:i+2000000]) for i in range(0,len(q),2000000)]).reshape(c.d.shape); del q
    free=np.maximum(np.maximum(np.abs(X-.2)-7.4,Y-6.4),-Z-1.4)*.9; c.d=smin(c.d,smax(w,-free,1.),.5); del w,free
    back=(Y+5.7+.9*np.sin(X*.55+1)+.35*np.sin(Z*1.1+X)-.10*Z*(Z>0))*.85; c.d=smin(c.d,np.broadcast_to(back,c.d.shape).astype(F),1.1); c.d=c.d.astype(F)
    r=np.random.default_rng(4)
    for x,y,z,q in((-6.8,2.6,.2,1.7),(-7.9,.2,1.,2.1),(7.7,-.6,.4,1.9),(8.3,-3.,1.2,2.2),(-3.1,3.35,-.35,.75),(3.2,3.05,-.25,.62),(-6.,4.4,-1.6,1.4),(5.4,2.9,-1.7,1.3),(1.2,3.5,-1.3,1.1),(-1.4,3.6,-1.9,1.2),(-2.2,-3.7,.35,.75),(3.6,-4.,.5,.9),(4.6,-2.9,.1,.55)): c.ball((x,y,z),V(q,q*r.uniform(.8,1),q*r.uniform(.65,.9)),.3,rot('z',r.uniform(0,180))@rot('x',r.uniform(-25,25)),power=3.2)
    calm=lambda q:np.where((np.abs(q[:,0])<6.5)&(np.abs(q[:,1])<5),ease(.10,.8,np.abs(q[:,2]-height(q[:,0],q[:,1])))*.86+.14,1.)
    c.shape(lambda q:-.42*calm(q)*facets(q+.25*np.stack([noise(q*.7,i) for i in(1,2,3)],1),(1.25,1.25,.85),11,20.),.9); c.shape(lambda q:-.11*calm(q)*facets(q,(.45,.45,.32),21,20.)-.010*fbm(q*5.,5),.35)
    p,n,e,t=c.mesh(3); moss=ease(.50,.84,n[:,2]+.22*noise(p*1.1,31)+.10*noise(p*3.7,32))*ease(-6.5,-2.5,p[:,2]); air=np.clip(.86+e*.9,.3,1); return c,Mesh().add('rock',p,n,t,p[:,:2]*.4,np.stack([0*air,air,.5+.5*e,moss],1),(0,0))
def ring(z,a): # half width and half length of the abyss at a height, in a direction
    return 1.+.10*noise(np.stack([np.cos(a)*1.6,np.sin(a)*1.6,z*.07],-1),41)+.05*noise(np.stack([np.cos(a)*4.,np.sin(a)*4.,z*.2],-1),42)
CENTRE=(0,18.5); HALF=(10.8,17.5)
def shelf(z,a):
    """Ledges, a few to every wall: they push in towards the middle and drop back underneath."""
    q=(z+2.2*noise(np.stack([np.cos(a)*1.3,np.sin(a)*1.3,0*z],-1),51))/6.2; f=q-np.floor(q); k=_even(np.floor(q)); return (.35+.65*k)*(ease(0.,.86,f)*(1-ease(.90,.99,f)))
def _even(i): return _f(_hash(i.astype(np.int64),0*i.astype(np.int64),0*i.astype(np.int64),77))
from clay import _f,_hash
def walls(h=.25):
    c=Clay((-21,-3.,-46),(21,42,23),h); x,y=np.meshgrid(c.ax[0],c.ax[1],indexing='ij'); a=np.arctan2((y-CENTRE[1])/HALF[1],(x-CENTRE[0])/HALF[0]); d=np.sqrt(((x-CENTRE[0])/HALF[0])**2+((y-CENTRE[1])/HALF[1])**2); w=9.8+3.*np.abs(np.sin(a))**2
    for k,z in enumerate(c.ax[2]):
        Z=np.full_like(x,z); R=ring(Z,a)+np.clip(-z-10,0,40)*.006; s=shelf(Z,a)*2.1; c.d[:,:,k]=((R-d)*w-s)*.8
        top=10.2+15*np.clip(np.abs(x)/11,0,1)**1.5+2.*noise(np.stack([x*.18,y*.18,0*x],-1),61)-20*ease(8,2,y)*0; c.d[:,:,k]=smax(c.d[:,:,k],((z-top)*.8).astype(F),1.2)
    hole=lambda X,Y,Z:np.sqrt((X*.75)**2+((Z-1.5)*.62)**2)+0*Y-3.6 # the arch at the far end
    c.put(lambda X,Y,Z:np.maximum(hole(X,Y,Z),30-Y),.9,(-8,27,-8),(8,42,9),cut=True)
    c.shape(lambda q:-1.25*facets(q+.9*np.stack([noise(q*.25,i) for i in(1,2,3)],1),(3.6,3.6,2.7),71,20.),2.2); c.shape(lambda q:-.32*facets(q,(1.25,1.25,.9),81,19.)-.05*fbm(q*1.6,82),.9)
    p,n,e,t=c.mesh(3); moss=ease(.45,.85,n[:,2]+.25*noise(p*.5,33)+.12*noise(p*1.7,34)); air=np.clip(.86+e*.8,.3,1); m=p[t].mean(1); lo,hi=V(NEAR[0])+.35,V(NEAR[1])-.35; t=t[~((m>lo)&(m<hi)).all(1)]; u,inv=np.unique(t,return_inverse=True); p,n,e,moss,air=p[u],n[u],e[u],moss[u],air[u]; return c,Mesh().add('wall',p,n,inv.reshape(-1,3),p[:,:2]*.2,np.stack([0*air,air,.5+.5*e,moss],1),(0,0))
def stone(seed,h=.045):
    r=np.random.default_rng(seed); c=Clay((-1.3,-1.3,-1.1),(1.3,1.3,1.1),h); N=unit(r.normal(size=(13,3))); N=np.concatenate([N,[[0,0,1]]]); D=r.uniform(.62,.95,14); D[-1]=.55; X,Y,Z=c.grid(); q=np.stack([X*n[0]+Y*n[1]+Z*n[2]*1.25-d for n,d in zip(N,D)]); k=11.; c.d=(np.log(np.exp(q*k).sum(0))/k).astype(F); c.shape(lambda p:-.05*facets(p,(.4,.4,.3),seed+5,12.)-.012*fbm(p*6,seed),.3); p,n,e,t=c.mesh(2); air=np.clip(.85+e*.8,.3,1); return Mesh().add('rock',p,n,t,p[:,:2]*.4,np.stack([0*air,air,.5+.5*e,ease(.55,.9,n[:,2]+.2*noise(p*2,seed))],1),(0,0))
