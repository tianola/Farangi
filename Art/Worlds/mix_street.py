FOG.update(colour=(.034,.066,.092),k=.0062,power=1.2,near=12.,low=(-80.,4.,2.6)); EYE=(cx(-9)+1.0,-10.6,2.35); AIM=(cx(20)+2.6,24,6.4)
s.grid(left,190,210,'cliff'); s.grid(lambda u,v:far(1-u,v),200,140,'cliff')
s.grid(lambda u,v:(cx(-30+190*v)-5.6+9.4*u,-30+190*v,.02*noise.noise(V((u*9,v*200,0)))),10,190,'cobblestone_floor_04',(4.7,95))
dirn=lambda y:math.degrees(math.atan(cx(y+1)-cx(y)))
for i in range(190):
    y=-30+i
    if y in(6,7): continue
    s.at=M.Translation((cx(y+.5)+3.9,y+.5,0))@M.Rotation(-math.radians(dirn(y)),4,'Z'); s.box((-.24,-.52,-.4),(.24,.52,.78),'rustic_stone_wall_02'); s.tube([(0,-.53,.86),(0,.53,.86)],.17,'shell#old_cream',10)
s.at=M.Identity(4); W_=5.4
y=-5.6; k=0
for i in(0,3,1,2,0,1,3,2,0,1,3,2,1,0,2,3): put(GR[i],(cx(y)-4.9,y,0),90-dirn(y)+R.uniform(-5,5),R.uniform(.94,1.04)); y+=W_+R.uniform(.1,.7)
for lv in range(1,9):
    z=5+lv*7.6; y=-8+R.uniform(0,5)
    while y<125: put(HO[R.randrange(8)],(cx(y)-3.6-z*.30-R.uniform(0,2),y,z+R.uniform(-1.6,1.6)),90-dirn(y)+R.uniform(-8,8),R.uniform(.9,1.1)); y+=R.uniform(6.2,9.5)
for n in range(15): y=4+n*7+R.uniform(-1,1); put(HO[R.randrange(8)],(cx(y)+8+R.uniform(0,3),y,-10.5-R.choice((0,3,8,13))),90+R.uniform(-8,8))
for lv in range(12):
    z=-60+lv*10.5; y=-40+R.uniform(0,9)
    while y<235:
        if R.random()<.86: put(HO[R.randrange(8)],(far((y+60)/320,(z+90)/230)[0]-2.4,y,z+R.uniform(-2.5,2.5)),-90+R.uniform(-14,14),R.uniform(1.05,1.35))
        y+=R.uniform(7,12.5)
bridge(s,(cx(38)-6,38,15),(66,60,17),5); bridge(s,(cx(20)+5,20,-9),(62,34,-16),6)
def cable(a,b,sag): a=V(a);b=V(b); f=lambda q:a+(b-a)*q-V((0,0,sag*4*q*(1-q))); s.tube([f(i/40) for i in range(41)],.045,'iron',5); return f
for a,b,sg,qs in(((cx(26)-6,26,19),(70,70,31),3,(.13,.55)),((cx(28)-6,29.6,19),(70,74,31),3,(.32,)),((cx(60)-9,60,40),(70,140,48),5,(.42,))):
    f=cable(a,b,sg)
    for q in qs: d=V(b)-V(a); p=f(q); put(CN,p,math.degrees(math.atan2(d.y,d.x))-90,1.2); light('POINT',p-V((0,0,3.6)),(1,.5,.16),160,.3)
put(WE,(cx(-1.2)-1.75,-1.6,.03),178-dirn(-3)*.6); bs=M.Translation((cx(-1.2)-1.75,-1.6,.03))@M.Rotation(math.radians(178-dirn(-3)*.6),4,'Z')
for x,yy,z,k in((-.32,1.12,.66,.40),(.40,1.0,.66,.30),(.32,1.72,.66,.34),(-.36,1.85,.66,.26),(.02,1.42,1.0,.27)): put(PK,bs@V((x,yy,z+.32)),R.uniform(0,360),k)
light('SPOT',bs@V((0,-2.6,.7)),(1,.72,.36),700,.1,to=bs@V((0,-14,.1)),angle=62)
hero((cx(-3.4)+1.05,-3.9,.02),172,2.15)
for y,sd,k in((-.6,1,1),(9.5,-1,0),(18.5,1,1),(29,-1,0),(41,1,1)): lampat(cx(y)+(3.35 if sd>0 else -3.6),y,k)
p=(cx(2.8)+3.05,2.6,.02); put(PH,p,-20,1.06); light('POINT',(p[0]-.1,p[1]-.05,2.0),(1,.6,.3),22,.08)
put(DR,(cx(8.5)-.9,8.5,.02),12,1.12); light('POINT',(cx(8.5)-.8,7.7,1.4),(1,.55,.25),60,.2)
for i,(x,y,off) in enumerate(((-3.0,3.0,6),(2.75,-.4,-14),(1.9,6.4,-8),(-2.2,9.6,3),(-2.9,14.4,4),(1.5,19.5,0),(-1.2,25,5),(2.5,27,-4),(.4,36,0))): stare(i,(cx(y)+x,y,.02),EYE,off)
for i,(y,z) in enumerate(((3.6,3.5),(20,3.6))): stare(i+3,(cx(y)-5.0,y,z),EYE)
put(PO,(cx(-5.5)-4.30,-3.0,1.05),88,1.); put(PO,(cx(-5.5)-4.32,-1.45,1.0),90,1.)
for x,y,k in((-3.2,-4.7,.34),(-3.55,-4.1,.24),(3.2,-2.6,.30)): put(PK,(cx(y)+x,y,.02),R.uniform(0,360),k)
s.build('Street'); moon((112,890,440),84); light('SUN',(0,0,50),(.52,.68,1.),3.6,.02,to=(-22,-40,22)); light('AREA',(20,20,60),(.35,.52,.75),26000,60,to=(10,30,0)); sky(strength=1.1,top=(.012,.028,.062),low=(.075,.10,.115))
shoot(OUT+'/mix-street.jpg',EYE,AIM,60,.85,samples=int(A[4]))
