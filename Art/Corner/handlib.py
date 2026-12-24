import bpy,json,math,numpy as np
from mathutils import Vector as V, Matrix as M
class Hand:
    """Right hand and forearm of the MakeHuman body, in a frame where x runs from index to little finger,
    y along the fingers and z out of the palm; metres, origin at the finger roots."""
    def __init__(s,d):
        P=[];UV=[];F=[];FU=[];g=None
        for l in open(d+'/base.obj'):
            t=l.split()
            if not t: continue
            if t[0]=='v': P.append([float(x) for x in t[1:4]])
            elif t[0]=='vt': UV.append([float(x) for x in t[1:3]])
            elif t[0]=='g': g=t[1]
            elif t[0]=='f' and g=='body':
                a=[x.split('/') for x in t[1:]]; F.append([int(x[0])-1 for x in a]); FU.append([int(x[1])-1 for x in a])
        P=np.array(P)*.1; s.UV=np.array(UV)
        sk=json.load(open(d+'/default.mhskel')); w=json.load(open(d+'/default_weights.mhw'))['weights']
        J={k:P[i].mean(0) for k,i in sk['joints'].items()}
        s.names=[b for b in sk['bones'] if b.endswith('.R') and b.split('-')[0].rstrip('.R').startswith(('finger','metacarpal','wrist','lowerarm','upperarm'))]
        s.W=np.zeros((len(P),len(s.names)))
        for i,b in enumerate(s.names):
            for v,x in w.get(b,[]): s.W[v,i]=x
        keep=s.W.sum(1)>.5; s.parent={b:sk['bones'][b]['parent'] for b in s.names}
        s.head={b:J[sk['bones'][b]['head']] for b in s.names}; s.tail={b:J[sk['bones'][b]['tail']] for b in s.names}
        k=[s.head[f'finger{i}-1.R'] for i in(2,3,4,5)]; wr=s.head['wrist.R']
        o=np.mean(k,0); y=(k[1]+k[2])/2-wr; y/=np.linalg.norm(y); x=k[3]-k[0]; x-=y*(x@y); x/=np.linalg.norm(x); z=np.cross(x,y)
        s.flip=((s.tail['finger1-3.R']-o)@z)<0
        s.R=np.stack([x,y,z]); s.o=o
        f=lambda p:(np.asarray(p)-o)@s.R.T
        s.P=f(P); s.head={b:f(p) for b,p in s.head.items()}; s.tail={b:f(p) for b,p in s.tail.items()}
        s.F=[(a,u) for a,u in zip(F,FU) if all(keep[i] for i in a)]
        s.palm=-1. if s.flip else 1.
        s.W/=np.maximum(s.W.sum(1,keepdims=True),1e-6)
    def pose(s,rot,elbow=None,thick=1.12):
        """rot: bone -> list of (axis, degrees); elbow: where the elbow is, in the hand's frame."""
        G={}
        def rotm(r):
            m=M.Identity(3)
            for a,d in r: m=M.Rotation(math.radians(d),3,V(a))@m
            return np.array(m)
        wr=s.head['wrist.R']
        arm=np.eye(3)
        if elbow is not None:
            a=V(s.head['lowerarm01.R']-wr).normalized(); b=V(np.asarray(elbow)-wr).normalized(); arm=np.array(a.rotation_difference(b).to_matrix())
        def get(b):
            if b in G: return G[b]
            if b.startswith(('lowerarm','upperarm')): G[b]=(arm,wr-arm@wr); return G[b]
            p=s.parent[b]; A,t=(np.eye(3),np.zeros(3)) if b=='wrist.R' or p not in s.names else get(p)
            r=rotm(rot.get(b,[])); h=s.head[b]; G[b]=(A@r,A@(h-r@h)+t); return G[b]
        out=np.zeros_like(s.P)
        for i,b in enumerate(s.names):
            A,t=get(b); out+=s.W[:,i:i+1]*(s.P@A.T+t)
        s.G=G
        return out
    def mesh(s,name,P,to=M.Identity(4),mirror=False,cut=None,det=1):
        """to: hand frame -> world. mirror makes the left hand. cut keeps the arm up to that many metres past the wrist."""
        Q=[to@V((-p[0] if mirror else p[0],p[1],p[2]*s.palm)) for p in P]
        used={};verts=[];faces=[];uvs=[]
        far=(s.P-s.head['wrist.R'])@((s.head['lowerarm01.R']-s.head['wrist.R'])/np.linalg.norm(s.head['lowerarm01.R']-s.head['wrist.R']))
        for a,u in s.F:
            if cut and max(far[i] for i in a)>cut: continue
            for i in a:
                if i not in used: used[i]=len(verts); verts.append(Q[i])
            f=[used[i] for i in a]; q=list(u)
            if (mirror != (s.palm<0)) != (det<0): f=f[::-1]; q=q[::-1]
            faces.append(f); uvs+=[tuple(s.UV[i]) for i in q]
        me=bpy.data.meshes.new(name); me.from_pydata(verts,[],faces); l=me.uv_layers.new(name='UVMap')
        for i,u in enumerate(uvs): l.data[i].uv=u
        me.polygons.foreach_set('use_smooth',[True]*len(faces)); me.update()
        o=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(o)
        m=o.modifiers.new('s','SUBSURF'); m.levels=m.render_levels=1
        return o
X=(1,0,0);Y=(0,1,0);Z=(0,0,1)
def curl(s,a,b,c,spread=0):
    r={}
    k=s.palm
    for i,e in zip((2,3,4,5),(0,4,6,10)):
        r[f'finger{i}-1.R']=[(X,(a+e)*k)]; r[f'finger{i}-2.R']=[(X,b*k)]; r[f'finger{i}-3.R']=[(X,c*k)]
    return r
