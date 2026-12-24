import sys,os,site,math,random; sys.path.append(site.getusersitepackages())
from PIL import Image,ImageDraw,ImageFilter
import numpy as np
parts,skin,hdri,out=sys.argv[1:5]; T=out+'/Textures'
def mr(name,d,m,n,ao=255,bright=1.):
    im=Image.open(f'{parts}/{d}.png').convert('RGB'); im=im.point(lambda v:min(255,int(v*bright+ (10 if bright>1 else 0)))); im.save(f'{T}/{name}_diff.jpg',quality=93)
    r,g,b=Image.open(f'{parts}/{m}.png').convert('RGB').split(); Image.merge('RGBA',(b,Image.new('L',g.size,ao),Image.new('L',g.size,0),g.point(lambda v:255-v))).save(f'{T}/{name}_mask.png')
    Image.open(f'{parts}/{n}.png').convert('RGB').save(f'{T}/{name}_normal.jpg',quality=95)
mr('GEN4DR_INTERIOR','Image_0','Image_1','Image_2',120,1.7); mr('UCB_BOTTOM','Image_3','Image_4','Image_5'); mr('RB4_StampedEuro_black','Image_8','Image_9','Image_10')
Image.open(f'{parts}/Image_6.png').save(f'{T}/Riverside88_lights_diff.png')
Image.open(skin).convert('RGB').save(f'{T}/skin_diff.jpg',quality=95)
# lettuce leaf: pale rib at the foot, darker blade, branching veins; v runs from foot to rim
r=random.Random(1); n=1024; y,x=np.mgrid[0:n,0:n]/n; v=1-y; w=abs(x-.5)*2
base=np.stack([.78-.50*np.clip(v*1.5,0,1),.86-.34*np.clip(v*1.3,0,1),.55-.44*np.clip(v*1.7,0,1)],-1); im=Image.fromarray((base*255).clip(0,255).astype('uint8')); h=Image.new('L',(n,n),110); a,b=ImageDraw.Draw(im),ImageDraw.Draw(h)
def vein(px,py,an,L,wd):
    if L<14 or wd<.7: return
    for i in range(int(L/8)):
        qx,qy=px+math.sin(an)*8,py-math.cos(an)*8; a.line((px,py,qx,qy),fill=(196,216,140),width=max(1,int(wd))); b.line((px,py,qx,qy),fill=205,width=max(1,int(wd*1.4))); px,py=qx,qy; an+=r.uniform(-.09,.09); wd*=.985
        if i%5==3: vein(px,py,an+r.choice((-1,1))*r.uniform(.5,.9),L*.45,wd*.5)
vein(512,1023,0,950,30)
for i in range(9):
    for s in(-1,1): vein(512,960-i*95,s*r.uniform(.7,1.0),560-i*28,11)
im=im.filter(ImageFilter.GaussianBlur(1.3)); im.save(f'{T}/lettuce_diff.jpg',quality=92)
H=np.asarray(h.filter(ImageFilter.GaussianBlur(5)),float)/255+np.random.default_rng(2).normal(0,.004,(n,n)); gy,gx=np.gradient(H); N=np.stack([-gx*14,gy*14,np.ones_like(H)],-1); N/=np.linalg.norm(N,axis=-1,keepdims=True); Image.fromarray(((N*.5+.5)*255).astype('uint8')).save(f'{T}/lettuce_normal.jpg',quality=94)
# where the sun stands in each sky, so the light can come from the same place
import struct
for f in sorted(os.listdir(hdri)):
    d=open(f'{hdri}/{f}','rb').read(); i=d.index(b'\n\n')+2; j=d.index(b'\n',i); H_,W_=int(d[i:j].split()[1]),int(d[i:j].split()[3]); p=j+1; L=np.zeros((H_,W_))
    for yy in range(H_):
        assert d[p]==2 and d[p+1]==2; p+=4; row=np.zeros((4,W_),np.uint8)
        for c in range(4):
            q=0
            while q<W_:
                k=d[p]; p+=1
                if k>128: row[c,q:q+k-128]=d[p]; p+=1; q+=k-128
                else: row[c,q:q+k]=np.frombuffer(d,np.uint8,k,p); p+=k; q+=k
        L[yy]=row[:3].astype(float).sum(0)*np.exp2(row[3].astype(float)-136)
    s=L.reshape(H_//8,8,W_//8,8).mean((1,3)); a,b=np.unravel_index(s.argmax(),s.shape); print(f,'sun at u',round((b+.5)*8/W_,3),'elevation',round(90-(a+.5)*8/H_*180,1),'mean',round(L[:H_//2].mean()/3,3),'max',round(s.max()/3,1))
