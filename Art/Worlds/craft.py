import sys; exec(open(sys.argv[sys.argv.index('--')+4],encoding='utf-8').read()); OUT=A[2]
fresh(); R=random.Random(21)
FELT=dict(grass=(.16,.30,.06),field=(.17,.075,.03),leafy=(.26,.42,.09),cream=(.72,.62,.44),red=(.55,.05,.03),blue=(.05,.13,.30),mustard=(.62,.36,.05),pink=(.62,.25,.22),teal=(.05,.27,.26),brown=(.20,.10,.05),dark=(.05,.05,.07),white=(.80,.77,.70))
def look(m,t,b,st,tint):
    tc=node(t,'TexCoord'); g=node(t,'NewGeometry')
    def noise_(scale,detail=6,stretch=None,src='Object'):
        n=node(t,'TexNoise'); n.inputs['Scale'].default_value=scale; n.inputs['Detail'].default_value=detail; o=tc.outputs[src]
        if stretch: mp=node(t,'Mapping'); mp.inputs['Scale'].default_value=stretch; t.links.new(o,mp.inputs[0]); o=mp.outputs[0]
        t.links.new(o,n.inputs[0]); return n.outputs[0]
    def bump(h,k,d=.02): bp=node(t,'Bump'); bp.inputs['Strength'].default_value=k; bp.inputs['Distance'].default_value=d; t.links.new(h,bp.inputs['Height']); t.links.new(bp.outputs[0],b.inputs['Normal'])
    def shade(h,c,lo=.72,hi=1.18):
        r=node(t,'ValToRGB'); r.color_ramp.elements[0].position=.3; r.color_ramp.elements[1].position=.7; r.color_ramp.elements[0].color=(*[x*lo for x in c],1); r.color_ramp.elements[1].color=(*[min(1,x*hi) for x in c],1); t.links.new(h,r.inputs[0]); t.links.new(r.outputs[0],b.inputs['Base Color'])
    if st in('felt','fibre'): c=FELT[tint]; n=noise_(9.,9); shade(n,c,.62,1.3); bump(noise_(60.,9),.8,.03); b.inputs['Roughness'].default_value=1.; b.inputs['Sheen Weight'].default_value=.55; b.inputs['Sheen Roughness'].default_value=.4; return True
    if st=='card': c=FELT[tint] if tint else (.50,.33,.17); shade(noise_(3.5,8),c,.84,1.1); bump(noise_(34.,8,(1,1,.18)),.35,.012); b.inputs['Roughness'].default_value=.88; return True
    if st=='edge':
        w=node(t,'TexWave'); w.inputs['Scale'].default_value=5.5; w.inputs['Distortion'].default_value=.6; mp=node(t,'Mapping'); t.links.new(tc.outputs['Object'],mp.inputs[0]); w.bands_direction='DIAGONAL'; t.links.new(mp.outputs[0],w.inputs[0]); shade(w.outputs[0],(.42,.27,.13),.45,1.25); b.inputs['Roughness'].default_value=.95; return True
    if st=='balsa': c=FELT[tint] if tint else (.66,.46,.25); shade(noise_(2.2,9,(14,1.2,1.2) if m.name.endswith('up') else (1.2,14,1.2),),c,.68,1.12); bump(noise_(7.,8,(14,1,1)),.25,.01); b.inputs['Roughness'].default_value=.62; return True
    if st=='tin': b.inputs['Base Color'].default_value=(*FELT[tint],1); b.inputs['Roughness'].default_value=.30; b.inputs['Coat Weight'].default_value=.6; bump(noise_(6.,4),.08,.02); return True
    if st=='clay': shade(noise_(4.,8),(.56,.20,.09),.7,1.2); bump(noise_(16.,7),.55,.03); b.inputs['Roughness'].default_value=.85; return True
    if st=='skin': shade(noise_(3.,6,(1,1,8)),(.72,.47,.28),.86,1.06); b.inputs['Roughness'].default_value=.55; return True
    if st=='thread': b.inputs['Base Color'].default_value=(.75,.68,.55,1); b.inputs['Roughness'].default_value=1.; return True
    if st=='wool': b.inputs['Base Color'].default_value=(.92,.92,.90,1); b.inputs['Roughness'].default_value=1.; b.inputs['Subsurface Weight'].default_value=.3; return True
    if st=='paper': shade(noise_(5.,6),(.80,.76,.66),.9,1.06); b.inputs['Roughness'].default_value=.95; return True
    if st=='pane': b.inputs['Base Color'].default_value=(.9,.62,.28,1); b.inputs['Roughness'].default_value=.35; b.inputs['Emission Color'].default_value=(1,.55,.18,1); b.inputs['Emission Strength'].default_value=.75; return True
    if st=='bench': textured(t,b,CORNER+'/Textures/rough_pine_door',(.85,.70,.55),.8,scale=.12); return True
    if st=='room': r=node(t,'ValToRGB'); r.color_ramp.elements[0].color=(.20,.13,.08,1); r.color_ramp.elements[1].color=(.62,.40,.22,1); t.links.new(noise_(.035,3,None,'Object'),r.inputs[0]); t.links.new(r.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=1.; return True
HOOK[0]=look; glow('bulb',(1,.55,.2),7)
def ball(s,c,r,mat,n=16,sq=(1,1,1)):
    c=V(c); s.grid(lambda u,v:c+V((math.cos(u*6.28319)*math.sin(v*math.pi)*r*sq[0],-math.sin(u*6.28319)*math.sin(v*math.pi)*r*sq[1],math.cos(v*math.pi)*r*sq[2])),n,n//2,mat)
def fuzz(s,c,r,mat,n,seed,sq=(1,1,1),L=.16):
    """Pompom: a ball under many short woollen fibres."""
    rr=random.Random(seed); c=V(c); ball(s,c,r*.86,mat,14,sq)
    for _ in range(n):
        d=V((rr.gauss(0,1),rr.gauss(0,1),rr.gauss(0,1))).normalized(); a=d.orthogonal().normalized(); a=M.Rotation(rr.uniform(0,6.28),3,d)@a; q=d*r; p=c+V((q.x*sq[0],q.y*sq[1],q.z*sq[2])); w=r*.028; e=p+(d+a*rr.uniform(-.55,.55)+V((0,0,-.15))).normalized()*r*L*rr.uniform(.5,1.3); b=d.cross(a)
        s.face([p-d*r*.16-b*w,p-d*r*.16+b*w,e],mat); s.face([p-d*r*.16+b*w,p-d*r*.16-b*w,e],mat)
T=.16
def home(s,w,H,d,col,roof,floors,seed,door):
    """Walls of thick card with the cut edge showing, cardboard or clay scales on the roof."""
    r=random.Random(seed); holes=[]; bays=max(1,int(w/2.1))
    for f in range(floors):
        for b in range(bays):
            c=-w/2+w*(b+.5)/bays; z=f*2.9
            if f==0 and b==door: holes.append((c-.55,c+.55,0,2.1))
            else: holes.append((c-.48,c+.48,z+.95,z+2.2))
    wall(s,-w/2,w/2,0,H,0,'card#'+col,holes,T,'edge'); s.box((-w/2,0,0),(w/2,d,H),'card#'+col,'-y -z +z'); s.box((-w/2+.02,T+.02,0),(w/2-.02,d-.1,H-.05),'edge','+y -z')
    for sg in(-1,1): s.box((sg*w/2-(.0 if sg<0 else T),-.004,0),(sg*w/2+(T if sg<0 else 0),.0,H),'edge','+y')
    for a,b,c,e in holes:
        s.face([(a,T,c),(b,T,c),(b,T,e),(a,T,e)],'pane' if c>.1 else 'balsa#brown')
        if c>.1:
            m_=(a+b)/2; s.box((m_-.035,T-.06,c),(m_+.035,T-.01,e),'balsa'); s.box((a,T-.06,(c+e)/2-.035),(b,T-.01,(c+e)/2+.035),'balsa'); s.box((a-.1,-.14,c-.1),(b+.1,.02,c),'balsa')
            k=r.choice(('teal','red','blue','mustard')); an=r.uniform(8,30)
            for sg,x in((-1,a),(1,b)): keep=s.at; s.at=keep@M.Translation((x,-.02,0))@M.Rotation(math.radians(sg*an),4,'Z')@M.Rotation(math.radians(r.uniform(-2.5,2.5)),4,'Y'); s.box((-.5 if sg<0 else 0,-.06,c-.02),(0 if sg<0 else .5,0,e+.02),'card#'+k); s.at=keep
        else: s.box((a-.12,-.10,e),(b+.12,.02,e+.14),'balsa'); ball(s,(b-.18,T-.05,1.05),.06,'tin#mustard',10); s.box((a-.1,-.5,0),(b+.1,.0,.13),'balsa')
    rise=w*.36; ov=.38
    for y0,y1 in((-ov*.0,-.0),): s.face([(-w/2,0,H),(w/2,0,H),(0,0,H+rise)],'card#'+col); s.face([(w/2,d,H),(-w/2,d,H),(0,d,H+rise)],'card#'+col)
    L=math.hypot(w/2+ov,rise*(1+2*ov/w)); an=math.atan2(rise,w/2)
    for sg in(-1,1):
        keep=s.at; s.at=keep@M.Translation((0,0,H+rise+.05))@M.Rotation(sg*an,4,'Y'); s.box((0 if sg>0 else -L,-ov,-.06),(L if sg>0 else 0,d+ov,.05),'edge')
        n=int(L/.42); q=int((d+2*ov)/.36)
        for i in range(n):
            for j in range(q):
                x=sg*(i+.5)*L/n; y=-ov+(j+.5+(.25 if i%2 else -.25))*(d+2*ov)/q; k2=s.at; s.at=k2@M.Translation((x,y,.07+r.uniform(0,.03)))@M.Rotation(r.uniform(-.09,.09),4,'Z')@M.Rotation(sg*(.10+r.uniform(0,.05)),4,'Y'); s.box((-.29,-.17,-.02),(.29,.17,.028),roof); s.at=k2
        s.at=keep
    c=w*.22; s.box((c-.26,d*.45,H+rise*.25),(c+.26,d*.45+.52,H+rise*1.25),'clay'); fuzz(s,(c+.1,d*.45+.26,H+rise*1.25+.42),.30,'wool',900,seed,L=.9); fuzz(s,(c+.5,d*.45+.3,H+rise*1.25+1.0),.42,'wool',1200,seed+1,L=.9)
KINDS=[(4.4,5.9,3.6,'cream','clay',2,1,0),(3.6,8.5,3.4,'pink','card#blue',3,2,0),(5.4,3.1,3.6,'mustard','clay',1,3,1),(4.4,5.9,3.4,'teal','card#red',2,4,1),(4.2,8.6,3.6,'white','clay',3,5,0),(5.0,5.8,3.6,'red','card',2,6,0)]
HS=[proto(lambda s:home(s,*k),f'h{i}') for i,k in enumerate(KINDS)]
def tree(s,seed,col): 
    r=random.Random(seed); s.tube(bend([(0,0,0),(.08,.05,.8),(-.06,.0,1.6),(.05,.05,2.3)]),.13,'balsa#brown',8)
    for i in range(5): fuzz(s,(r.uniform(-.6,.6),r.uniform(-.6,.6),2.4+r.uniform(-.2,.9)),r.uniform(.55,.85),'fibre#'+col,2600,seed*9+i)
TR=[proto(lambda s:tree(s,i+1,c),f't{i}') for i,c in enumerate(('leafy','grass','mustard'))]
def doll(s,body,hat,h=1.55,brim=True):
    pr=[(0,.36),(.08,.38),(.35,.33),(.7,.25),(.95,.17)]; c=bend([(0,0,z*h*.68) for z,_ in pr],4); rad=[pr[min(len(pr)-1,i//4)][1]+(pr[min(len(pr)-1,i//4+1)][1]-pr[min(len(pr)-1,i//4)][1])*(i%4)/4 for i in range(len(c))]
    s.tube(c,rad,'felt#'+body,24); z=h*.68+.22; ball(s,(0,0,z),.27,'skin',24); s.tube([(0,0,h*.64),(0,0,h*.64+.09)],[.20,.21],'felt#'+hat,20)
    ball(s,(0,-.0,z+.10),.285,'felt#'+hat,24,(1,1,.72)); 
    if brim: disc(s,(0,0,z+.128),(0,0,1),.44,'felt#'+hat,.03,28); disc(s,(0,0,z+.088),(0,0,-1),.46,'felt#'+hat,0,28); s.tube([(0,0,z+.09),(0,0,z+.125)],[.46,.44],'felt#'+hat,28)
    for sg in(-1,1): ball(s,(sg*.095,-.252,z-.0),.028,'felt#dark',8); s.tube(bend([(sg*.17,0,h*.60),(sg*.36,-.05,h*.46),(sg*.36,-.20,h*.34)]),.075,'felt#'+body,10); ball(s,(sg*.36,-.22,h*.32),.085,'skin',12)
DL=[proto(lambda s:doll(s,*k),f'd{i}') for i,k in enumerate((('blue','mustard'),('red','brown'),('mustard','teal',1.35,False),('teal','cream'),('pink','red',1.1,False)))]
def cabbage(s): 
    fuzz(s,(0,0,.17),.20,'fibre#leafy',500,5)
    for i in range(9): a=i*.698; s.grid(lambda u,v:(math.cos(a+(u-.5)*1.0)*(.10+.27*v),math.sin(a+(u-.5)*1.0)*(.10+.27*v),.05+.24*v**1.6+.02*math.sin(u*14)),6,5,'felt#leafy')
CB=proto(cabbage,'cabbage')
def truck(s):
    c='tin#teal'; s.box((-.86,-2.2,.55),(.86,2.2,.75),'balsa'); s.box((-.80,-2.2,.75),(.80,-1.15,1.28),c); s.box((-.86,-1.2,.75),(.86,.12,1.32),c); s.box((-.80,-1.05,1.86),(.80,.1,1.98),c)
    for x in(-.80,.70):
        for y in(-1.05,0.): s.box((x,y,1.3),(x+.1,y+.1,1.9),c)
    s.box((-.72,-1.0,1.3),(.72,.02,1.86),'card#dark'); 
    for a,b in(((-.86,.12),(-.78,2.2)),((.78,.12),(.86,2.2)),((-.86,2.12),(.86,2.2)),((-.86,.12),(.86,.2))): s.box((a[0],a[1],.75),(b[0],b[1],1.32),'balsa',turn=True)
    for x in(-.93,.93):
        for y in(-1.45,1.35):
            sg=1 if x>0 else -1; s.tube([(x-sg*.12,y,.42),(x-sg*.12,y,.42),(x+sg*.13,y,.42)],[.02,.42,.42],'balsa#dark',28); s.tube([(x+sg*.13,y,.42),(x+sg*.131,y,.42)],[.42,.001],'balsa#dark',28); s.tube([(x+sg*.13,y,.42),(x+sg*.16,y,.42),(x+sg*.161,y,.42)],[.24,.22,.001],'tin#mustard',22)
    for sg in(-1,1): ball(s,(sg*.55,-2.2,1.05),.14,'tin#cream',16); ball(s,(sg*.68,2.22,1.0),.09,'tin#red',12)
    s.tube([(-.9,2.3,.66),(.9,2.3,.66)],.06,'balsa',10)
    rr=random.Random(3)
    for i in range(15): fuzz(s,(-.55+i%4*.36,.5+(i//4)*.44,1.10+rr.uniform(0,.12)+(.2 if i in(5,6,9) else 0)),.19,'fibre#red' if i%5 else 'fibre#mustard',240,i)
TK=proto(truck,'truck')
way=lambda y:1.5*math.sin(y/8); s=Set()
s.grid(lambda u,v:(-34+68*u,-12+72*v,.10*noise.noise(V((u*14,v*15,1)))+2.6*max(0,(v-.5)*2)**1.5*(1+.5*noise.noise(V((u*4,v*4,6))))),110,110,'felt#grass',(1,1))
def road(u,v): y=-11+52*v; return (way(y)+(u-.5)*4.6,y,.13+(.0 if .04<u<.96 else -.12)+2.6*max(0,((y+12)/72-.5)*2)**1.5)
s.grid(road,26,110,'paper',(1,8))
for i in range(12): y=-9+i*2.1; a=way(y); s.box((a-.07,y,.14),(a+.07,y+.95,.165),'card#mustard')
for x in(-3.0,3.0): # stitches where the road is sewn to the grass
    for i in range(80): y=-10.5+i*.42; q=way(y)+x*.80; s.tube([(q-.13,y,.12),(q,y+.02,.19),(q+.13,y+.05,.10)],.022,'thread',5)
up=lambda y:2.6*max(0,((y+12)/72-.5)*2)**1.5
for k,(x,y) in enumerate(((5.7,-6.6),)):
    s.box((x-2.4,y-2.0,-.05),(x+2.9,y+5.2,.12),'felt#field')
    for i in range(5):
        s.tube([(x-1.9+i*1.05,y-1.8,.12),(x-1.9+i*1.05,y+5.0,.12)],.21,'felt#field',12)
        for j in range(8): put(CB,(x-1.9+i*1.05,y-1.5+j*.86,.26),R.uniform(0,360),R.uniform(.9,1.25))
    for i in range(9): # fence of lolly sticks
        yy=y-2.1+i*.93; s.box((x-2.75,yy,0),(x-2.68,yy+.2,1.0+R.uniform(-.06,.06)),'balsa')
    for z in(.38,.76): s.box((x-2.68,y-2.1,z),(x-2.63,y+5.5,z+.14),'balsa',turn=True)
for side,row in((-1,(( -4.6,0),(.2,1),(4.9,3),(9.6,2),(15,4),(20.2,5),(25.5,1),(31,0))),(1,((3.6,2),(9.0,4),(13.8,0),(18.4,1),(23,3),(28.4,5)))):
    for y,i in row: put(HS[i],(way(y)+side*3.5,y,up(y)),(90 if side<0 else -90)-math.degrees(math.atan(way(y+1)-way(y)))+R.uniform(-4,4),R.uniform(.96,1.06))
for i in range(46):
    y=R.uniform(4,48); x=R.choice((-1,1))*R.uniform(9.5,26); put(TR[R.randrange(3)],(x,y,up(y)-.05),R.uniform(0,360),R.uniform(.9,1.7))
for x,y,k in((-3.0,-7.4,1.),(3.3,2.0,.8),(-3.2,2.5,.62),(3.25,6.8,.6)): put(TR[0 if x<0 else 2],(way(y)+x,y,.05),R.uniform(0,360),k)
put(TK,(way(-1.)-.95,-1.6,.14),177); put(DL[0],(way(-3)+1.35,-4.6,.14),168,1.05); put(DL[1],(way(1)+2.4,.8,.12),-60); put(DL[2],(way(1)+1.75,1.7,.14),120); put(DL[3],(way(6)-1.9,6.2,.14),20); put(DL[4],(6.6,-3.2,.2),-120); put(DL[1],(way(12)+.8,12.5,.14),10)
for y in(-3,4,11,18): # thread cables on toothpick poles, with bulbs
    a=V((way(y)-2.75,y,0)); b=V((way(y+7)-2.75,y+7,up(y+7))); s.tube([a,a+V((.05,0,4.6))],[.075,.05],'balsa',9); s.box((a.x-.5,y-.05,4.1),(a.x+.6,y+.05,4.2),'balsa')
    for o in(-.4,.5): s.tube([a.lerp(b,i/16)+V((o,0,4.22-.75*4*(i/16)*(1-i/16))) for i in range(17)],.018,'thread',5)
for i in range(7): # hills of folded felt, clouds of cotton wool on threads
    x=-46+i*15; s.grid(lambda u,v:(x-15+30*u,50+i%3*5+9*v,-1+(9+3*math.sin(i*2.1))*math.sin(u*math.pi)**1.3*math.sin(min(1,v*1.2)*math.pi/2)+.35*noise.noise(V((u*7,v*7,i)))),40,16,'felt#'+('grass','leafy','teal')[i%3])
for x,y,z,k in((-9,30,15,1.6),(7.5,34,18.5,2.0),(1,44,13.4,1.5),(20,40,16,1.8)):
    for i in range(6): fuzz(s,(x+(i-2.5)*k*.72,y+R.uniform(-.4,.4),z+R.uniform(-.3,.4)*k),k*R.uniform(.55,.85),'wool',1300,int(x*7+i+90),L=.5)
    for q in(-1.2,1.2): s.tube([(x+q*k,y,z),(x+q*k,y,60)],.02,'thread',4)
s.face([(-90,-40,-.2),(90,-40,-.2),(90,110,-.2),(-90,110,-.2)],'bench'); s.face([(-160,150,-30),(160,150,-30),(160,150,130),(-160,150,130)],'room'); s.build('Table')
light('AREA',(-16,-10,24),(1,.80,.56),12000,7,to=(1,6,0)); light('AREA',(22,2,18),(.62,.78,1),2600,12,to=(0,6,0)); light('AREA',(6,44,26),(1,.74,.5),6000,9,to=(0,14,2))
sky(strength=.30,top=(.55,.5,.46),low=(.3,.24,.19))
for x,y,z in((-26,140,38),(34,140,50),(4,140,66),(58,140,28),(-60,140,54)): q=Set(); ball(q,(x,y,z),3.2,'bulb',20); q.build('Bulb')
shoot(OUT+'/craft-street.jpg',(1.9,-12.2,4.3),(-.1,4,2.5),50,.35,focus=10.,fstop=.075,samples=int(A[4]))
