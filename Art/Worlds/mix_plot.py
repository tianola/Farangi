exec(compile(open(f'{HERE}/mix_grey.py',encoding='utf-8').read(),'grey','exec'))
EYE=(1.6,-12.6,2.9); AIM=(.3,14,4.9)
city(25.,eye=EYE,people=.18,skip=lambda sd,y,z:False)
# a field on planks, hung between the cliffs
s.box((-12,-16,-.5),(12,17,-.08),'wood_shutter#crate'); s.grid(lambda u,v:(-11.8+23.6*u,-15.8+32.6*v,-.02+.06*noise.noise(V((u*9,v*12,0)))),40,50,'brown_mud_02',(10,14))
for x in(-11.7,11.7):
    for y in(-9,3,16.5): wire((x,y,-.2),(x*1.5,y+2,60),.07)
    s.tube([(x,-16,1.0),(x,17,1.0)],.05,'iron',6); [wire((x,y,0),(x,y,1.0),.03) for y in range(-15,18,2)]
s.tube([(-11.7,16.8,1.),(11.7,16.8,1.)],.05,'iron',6); [wire((x,16.8,0),(x,16.8,1.),.03) for x in range(-11,12,2)]
for r in range(5):
    y=-5.2+r*2.6; s.grid(lambda u,v:(-6.2+9.8*u,y-.62+1.24*v,.04+.26*math.sin(v*3.1416)+.05*noise.noise(V((u*22,v*3,r)))),70,8,'brown_mud_02',(4.8,.6))
    for i in range(16):
        x=-5.9+i*.62
        if r in(1,3) and i%2==0: put(PK,(x,y,.24),R.uniform(0,360),R.uniform(.24,.38))
        elif r not in(1,3): put('lettuce',(x,y,.26),R.uniform(0,360),R.uniform(1.5,2.))
    put(TL,(-1.3,y,5.6),0,1.6); light('AREA',(-1.3,y,5.5),(.92,.96,.86),190,2.5,to=(-1.3,y,0))
flat(5,(-8.4,8.6,0),24,.95); flat(0,(6.6,10.2,0),-140,.95)
for i,(x,y) in enumerate(((-4.2,-3.9),(3.1,-1.2),(-2.4,1.4),(1.7,4.0),(-5.3,3.8),(-.8,7.6),(3.6,7.9))): stare(i,(x,y,.12),EYE,R.uniform(-5,5),1.05,R.uniform(-4,4))
hero((.55,-6.4,.04),170); hero((-.2,9.6,.04),172); ring_((4.9,-4.6,.0),-24); put(DR,(1.0,16.0,0),-8,1.2); s.tube(bend([(4.9,-4.3,.05),(4.4,-2,.06),(5.3,1,.06),(4.6,5,.06),(1.2,15.8,.05)],8),.028,'gloss#black',7)
span((1.2,17,0),(20,60,4),3); span((-23,40,17),(26,46,20),6); span((-24,80,-6),(26,74,-2),6)
papermoon((-9,118,50),12); ceiling(range(26,150,13),36,0,800,2.0)
hung(1,(-1.5,31,2),14,1.15); hung(7,(9.5,30,-3),-30,1.1)
finish('Plot',60,.62)
