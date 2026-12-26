import soundfile as sf, numpy as np, os
R=44100; D="Client/Assets/Gorge/Sound/Resources/GorgeSound/Footsteps/"
def ld(m,n): return sf.read(D+f"{m}/{n}.wav")[0].astype(np.float32)
out=[]
def add(a,at):
    i=int(at*R); 
    while len(out_)<i+len(a): out_.append(np.zeros(R,np.float32)) if False else None
out_=np.zeros(R*130,np.float32); t=.3
for m in ["moss","plank","stone","grate","wetstone"]:
    for sp,gap,n in (("walk",.52,7),("run",.30,10)):
        for i in range(n):
            for kind,off in (("land",0),("push",.06 if sp=="run" else .09)):
                a=ld(m,f"{kind}_{sp}_{i%4}"); j=int((t+off)*R); out_[j:j+len(a)]+=a
            t+=gap
        t+=.5
    t+=.7
out_=out_[:int((t+.5)*R)]; out_*=.85/np.abs(out_).max()
sf.write("Art/Sound/demo/footsteps-demo.wav",out_,R,subtype="PCM_16"); print(round(len(out_)/R,1),"s")
