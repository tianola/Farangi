# the grey town in the gorge: everything is a stage set, only the telephone has a colour
FOG.update(colour=(.235,.24,.228),k=.0070,power=1.2,near=9.,low=(-75.,2.,2.8)); LIT=.62; SUN_=2.6; SUNTO=(9,17,-20); PAPER=.10
COL['call_red']=(.62,.10,.02)
_dress=dress
def dress(m):
    _dress(m)
    if m.name in KEEP or 'call_red' in m.name or 'paper' in m.name: return
    t=m.node_tree
    for b in [n for n in t.nodes if n.type=='BSDF_PRINCIPLED']:
        i=b.inputs['Base Color']
        if i.links: h=node(t,'HueSaturation'); h.inputs['Saturation'].default_value=0; o=i.links[0].from_socket; t.links.new(o,h.inputs['Color']); t.links.new(h.outputs[0],i)
        else: c=i.default_value; g=.3*c[0]+.59*c[1]+.11*c[2]; i.default_value=(g*1.02,g,g*.95,1)
        if 'amber' in m.name: b.inputs['Emission Color'].default_value=(.93,.90,.74,1)
FL=[2,3,1,4,2,3,1,2]
def wallx(side,y,z,gap=21.,seed=0): return side*(gap+rock(y,z,5.+side+seed)*.55)+4.5*math.sin((y-10)/46)
def city(gap=21.,y0=-26,y1=215,z0=-95,z1=120,eye=(0,0,0),skip=lambda sd,y,z:False,people=.3):
    for sd in(-1,1):
        f=lambda u,v:(wallx(sd,y0-14+(y1-y0+30)*u,z0-10+(z1-z0+30)*v,gap)+sd*1.2,y0-14+(y1-y0+30)*u,z0-10+(z1-z0+30)*v); s.grid((lambda u,v:f(1-u,v)) if sd>0 else f,170,150,'cliff')
        y=y0; c=0
        while y<y1:
            z=z0+R.uniform(0,9); k=R.randrange(8)
            while z<z1:
                k=(k+R.choice((1,2,3,5)))%8; e=R.uniform(.96,1.12); x=wallx(sd,y,z+4,gap); q=(x-sd*R.uniform(1.4,3.4),y+R.uniform(-.6,.6),z)
                if not skip(sd,y,z):
                    t=(90 if sd<0 else -90)+R.uniform(-9,9); put(HO[k],q,t,e)
                    if y<58 and abs(z)<26 and R.random()<people: d=M.Rotation(math.radians(t),4,'Z')@V((R.choice((-1.9,1.9)),-1.05,.12)); stare(R.randrange(7),V(q)+d*e,eye,0,1.05)
                z+=(FL[k]*2.95+4.6)*e
            y+=6.1; c+=1
def wire(a,b,r=.02): s.tube([a,b],r,'iron',5)
def papermoon(at,rad):
    x,y,z=at; n=64; s.face([(x+rad*math.cos(6.2832*i/n),y,z+rad*math.sin(6.2832*i/n)) for i in range(n)],'moonpaper'); ring(s,(x,y,z),(0,-1,0),rad,.16,'wood_shutter#crate',64,6)
    for q in(-.62,.62): wire((x+rad*q,y,z+rad*.78),(x+rad*q,y,z+160),.13)
glow('moonpaper',(.86,.86,.78),1.15)
def ceiling(ys,z,x=0,p=0,size=1.):
    for i,y in enumerate(ys):
        o=put(TL,(x+4.5*math.sin((y-10)/46),y,z),90 if i%2 else 82,size)
        if p: light('AREA',(x+4.5*math.sin((y-10)/46),y,z-.3),(.92,.96,.86),p,2.4,to=(x,y,0),shadow=i<4)
def flat(k,at,turn,size=1.): # a house that is only its front, held up from behind
    put(HO[k],at,turn,size,stretch=(1,.018,1)); old=s.at; s.at=M.Translation(V(at))@M.Rotation(math.radians(turn),4,'Z')@M.Scale(size,4); h=FL[k]*2.9+1.5
    for x in(-1.35,1.35): s.tube([(x,.16,.1),(x,.16,h)],.07,'wood_shutter#crate',4); s.tube([(x,.16,h*.86),(x,3.1,.1)],.07,'wood_shutter#crate',4); s.tube([(x,.16,.16),(x,3.2,.16)],.07,'wood_shutter#crate',4)
    for z in(.9,h*.5,h*.86): s.tube([(-1.8,.2,z),(1.8,.2,z)],.06,'wood_shutter#crate',4)
    for x in(-1.35,1.35): s.box((x-.35,2.7,.16),(x+.35,3.2,.5),'rough_linen#sand')
    s.at=old
def hung(k,at,turn,size=1.,up=60): # another front, still hanging from the ropes of the theatre
    put(HO[k],at,turn,size,stretch=(1,.018,1)); q=M.Rotation(math.radians(turn),4,'Z'); h=(FL[k]*2.95+1.2)*size
    for x in(-1.5,1.5): p=V(at)+q@V((x*size,0,h)); wire(p,p+V((0,0,up)),.045)
def ph2(s_): phone(s_); s_.m=['gloss#call_red' if q=='gloss#old_orange' else q for q in s_.m]
P2=proto(ph2,'phone2')
def ring_(at,turn=0,k=1.08): put(P2,at,turn,k); light('POINT',V(at)+V((.05,-.12,2.05)),(1,.42,.16),46,.08)
def span(a,b,sag,w=1.6): bridge(s,a,b,sag,w); a=V(a);b=V(b); return lambda q:a+(b-a)*q-V((0,0,sag*4*q*(1-q)))
def finish(name,fov,exposure): s.build(name); light('SUN',(0,0,50),(.95,.97,.90),SUN_,.12,to=SUNTO); sky(strength=.62,top=(.30,.30,.285),low=(.22,.225,.215)); shoot(f'{OUT}/mix-{SHOT}.jpg',EYE,AIM,fov,exposure,samples=int(A[4]))
