# Cloth, card, letters and the plywood moon, all drawn here. python -I cards.py <textures folder>
import sys,site,glob,os,json; sys.path.append(site.getusersitepackages())
import numpy as np,cv2
O=sys.argv[1]; N=1024; g=np.random.default_rng(3); y,x=np.mgrid[0:N,0:N].astype(np.float32)/N
def cloud(f,seed,n=4):
    r=np.random.default_rng(seed); o=np.zeros((N,N),np.float32); a=1
    for i in range(n): k=int(f*2**i); s=r.random((k,k),np.float32); s=np.pad(s,2,mode='wrap'); b=cv2.resize(s,None,fx=N/k,fy=N/k,interpolation=cv2.INTER_CUBIC); m=int(2*N/k); o+=a*b[m:m+N,m:m+N]; a*=.5
    o-=o.min(); return o/o.max()
def save(n,rgb,height,strength=2.5):
    cav=np.clip(.5+(height-cv2.GaussianBlur(height,(0,0),9,borderType=cv2.BORDER_REFLECT))*3+.35,0,1); gx=(np.roll(height,-1,1)-np.roll(height,1,1))*N/256*strength; gy=(np.roll(height,-1,0)-np.roll(height,1,0))*N/256*strength; nn=np.dstack([-gx,gy,np.ones_like(gx)]); nn/=np.linalg.norm(nn,axis=2,keepdims=True)
    c=np.dstack([np.clip(rgb,0,1),cav]); cv2.imwrite(f'{O}/{n}_c.png',(c[:,:,[2,1,0,3]]*255).astype(np.uint8)); cv2.imwrite(f'{O}/{n}_n.png',((nn[:,:,::-1]*.5+.5)*255).astype(np.uint8))
# wool: a twill with pulled threads and a few darns
T=64; u=np.modf(x*T)[0]; v=np.modf(y*T)[0]; tw=np.floor(x*T)+np.floor(y*T); over=(tw%4<2); th=np.where(over,np.sin(v*np.pi),np.sin(u*np.pi))*(.8+.2*cloud(48,1)); h=th*.6+cloud(6,2)*.7+g.random((N,N))*.10; save('cloth',np.dstack([.42+.3*h]*3)*(.85+.3*cloud(5,4))[...,None],h*.4)
# knit: rows of small v
K=26; a=np.modf(x*K)[0]-.5; b=np.modf(y*K*1.25+np.abs(a)*1.1)[0]-.5; h=np.exp(-(b/.30)**2)*(1-np.abs(np.abs(a)-.25)*1.6); h=h*.8+.12*np.sin((np.abs(a)*3+b*4)*12)*(h>.3)+cloud(8,6)*.25; save('knit',np.dstack([.35+.5*h]*3),h*.6)
# leather: worn, with creases
h=cloud(5,7)*.7+np.abs(cloud(18,8)-.5)*1.1; save('leather',np.dstack([.35+.35*h+.1*cloud(3,9)]*3),h*.5)
# brown card: flutes show through, stains
h=.12*np.sin(x*N/9)+cloud(4,10)*.5+g.random((N,N))*.05; s=cloud(3,11); save('card',np.dstack([.52+.18*h,.38+.14*h,.24+.10*h])*(.7+.5*s)[...,None],h*.35)
# letter: a line of writing nobody can read, a stamp
im=np.ones((N,N,3),np.float32)*[.74,.66,.50]; im*=(.75+.35*cloud(4,12))[...,None]; im=np.ascontiguousarray(im.astype(np.float32))
for r in range(4):
    p=[(int(150+i*9),int(470+r*95+18*np.sin(i*1.7+r)*g.uniform(.2,1.2))) for i in range(int(g.uniform(30,62)))]; cv2.polylines(im,[np.array(p,np.int32)],False,(.12,.10,.12),6,cv2.LINE_AA)
cv2.rectangle(im,(760,90),(930,300),(.16,.30,.30),-1); cv2.circle(im,(845,195),52,(.62,.60,.46),-1); cv2.line(im,(0,0),(512,560),(.45,.38,.28),5,cv2.LINE_AA); cv2.line(im,(1023,0),(512,560),(.45,.38,.28),5,cv2.LINE_AA); save('letter',im,im.mean(2)*.2)
# paper eye: a ring drawn twice by hand
im=np.ones((N,N,3),np.float32)*[.86,.82,.70]; im*=(.82+.25*cloud(6,13))[...,None]; im=np.ascontiguousarray(im.astype(np.float32))
for k in range(5): a=np.linspace(0,6.6,90)+k; r=430-18*k+16*np.sin(a*3+k)+g.normal(0,3,90); cv2.polylines(im,[np.stack([512+r*np.cos(a),512+r*np.sin(a)],1).astype(np.int32)],False,(.10,.09,.09),9,cv2.LINE_AA)
for k in range(22): a=g.uniform(0,6.28); r=g.uniform(250,390); cv2.line(im,(int(512+r*np.cos(a)),int(512+r*np.sin(a))),(int(512+(r+60)*np.cos(a+.1)),int(512+(r+60)*np.sin(a+.1))),(.42,.38,.33),4,cv2.LINE_AA)
save('eyecard',im,im.mean(2)*.2)
# the moon: plywood, brushed white in circles, craters outlined in pencil
d=np.hypot(x-.5,y-.5); a=np.arctan2(y-.5,x-.5); br=np.sin(d*380+6*cloud(6,14))*.03+np.sin(a*160+d*30)*.02; im=(.80+br+.22*(cloud(5,15)-.5)+.12*(cloud(22,16)-.5)); im=np.dstack([im*1.0,im*.985,im*.90]); im*=(1-.35*np.clip((d-.36)/.14,0,1))[...,None]; im=np.ascontiguousarray(im.astype(np.float32))
for i in range(34):
    r=int(g.choice([14,22,36,60,92],p=[.35,.27,.2,.12,.06])); q=g.uniform(0,.40)*N; t=g.uniform(0,6.28); c=(int(512+q*np.cos(t)),int(512+q*np.sin(t))); L=im.copy(); cv2.circle(L,c,r,(.52,.55,.52),-1,cv2.LINE_AA); cv2.circle(L,(c[0]+r//5,c[1]+r//5),int(r*.78),(.66,.67,.61),-1,cv2.LINE_AA); im=im*.45+L*.55; im=np.ascontiguousarray(im)
    for k in range(2): e=np.linspace(0,6.5,40)+k; w=r+g.normal(0,1.6,40); cv2.polylines(im,[np.stack([c[0]+w*np.cos(e),c[1]+w*np.sin(e)],1).astype(np.int32)],False,(.22,.24,.24),3,cv2.LINE_AA)
save('moon',im,im.mean(2)*.2)
M={os.path.basename(p)[:-6]:[float(v) for v in ((cv2.imread(p)[:,:,::-1]/255.)**2.2).mean((0,1))] for p in sorted(glob.glob(O+'/*_c.png'))}; json.dump(M,open(O+'/means.json','w'),indent=0); print(len(M))
