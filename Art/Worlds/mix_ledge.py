exec(compile(open(f'{HERE}/mix_grey.py',encoding='utf-8').read(),'grey','exec'))
EYE=(-12.2,-13.5,2.1); AIM=(-1.5,22,8.5); L_=-13.
way=lambda y:L_+4.5*math.sin((y-10)/46)+4.5*math.sin(20/46)
city(22.,eye=EYE,skip=lambda sd,y,z:sd<0 and -13<z<9)
s.grid(lambda u,v:(way(-30+190*v)-5.5+9.6*u,-30+190*v,.02*noise.noise(V((u*9,v*200,0)))),10,190,'wet',(5,95)); s.grid(lambda u,v:(way(-30+190*u)+4.1+.4*math.sin(u*90),-30+190*u,-9*v),190,6,'cliff')
for i in range(150): y=-28+i; wire((way(y)+3.9,y,0),(way(y)+3.9,y,1.05),.022); wire((way(y)+3.9,y,1.05),(way(y+1)+3.9,y+1,1.05),.035)
y=-12
for i in(0,3,1,2,0,1,3,2,0,1,3,2,1,0,2,3): put(GR[i],(way(y)-4.6,y,0),90+R.uniform(-5,5),R.uniform(.95,1.05)); y+=5.9
for a,b,g in(((way(16)+3.6,16,.3),(21,34,3),2.5),((-19,40,19),(22,44,22),5),((-19,74,34),(24,70,31),6),((-17,60,-14),(22,54,-16),5)):
    F=span(a,b,g); hero(F(.35),-70); stare(R.randrange(7),F(.7),EYE)
flat(1,(way(5)+1.9,6.4,0),-128,.80)
ring_((way(-5)+2.9,-4.9,.02),-24); hero((way(-7)-.75,-7.4,.02),172); hero((way(9)-.4,10,.02),172); hero((way(27)-.2,28,.02),172)
for i,(x,y) in enumerate(((-2.9,-3.6),(-2.5,2.2),(-.2,3.4),(-2.7,8.6),(1.5,14.5),(-1.6,19),(1.8,24))): stare(i,(way(y)+x,y,.03),EYE)
put(DR,(way(18)-.2,17.5,.02),-6,1.15); put(PO,(way(-9.0)-4.05,-8.0,1.1),86,1.1)
papermoon((6,120,56),12); ceiling(range(-2,150,13),33,-3,800,2.0)
hung(0,(1.5,30,6),-40,1.1); hung(5,(6.5,17,-4),-120,1.)
finish('Ledge',62,.62)
