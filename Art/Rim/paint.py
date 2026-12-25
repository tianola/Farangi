# Turns photographed materials into brushed ones: strokes that follow the grain, few tones, and a relief worked out from the same strokes.
import sys,os,glob,site,concurrent.futures as f
sys.path.append(site.getusersitepackages())
import numpy as np,cv2
src,out=sys.argv[1:3]; os.makedirs(out,exist_ok=True); N=1024
def blur(a,s):
    k=int(s*3)|1; p=k; b=cv2.copyMakeBorder(a,p,p,p,p,cv2.BORDER_WRAP); return cv2.GaussianBlur(b,(k,k),s)[p:-p,p:-p]
def strokes(im,r,sharp=8.):
    """Anisotropic Kuwahara: every point takes the calmest of eight sectors, stretched along the local grain."""
    g=im.mean(2); gx=cv2.Sobel(np.pad(g,2,mode='wrap'),cv2.CV_32F,1,0)[2:-2,2:-2]; gy=cv2.Sobel(np.pad(g,2,mode='wrap'),cv2.CV_32F,0,1)[2:-2,2:-2]
    E,F,G=blur(gx*gx,3.),blur(gx*gy,3.),blur(gy*gy,3.); d=np.sqrt((E-G)**2+4*F*F); l1,l2=(E+G+d)/2,(E+G-d)/2; t=np.arctan2(l1-E,F+1e-9); A=np.clip((l1-l2)/(l1+l2+1e-9),0,1); a=r*(1+A)[...,None]; b=(r/(1+A))[...,None]
    ys,xs=np.mgrid[0:N,0:N]; ct,st=np.cos(t),np.sin(t); num=np.zeros_like(im); den=np.zeros((N,N,1),np.float32)
    rings=[(q/3.,h) for q in(1,2,3) for h in range(3)]
    for k in range(8):
        m=np.zeros_like(im); s=np.zeros_like(im); w=0.
        for q,h in rings:
            an=(k+(h-1)*.33)*np.pi/4; u,v=q*np.cos(an)*a[...,0],q*np.sin(an)*b[...,0]; x=np.mod(xs+u*ct-v*st,N).astype(np.float32); y=np.mod(ys+u*st+v*ct,N).astype(np.float32); c=im[y.astype(int)%N,x.astype(int)%N]; z=np.exp(-q*q); m+=c*z; s+=c*c*z; w+=z
        m/=w; v=np.abs(s/w-m*m).sum(2,keepdims=True); z=1./(1.+(v*3000.)**(sharp*.5)); num+=m*z; den+=z
    return num/den
def one(job):
    name,size,r,passes,sat,flat=job; g=lambda k:glob.glob(f'{src}/{name}/**{k}*_2k.*')[0]
    im=cv2.resize(cv2.imread(g('diff')),(N,N),interpolation=cv2.INTER_AREA).astype(np.float32)/255; h=cv2.imread(g('disp'),cv2.IMREAD_UNCHANGED); h=cv2.resize(h if h.ndim==2 else h[...,0],(N,N),interpolation=cv2.INTER_AREA).astype(np.float32); h=(h-h.min())/(h.max()-h.min()+1e-9)
    im=im-blur(im,120.)*flat+im.mean((0,1))*flat; both=np.dstack([im,h]); 
    for i in range(passes): both=np.dstack([strokes(both[...,:3],r),0*h]) if 0 else np.dstack([strokes(np.clip(both,0,1)[...,:4],r)])
    c,hh=both[...,:3],both[...,3]; m=c.mean(2,keepdims=True); c=m+(c-m)*sat; big=blur(c,9.); c=np.clip(big+(c-big)*1.35,0,1)
    cav=np.clip((hh-blur(hh,14.))*3.2,-.5,.5); c=np.clip(c*(1+.75*cav[...,None])+np.maximum(cav,0)[...,None]*.06,0,1)
    s=blur(hh,1.2); dx=(np.roll(s,-1,1)-np.roll(s,1,1))*size; dy=(np.roll(s,-1,0)-np.roll(s,1,0))*size; n=np.dstack([-dx,dy,np.ones_like(dx)]); n/=np.linalg.norm(n,axis=2,keepdims=True)
    a=np.clip(.5+cav,0,1); cv2.imwrite(f'{out}/{name}_c.png',np.dstack([c*255,a*255]).astype(np.uint8)); cv2.imwrite(f'{out}/{name}_n.png',((n[...,::-1]*.5+.5)*255).astype(np.uint8)); return name,c.mean((0,1))[::-1].round(3).tolist()
J=[('bark_willow',16,7,2,1.1,.7),('bark_brown_02',16,7,2,1.1,.7),('japanese_camphor_bark',16,7,2,1.1,.7),('moss_wood',14,6,2,1.1,.7),('mossy_rock',14,8,2,1.1,.7),('forest_leaves_02',14,5,2,1.1,.7),('forest_floor',14,5,2,1.1,.7),('leafy_grass',14,5,2,1.1,.7),('weathered_planks',14,6,2,1.1,.6),('wood_planks_grey',14,6,2,1.2,.6),('old_planks_02',14,6,2,1.2,.6),('lichen_rock',14,8,2,1.1,.8),('rock_face_03',14,8,2,1.1,.8),('mossy_sandstone',14,8,2,1.1,.8)]
if __name__=='__main__':
    with f.ProcessPoolExecutor(7) as ex: [print(*r) for r in ex.map(one,J)]
