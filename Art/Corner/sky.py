import sys,os,site; sys.path.append(site.getusersitepackages()); import numpy as np
src,out=sys.argv[1:3]; os.makedirs(out,exist_ok=True)
for f in sorted(os.listdir(src)):
    d=open(f'{src}/{f}','rb').read(); i=d.index(b'\n\n')+2; j=d.index(b'\n',i); H,W=int(d[i:j].split()[1]),int(d[i:j].split()[3]); p=j+1; I=np.zeros((H,W,4),np.uint8)
    for y in range(H):
        p+=4
        for c in range(4):
            q=0
            while q<W:
                k=d[p]; p+=1
                if k>128: I[y,q:q+k-128,c]=d[p]; p+=1; q+=k-128
                else: I[y,q:q+k,c]=np.frombuffer(d,np.uint8,k,p); p+=k; q+=k
    # the sun itself is a light in the scene; left in the picture it would light everything twice
    I[...,3]=np.minimum(I[...,3],128+4)
    open(f'{out}/{f}','wb').write(b'#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y %d +X %d\n'%(H,W)+I.tobytes())
