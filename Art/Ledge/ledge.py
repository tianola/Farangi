# Builds the little coffee house on the ledge and the hanging town around it, writes the models and a list of where everything stands.
# blender -b --factory-startup -P Art/Ledge/ledge.py -- <corner folder> <Art/Corner> <pictures> <worldlib.py> <samples> <shot|export> 
import sys; W=sys.argv[sys.argv.index('--')+4]; exec(open(W,encoding='utf-8').read()); HERE=os.path.dirname(os.path.dirname(W))+'/Ledge'; exec(open(HERE+'/kit.py',encoding='utf-8').read()); OUT,DO=A[2],A[5]
fresh(); r=random.Random(12); SETS=[]
def done(s,name): o=s.build(name); SETS.append(o); return o
X0,X1,D,CEIL=-2.4,2.4,3.3,2.55; DOOR=(1.3,2.25); HATCH=(-2.05,.85,.98,2.12); T0,T1,TD=-4.7,4.5,2.75
PL='rough_plaster_broken#bone'; ST='castle_wall_slates#grey'
# --- the shell: floor, rock, walls, ceiling, front
s=Set()
wall(s,X0-.5,X1+2.3,0,3.05,0,PL,[(DOOR[0],DOOR[1],0,2.12),HATCH,(3.15,3.95,1.0,2.1)],.34); wall(s,X0-3.2,X0-.5,0,3.05,-.02,ST,[],.2)
for a,b in((X0-.5,DOOR[0]-.02),(DOOR[1]+.02,X1+2.3)): s.box((a,-.055,0),(b,.02,.55),ST)
for a,b,c,d in((X0-.5,-2.2,2.45,3.05),(.95,1.2,.6,1.9),(2.4,2.75,1.7,2.5)): s.box((a,-.02,c),(b,.02,d),ST) # where the plaster has come away
side=lambda x,s0,s1,a,b,c,d,mat,k=2.2: s.face([(x,a,c),(x,b,c),(x,b,d),(x,a,d)][::s0],mat,[(a/k,c/k),(b/k,c/k),(b/k,d/k),(a/k,d/k)][::s0])
for x,o in((X0,1),(X1,-1)):
    side(x,o,0,.34,D,0,CEIL,'grey_plaster_02#warm')
    for a,b,c,d in((.34,1.1,0,.62),(1.1,2.0,0,.38),(2.0,D,0,.86),(2.62,D,.86,1.45)) if x<0 else((.34,.9,0,.5),(.9,1.6,0,.8),(1.6,D,0,.45),(2.7,D,.45,1.2)): s.box((x-.022,a,c),(x+.022,b,d),ST)
hs=[(DOOR[0],DOOR[1],0,2.12),HATCH]; xs=sorted({X0,X1,DOOR[0],DOOR[1],HATCH[0],HATCH[1]}); zs=sorted({0,CEIL,.98,2.12})
for a,b in zip(xs,xs[1:]):
    for c,d in zip(zs,zs[1:]):
        if not any(h[0]<(a+b)/2<h[1] and h[2]<(c+d)/2<h[3] for h in hs): s.face([(b,.34,c),(a,.34,c),(a,.34,d),(b,.34,d)],'grey_plaster_02#warm')
def back(u,v): x=X0-.1+(X1-X0+.2)*u; z=-.05+(CEIL+.1)*v; return (x,D-.05-.42*abs(noise.noise(V((x*.9,z*1.1,3))))-.16*noise.noise(V((x*2.6,z*2.9,8)))-.05*noise.noise(V((x*7,z*7,1)))-.35*max(0,.25-v)*2,z)
s.grid(back,70,40,'rock_face_03#grey',((X1-X0)/3.6,CEIL/3.6))
for i in range(int((X1-X0)/.158)+1): x=X0+i*.158; plank(s,(x,.0,-.035),(min(X1,x+.15),D,r.uniform(-.002,.004)),'wood_planks_grey#floor',r)
for i in range(int(D/.205)+1): y=.3+i*.205; plank(s,(X0,y,CEIL),(X1,y+.196,CEIL+.03),'wood_planks_grey#smoke',r)
for x in(-1.75,-.55,.65,1.85): beam(s,(x,.1,CEIL-.075),(x,D,CEIL-.075),.13,.16,'wood_planks_grey#smoke')
plank(s,(DOOR[0]-.16,-.03,2.12),(DOOR[1]+.16,.30,2.32),'wood_planks_grey#dark',r); plank(s,(HATCH[0]-.18,-.035,2.12),(HATCH[1]+.18,.30,2.33),'wood_planks_grey#dark',r)
for x in(DOOR[0],DOOR[1]-.06): plank(s,(x,.02,0),(x+.06,.22,2.12),'wood_planks_grey#dark',r)
for x in(HATCH[0],HATCH[1]-.05): plank(s,(x,.03,.98),(x+.05,.2,2.12),'wood_planks_grey#dark',r)
s.box((DOOR[0]-.08,-.42,-.02),(DOOR[1]+.08,.34,.075),'painted_plaster_wall#stone')
plank(s,(HATCH[0]-.12,-.36,.945),(HATCH[1]+.12,.36,.99),'wood_table_worn#dry',r); [beam(s,(x,-.30,.93),(x,-.02,.62),.05) for x in(-1.8,-.6,.6)]
win(s,3.15,3.95,1.0,2.1,0,'frame#ash','painted_plaster_wall#stone','wood_shutter#moss',160); s.box((3.02,-.26,.84),(4.08,0,.90),GREY)
# --- the counter inside
plank(s,(X0+.02,.34,.885),(.98,.95,.93),'wood_table_worn#dry',r)
for i in range(19): x=X0+.06+i*.178; plank(s,(x,.885,.08),(x+.172,.91,.885),'wood_planks_grey#moss',r)
plank(s,(X0+.02,.86,.02),(.98,.93,.1),'wood_planks_grey#dark',r); plank(s,(.94,.36,0),(.98,.93,.885),'wood_planks_grey#moss',r)
for x in(-1.9,-.95,0,.75): beam(s,(x,.93,.1),(x,.93,.885),.045)
# --- shelves on the left wall and over the hatch
for z in(1.45,1.80,2.13): plank(s,(X0+.0,.75,z),(X0+.24,1.62,z+.028),'wood_planks_grey#dark',r); [beam(s,(X0+.02,y,z-.12),(X0+.2,y,z-.005),.03) for y in(.85,1.52)]
plank(s,(HATCH[0]+.1,.34,2.30),(HATCH[1]-.05,.54,2.33),'wood_planks_grey#dark',r)
s.tube([(-2.0,.62,2.02),(.7,.62,2.02)],.011,'iron',6); [s.tube([(x,.62,2.02),(x,.36,2.1)],.008,'iron',5) for x in(-1.9,.62)]
for i,x in enumerate((-1.72,-1.46,-.12,.12,.36)): s.tube([(x,.62,2.03),(x,.62,1.96),(x+.02,.62,1.95)],.004,'iron',4)
s.tube([(.37,.62,1.96),(.36,.615,1.84),(.355,.61,1.62)],.004,'rope',5); s.tube([(-.105,.62,1.96),(-.12,.62,1.92)],.003,'rope',4)
# --- the stove pipe, with its elbow through the ceiling
S=(-1.88,2.18); B=S; S=(B[0]-.12,B[1]+.12); TOPZ=.885
s.face([(B[0]+.05,B[1]+.27*math.sin(a),TOPZ) if 0 else (B[0]+min(.05,.285*math.cos(a)),B[1]+.285*math.sin(a),TOPZ) for a in[math.pi*2*i/36 for i in range(36)]],'iron#rusty'); s.box((B[0]+.03,B[1]-.285,TOPZ-.022),(B[0]+.052,B[1]+.285,TOPZ+.003),'iron#rusty')
s.tube([(*S,.86),(*S,1.0)],.10,'rust_coarse_01#dark',18); s.tube([(*S,.98),(*S,2.0),(S[0],S[1]+.03,2.12),(S[0],S[1]+.28,2.3),(S[0],S[1]+.32,2.62)],.075,'rust_coarse_01#dark',16)
for z in(1.0,1.5,1.98): s.tube([(*S,z-.02),(*S,z+.02)],.083,'rust_coarse_01',16)
S=B
for i in range(4):
    for j in range(4): s.box((X0+.05+i*.24,1.75+j*.24,-.0),(X0+.28+i*.24,1.98+j*.24,.028+.003*((i+j)%2)),'painted_plaster_wall#stone')
# --- firewood
for k in range(17):
    row=0 if k<7 else 1 if k<13 else 2; i=k-(0,7,13)[row]; c=V((X0+.10+.0*row,2.72-.0+.0,0)); rr=r.uniform(.045,.062); y=2.62+(i-3)*.0; x=X0+.13+i*.118+row*.058; z=.055+row*.102
    if x>X0+1.0: continue
    a=V((x,2.52+r.uniform(-.02,.02),z)); b=a+V((r.uniform(-.01,.01),.42,0)); s.tube([a,b],rr,'bark',10,.4)
    for p,f in((a,1),(b,-1)): q=[p+V((math.cos(6.28319*t/10)*rr,0,math.sin(6.28319*t/10)*rr)) for t in range(10)]; s.face(q if f<0 else q[::-1],'wood_ends',[(.5+.5*math.cos(6.28319*t/10),.5+.5*math.sin(6.28319*t/10)) for t in range(10)][::1 if f<0 else -1])
# --- wiring that somebody added later
for p in([(.25,1.75,CEIL-.01),(.25,.36,CEIL-.02),(1.0,.35,CEIL-.03),(1.0,.35,1.5)],[(1.12,-.012,2.9),(1.12,-.012,1.95)],[(1.12,-.012,2.9),(3.55,-.012,2.86),(4.6,-.012,2.94)],[(X0-.45,-.012,2.62),(-.6,-.012,2.7),(1.12,-.012,2.9)]): s.tube(bend(p,4),.007,'cable',5)
done(s,'shell')
# --- the terrace: boards, beams under it, railing, roof
s=Set(); x=T0
while x<T1:
    w=r.uniform(.135,.165); hole=-4.35<x+w/2<-3.35; plank(s,(x,-TD+(.62 if hole else r.uniform(-.05,.02)),-.045),(min(T1,x+w),-.0,r.uniform(-.004,.005)),'wood_planks_grey#deck',r); x+=w+r.uniform(.006,.014)
for y in(-.35,-1.45,-TD+.12): beam(s,(T0,y,-.13),(T1,y,-.13),.14,.17)
for i in range(8): x=T0+.25+i*1.24; beam(s,(x,-TD-.06,-.26),(x,.3,-.26),.11,.14); beam(s,(x,-TD+.35,-.30),(x,.25,-2.75),.13); 
for x,z in((T0+.25,-1.3),(T0+2.7,-1.5)): beam(s,(x,-1.6,z+.05),(x+2.5,-1.1,z-.35),.09)
POST=[-2.95,-.95,1.05,3.05]
for x in[T0+.06,-3.25,*POST,T1-.06]: plank(s,(x-.05,-TD-.0,-.4),(x+.05,-TD+.10,1.08 if x not in POST else 2.62),GREY,r)
def rail(a,b):
    a,b=V(a),V(b); L=(b-a).length; d=(b-a)/L; c=a.lerp(b,.5)
    beam(s,a+V((0,0,1.08)),b+V((0,0,1.08)),.115,.045); beam(s,a+V((0,0,.16)),b+V((0,0,.16)),.05,.07)
    n=max(2,round(L/.125))
    for i in range(1,n): p=a+d*(L*i/n); s.tube([p+V((0,0,.17)),p+V((0,0,1.06))],.0085,'iron#rusty',6)
    for z in(.42,.86): s.tube([a+V((0,0,z)),b+V((0,0,z))],.011,'iron#rusty',6)
Y=-TD+.05
for a,b in zip([-3.25,-2.95,-.95,1.05,3.05],[-2.95,-.95,1.05,3.05,T1-.06]): rail((a+.04,Y,0),(b-.04,Y,0))
rail((T1-.06,Y+.05,0),(T1-.06,-1.15,0)); rail((T0+.06,Y+.7,0),(T0+.06,-.05,0))
rope(s,(T0+.06,Y,.92),(-3.25,Y,.92),.16,.013); rope(s,(T0+.06,Y,.5),(-3.25,Y,.5),.14,.013)
beam(s,(-3.05,Y,2.68),(3.2,Y,2.68),.10,.13); 
for x in(-2.95,-.95,1.05,3.05): beam(s,(x,Y-.12,2.72),(x,.05,3.02),.08,.11)
for y,z in((-2.0,2.84),(-1.25,2.92),(-.5,2.995)): beam(s,(-3.1,y,z),(3.25,y,z),.06,.045)
def sheet(x0,x1,y0,y1,z0,z1,bow=.0,mat='worn_corrugated_iron#dull',tear=0.):
    n=int((x1-x0)/.0125); f=lambda u,v:(x0+(x1-x0)*u,y0+(y1-y0)*v-tear*max(0,math.sin(u*7))*(1-v),z0+(z1-z0)*v+.011*math.sin((x0+(x1-x0)*u)*2*math.pi/.076)+bow*(1-v)**3*max(0,u-.6)*2.4); s.grid(f,n,4,mat,((x1-x0)/1.6,1)); s.grid(lambda u,v:tuple(a-b for a,b in zip(f(1-u,v),(0,0,.0015))),n,4,mat,((x1-x0)/1.6,1))
x=-3.15
for i in range(8): w=.86; sheet(x,x+w,-1.62+r.uniform(-.1,.06),.04,2.905+(i%2)*.012,3.075+(i%2)*.012,.09 if i==5 else 0,'worn_corrugated_iron#'+('dull','dull','rust')[r.randrange(3)],.03 if i in(2,6) else 0); x+=w-.075
# the awning on the open half, faded and mended
aw=lambda u,v:(-3.0+6.1*u,-1.55-1.18*v,2.885-.16*v-.075*math.sin(u*math.pi*6)**2*math.sin(v*math.pi)-.02*noise.noise(V((u*18,v*4,2)))); s.grid(aw,72,12,'canvas',(6,1.2)); s.grid(lambda u,v:tuple(a-b for a,b in zip(aw(1-u,v),(0,0,.004))),72,12,'canvas',(6,1.2))
fr_=lambda u,v:(aw(u,1)[0],aw(u,1)[1]-.005-.015*v*math.sin(u*46),aw(u,1)[2]-.17*v-.05*v*abs(math.sin(u*math.pi*17))); s.grid(fr_,140,3,'canvas',(6,.2)); s.grid(lambda u,v:fr_(1-u,v),140,3,'canvas',(6,.2))
# --- the lift for the basket: a gallows over the gap, the rope crosses to the other side
G=-3.85
for x in(G-.45,G+.5): beam(s,(x,-TD+.66,-.05),(x,-TD+.66,2.55),.11); beam(s,(x,-TD+.66,1.75),(x,-TD-.10,2.42),.07); beam(s,(x,-.1,2.47),(x,-TD-.55,2.47),.10)
beam(s,(G-.6,-TD-.42,2.47),(G+.65,-TD-.42,2.47),.11); beam(s,(G-.6,-TD+.66,2.55),(G+.65,-TD+.66,2.55),.09); plank(s,(G-.42,-TD+.60,-.02),(G+.48,-TD+.66,.10),GREY,r)
done(s,'terrace')
# --- light things that move in the wind
s=Set()
washing(s,(T1-.1,-2.6,2.35),(T1+3.6,-1.0,2.7),5,near=True); washing(s,(T0-.1,-1.2,2.55),(T0-3.4,-.8,2.8),9,near=True)
done(s,'washing')
s=Set(); BULBS=[]
def bulbs(a,b,sag,n):
    a,b=V(a),V(b); s.tube([a.lerp(b,i/30)-V((0,0,sag*4*(i/30)*(1-i/30))) for i in range(31)],.0055,'cable',5)
    for i in range(n): q=(i+.5)/n; p=a.lerp(b,q)-V((0,0,sag*4*q*(1-q))); s.tube([p,p-V((0,0,.05))],.012,'cable',7); BULBS.append(tuple(p-V((0,0,.085))))
bulbs((-2.95,Y,2.56),(.05,-.04,2.70),.24,6); bulbs((.05,-.04,2.70),(3.05,Y,2.56),.24,6); bulbs((3.05,Y,2.56),(T1+.1,-.05,2.3),.12,3)
for p in BULBS: lathe(s,[(.004,-.045),(.022,-.036),(.029,-.012),(.022,.014),(.011,.034)],'bulb',10,p)
done(s,'bulbs')
# --- wheels of the lift (their axle is the origin, along x)
def wheel(n_,rad,spokes,handle):
    s=Set(); k=40
    for sg in(-1,1): s.tube([(sg*.028,math.cos(6.28319*i/k)*rad,math.sin(6.28319*i/k)*rad) for i in range(k+1)],.013,'iron#rusty',7)
    s.tube([(0,math.cos(6.28319*i/k)*(rad-.02),math.sin(6.28319*i/k)*(rad-.02)) for i in range(k+1)],.016,'iron#rusty',7); s.tube([(-.07,0,0),(.07,0,0)],.032,'iron#rusty',12)
    for i in range(spokes): a=6.28319*i/spokes; s.tube([(0,0,0),(0,math.cos(a)*rad,math.sin(a)*rad)],.010,'iron#rusty',6)
    if handle: s.tube([(.02,0,rad),(.17,0,rad)],.0165,'wood_table_worn#dry',10); s.tube([(.165,0,rad),(.175,0,rad)],.021,'iron#rusty',10)
    return done(s,n_)
wheel('sheave',.24,6,False); wheel('crank',.27,5,True)
# --- the coffee pot, spoon, a log, coffee, embers, a coin, paper
s=Set(); lathe(s,[(.0,.0),(.036,.0),(.040,.006),(.0405,.018),(.036,.038),(.0285,.056),(.0275,.064),(.0325,.078)],'copper',30); lathe(s,[(.0315,.078),(.0265,.064),(.0275,.056),(.034,.036),(.037,.012),(.0,.006)],'tin',30)
s.tube([(.031,0,.070),(.050,0,.078),(.10,0,.094),(.205,0,.118)],[.0055,.005,.0048,.0062],'copper',9); s.tube([(.095,0,.0925),(.215,0,.1205)],[.0078,.0092],'wood_table_worn#dry',9); s.tube([(.214,0,.120),(.224,0,.1225)],[.008,.004],'copper',9); done(s,'briki')
s=Set(); s.tube([(.0,0,.0),(.055,0,.006),(.095,0,.012)],[.0022,.0017,.0026],'tin',6); s.grid(lambda u,v:(-.018+.020*math.cos(u*6.283)*v,.012*math.sin(u*6.283)*v,-.004+.005*v*v),14,3,'tin'); s.grid(lambda u,v:(-.018+.020*math.cos(-u*6.283)*v,.012*math.sin(-u*6.283)*v,-.0045+.005*v*v),14,3,'tin'); done(s,'spoon')
s=Set(); s.tube([(-.2,0,0),(.2,0,0)],.05,'bark',12,.4); [s.face([(x,math.cos(6.28319*t/12)*.05,math.sin(6.28319*t/12)*.05) for t in range(12)][::f],'wood_ends',[(.5+.5*math.cos(6.28319*t/12),.5+.5*math.sin(6.28319*t/12)) for t in range(12)][::f]) for x,f in((.2,1),(-.2,-1))]; done(s,'log')
s=Set(); disc(s,(0,0,0),1.,'surface',36); done(s,'disc')
s=Set(); 
def ash(u,v): a=u*6.28319; q=.142*v; return (math.cos(a)*q*1.02,math.sin(a)*q*.98,.012*noise.noise(V((math.cos(a)*q*26,math.sin(a)*q*26,1)))+.010*(1-v*v))
s.grid(ash,40,14,'embers')
for i in range(46): # broken charcoal, no two pieces alike
    a=r.random()*6.28; q=.128*math.sqrt(r.random()); k=r.uniform(.010,.021); c=V((math.cos(a)*q,math.sin(a)*q,.010+k*.4+.012*(1-q/.13))); sd=r.random()*50; ax=(1.,r.uniform(.5,.9),r.uniform(.45,.8)); t0=r.random()*3
    def lump(u,v):
        th=u*6.28319; ph=(v-.5)*math.pi; d=V((math.cos(th)*math.cos(ph),math.sin(th)*math.cos(ph),math.sin(ph))); d=V([math.copysign(abs(e)**.55,e) for e in d]); w=k*(1+.35*noise.noise(d*1.4+V((sd,0,0)))); x,y,z=d.x*w*ax[0],d.y*w*ax[1],d.z*w*ax[2]; return tuple(c+V((x*math.cos(t0)-y*math.sin(t0),x*math.sin(t0)+y*math.cos(t0),z)))
    s.grid(lump,9,6,'embers',(1,1),False)
done(s,'embers')
s=Set(); s.grid(lambda u,v:(-.075+.15*u,-.05+.1*v,.004*math.sin(u*5)*math.sin(v*3+1)),8,6,'note'); s.grid(lambda u,v:(.075-.15*u,-.05+.1*v,.0035*math.sin((1-u)*5)*math.sin(v*3+1)),8,6,'note'); done(s,'note')
s=Set(); lathe(s,[(0,0),(.013,0),(.0135,.0006),(.0135,.0016),(.013,.0022),(0,.0022)],'copper',20); done(s,'coin')
# --- ropes that hold the basket, from the hook down to its rim
s=Set()
for a in(45,135,225,315): p=V((math.cos(math.radians(a))*.215,math.sin(math.radians(a))*.165,.13)); s.tube([p,V((0,0,.62))],.0055,'rope',5)
s.tube(bend([(0,0,.60),(0,0,.70),(.03,0,.75),(0,0,.79),(-.03,0,.75)],5),.007,'iron#rusty',7); cloth(s,-.17,.17,0,.0,.01,'cloth#check',3,False); s.grid(lambda u,v:(-.20+.40*u,-.155+.31*v,.055+.02*noise.noise(V((u*4,v*4,3)))+.075*max(0,abs(u-.5)*2-.75)*4*.5+.05*max(0,abs(v-.5)*2-.75)*2),18,14,'cloth#check',(1,1)); done(s,'sling')
# --- door leaf (hinge at the origin), hatch cover held up
s=Set()
for i in range(6): plank(s,(-.93+i*.155,-.02,.02),(-.93+i*.155+.15,.02,2.06),'wood_planks_grey#moss',r)
for z in(.25,1.0,1.75): plank(s,(-.92,.02,z),(-.01,.05,z+.13),'wood_planks_grey#moss',r)
s.tube([(-.85,.05,1.03),(-.85,.10,1.03),(-.74,.10,1.03)],.011,'iron',7); s.tube([(-.85,-.02,1.03),(-.85,-.07,1.03),(-.74,-.07,1.03)],.011,'iron',7); done(s,'door')
s=Set()
for i in range(16): x=HATCH[0]+.02+i*.1795; plank(s,(x,-1.05,0),(x+.174,0,.026),'wood_planks_grey#moss',r)
for y in(-.92,-.12): plank(s,(HATCH[0]+.03,y-.05,.026),(HATCH[1]-.02,y+.05,.052),'wood_planks_grey#moss',r)
done(s,'flap')
print('shapes',len(SETS)); exec(open(HERE+'/town.py',encoding='utf-8').read()); exec(open(HERE+'/things.py',encoding='utf-8').read())
if DO=='export':
    import bmesh
    os.makedirs(OUT+'/Made',exist_ok=True); out=OUT+'/Made'
    for o in SETS: save(o.name,[o])
    json.dump(dict(things=PUT,houses=TOWN,bulbs=[dict(x=b[0],y=b[1],z=b[2]) for b in BULBS]),open(OUT+'/layout.json','w'),indent=0); print('things',len(PUT),'houses',len(TOWN),'bulbs',len(BULBS))
else: exec(open(HERE+'/preview.py',encoding='utf-8').read())
