EYE=(1.7,-9.6,2.25); AIM=(-.3,10,3.1); FOG.update(colour=(.125,.085,.10),k=.0050,power=1.2,near=18.,low=(-60.,0.,2.4))
# terraces on the lip of the gorge; the town hangs on the other side of it
def ground(u,v):
    x=-34+68*u; y=-14+36*v; e=17+2.2*math.sin(x*.16)+1.3*noise.noise(V((x*.2,3,1))); d=max(0,y-e); return (x,min(y,e+1.2+.1*d),(-.05*0+.07*noise.noise(V((x*.4,y*.4,2)))-d*14+(max(0,-x-7)*.10)))
s.grid(ground,130,130,'leafy_grass',(22,12))
wall_=lambda u,v:(-150+340*u,112+rock(-150+340*u,-90+142*v,5.,1.5)*1.3+18*abs(u-.5)+max(0,v-.6)*30,-90+142*v-(12+16*math.sin(u*9+2.6)+4*math.sin(u*31))*v**4); s.grid(lambda u,v:wall_(1-u,v),200,130,'cliff')
for lv in range(12):
    x=-120+R.uniform(0,9); v=.34+lv*.056
    while x<150:
        if R.random()<.88: q=wall_((x+150)/340,v); put(HO[R.randrange(8)],(x,q[1]-2.6,q[2]),R.uniform(-14,14),R.uniform(1.2,1.6))
        x+=R.uniform(8.5,15)
for x in range(-110,140,9): q=wall_((x+150)/340,1.); put(HO[R.randrange(8)],(x,q[1]+2,q[2]-1),R.uniform(-20,20),R.uniform(1.4,2.2))
# beds, the farmhouse, the glass dome
for r in range(5):
    y=-4.2+r*2.5; s.grid(lambda u,v:(-6.4+9.6*u,y-.62+1.24*v,.10+.24*math.sin(v*3.1416)+.05*noise.noise(V((u*22,v*3,r)))),70,8,'brown_mud_02',(4.8,.6))
    for i in range(16):
        x=-6.0+i*.60
        if r in(1,3) and i%2==0: put(PK,(x,y,.28),R.uniform(0,360),R.uniform(.22,.38))
        elif r not in(1,3): put('lettuce',(x,y,.30),R.uniform(0,360),R.uniform(1.4,1.9))
put(GR[0],(-10.6,8.4,.45),38,1.08); put(GR[3],(-14.6,1.2,.7),66,.95)
t_=(1+5**.5)/2; P=[V(p).normalized() for p in((-1,t_,0),(1,t_,0),(-1,-t_,0),(1,-t_,0),(0,-1,t_),(0,1,t_),(0,-1,-t_),(0,1,-t_),(t_,0,-1),(t_,0,1),(-t_,0,-1),(-t_,0,1))]; F=[(0,11,5),(0,5,1),(0,1,7),(0,7,10),(0,10,11),(1,5,9),(5,11,4),(11,10,2),(10,7,6),(7,1,8),(3,9,4),(3,4,2),(3,2,6),(3,6,8),(3,8,9),(4,9,5),(2,4,11),(6,2,10),(8,6,7),(9,8,1)]; F=[tuple(P[i] for i in f) for f in F]
for _ in range(2): F=[q for a,b,c in F for ab,bc,ca in(((a+b).normalized(),(b+c).normalized(),(c+a).normalized()),) for q in((a,ab,ca),(ab,b,bc),(ca,bc,c),(ab,bc,ca))]
C=V((8.6,5.2,.1)); rr=3.9
for f in F:
    if min(q.z for q in f)<-.05: continue
    s.face([C+q*rr for q in f],'clear')
    for a,b in((0,1),(1,2),(2,0)): s.tube([C+f[a]*rr,C+f[b]*rr],.04,'gloss#old_white',5)
lathe(s,[(4.1,0),(4.1,.35),(3.8,.42)],'gloss#old_orange',50,(C.x,C.y,0)); put('island_tree_02',(C.x,C.y,.2),40,1.05)
for i in range(16): a=i*.3927; put('lettuce',(C.x+2.7*math.cos(a),C.y+2.7*math.sin(a),.45),0,1.7)
light('POINT',(C.x,C.y,3.0),(1,.62,.30),420,.4)
for i,(x,y,o) in enumerate(((-3.6,-2.9,5),(2.7,-.45,-6),(-1.2,2.0,4),(1.4,4.6,0),(-5.2,4.5,8),(-2.8,7.2,0),(4.2,8.2,0))): stare(i,(x,y,.12),EYE,o,1.05,R.uniform(-4,4))
hero((.35,-5.1,.06),168,2.15); p=(4.6,-3.9,.03); put(PH,p,-26,1.08); light('POINT',(4.5,-4.0,2.05),(1,.6,.3),22,.08)
s.tube(bend([(4.6,-3.6,.03),(4.2,-2.6,.05),(4.9,-1.4,.05),(4.0,.4,.06),(4.4,3.,.05),(5.4,5,.1)],8),.028,'gloss#black',7)
put(DR,(3.4,13.2,.05),-10,1.15); light('POINT',(3.4,12.3,1.4),(1,.55,.25),50,.2); lampat(-7.6,3.6,0,.1); lampat(5.0,3.2,1,.05)
for x,y in((-9.2,1.6),(-8.6,.8)): put('wine_barrel_01',(x,y,.2),30,1.05)
put('crate_tomatoes',(-7.6,-1.6,.2),20,1.5); put(PK,(6.4,-5.6,.05),20,.62); put(PK,(5.6,-6.5,.05),90,.36)
def cable(a,b,sag): a=V(a);b=V(b); f=lambda q:a+(b-a)*q-V((0,0,sag*4*q*(1-q))); s.tube([f(i/40) for i in range(41)],.06,'iron',5); return f
for a,b,qs in(((-7,15,8.6),(30,100,26),(.16,.52)),((-7,16,8.6),(-60,104,20),(.4,))):
    f=cable(a,b,4)
    for q in qs: d=V(b)-V(a); put(CN,f(q),math.degrees(math.atan2(d.y,d.x))-90,1.35)
s.tube([(-7,15.4,0),(-7,15.4,9.6)],.3,'shell#old_cream',14)
for k in range(24): # edge of the last terrace
    x=-17+k*1.5; s.tube([(x,15.2,-.1),(x,15.2,.62)],.13,'shell#old_cream',8)
s.tube([(-17+i*.75,15.2,.66) for i in range(48)],.09,'gloss#old_orange',8)
s.build('Farm'); bpy.context.scene.eevee.shadow_resolution_scale=.5; moon((60,800,205),52); light('SUN',(0,0,50),(1,.47,.22),3.0,.02,to=(40,24,11)); light('SUN',(0,0,50),(.42,.56,.95),.35,.1,to=(10,30,34)); [setattr(l,'use_shadow',False) for l in bpy.data.lights if l.type=='SUN' and l.energy<1]; sky(strength=.8,top=(.022,.045,.12),low=(.42,.17,.10))
shoot(OUT+'/mix-farm.jpg',EYE,AIM,57,.55,samples=int(A[4]))
