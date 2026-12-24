import sys; exec(open(sys.argv[sys.argv.index('--')+4],encoding='utf-8').read()); OUT=A[2]
fresh(); FOG.update(colour=(.80,.70,.58),k=.0042,power=1.2,near=20.); R=random.Random(5)
COL=dict(orange=(.80,.17,.02),avocado=(.24,.27,.05),mustard=(.68,.38,.04),brown=(.12,.05,.025),cream=(.78,.68,.50),white=(.78,.75,.68),steel=(.55,.55,.55),black=(.02,.02,.022),teal=(.03,.26,.28))
def look(m,t,b,st,tint):
    g=node(t,'NewGeometry')
    if st=='shell':
        n=node(t,'TexNoise'); n.inputs['Scale'].default_value=1.1; n.inputs['Detail'].default_value=10; mp=node(t,'Mapping'); mp.inputs['Scale'].default_value=(1,1,.22); t.links.new(g.outputs['Position'],mp.inputs[0]); t.links.new(mp.outputs[0],n.inputs[0]); r=node(t,'ValToRGB'); c=COL[tint]; r.color_ramp.elements[0].position=.30; r.color_ramp.elements[1].position=.58; r.color_ramp.elements[0].color=(*[x*.66 for x in c],1); r.color_ramp.elements[1].color=(*c,1); t.links.new(n.outputs[0],r.inputs[0]); t.links.new(r.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.62
        f=node(t,'TexNoise'); f.inputs['Scale'].default_value=22; f.inputs['Detail'].default_value=8; t.links.new(g.outputs['Position'],f.inputs[0]); bp=node(t,'Bump'); bp.inputs['Strength'].default_value=.22; bp.inputs['Distance'].default_value=.02; t.links.new(f.outputs[0],bp.inputs['Height']); t.links.new(bp.outputs[0],b.inputs['Normal']); return True
    if st=='gloss': b.inputs['Base Color'].default_value=(*COL[tint],1); b.inputs['Roughness'].default_value=.22; b.inputs['Coat Weight'].default_value=.7; return True
    if st=='chrome': b.inputs['Base Color'].default_value=(.75,.75,.74,1); b.inputs['Metallic'].default_value=1; b.inputs['Roughness'].default_value=.14; return True
    if st=='amber': b.inputs['Base Color'].default_value=(.10,.045,.015,1); b.inputs['Roughness'].default_value=.05; b.inputs['Coat Weight'].default_value=1.; b.inputs['Emission Color'].default_value=(1,.45,.12,1); b.inputs['Emission Strength'].default_value=.22; return True
    if st=='clear': b.inputs['Base Color'].default_value=(.8,.9,.88,1); b.inputs['Roughness'].default_value=.04; b.inputs['Alpha'].default_value=.16; m.surface_render_method='BLENDED'; return True
    if st=='terrazzo':
        v=node(t,'TexVoronoi'); v.inputs['Scale'].default_value=9.; t.links.new(g.outputs['Position'],v.inputs[0]); hs=node(t,'SeparateColor'); t.links.new(v.outputs['Color'],hs.inputs[0]); r=node(t,'ValToRGB'); r.color_ramp.interpolation='CONSTANT'; e=r.color_ramp.elements; e[0].color=(.60,.54,.45,1); e[1].position=.62; e[1].color=(.55,.17,.05,1); q=e.new(.74); q.color=(.10,.08,.07,1); q=e.new(.86); q.color=(.62,.38,.10,1); t.links.new(hs.outputs[0],r.inputs[0]); k=node(t,'Mix',data_type='RGBA'); t.links.new(math_(t,'LESS_THAN',v.outputs['Distance'],.036*9),k.inputs[0]); k.inputs[6].default_value=(.60,.54,.45,1); t.links.new(r.outputs[0],k.inputs[7]); t.links.new(k.outputs[2],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.24; return True
    if st=='road': textured(t,b,CORNER+'/Textures/asphalt_02',(.85,.80,.74),.6,rough=.1); return True
    if st=='island_tree_02_leaves': textured(t,b,CORNER+'/Textures/'+st,(.9,1.05,.5),1.,cut=True); return True
HOOK[0]=look
def port(s,c,ax,r,trim='gloss#orange'): ring(s,c,ax,r,.11*r**.5,trim); disc(s,V(c)+V(ax).normalized()*.02,ax,r,'amber',.16*r)
def capsule(s,trim): pod(s,(0,0,1.5),(3.5,4.4,2.9),'shell#white',.36,44); port(s,(0,-2.13,1.55),(0,-1,0),1.0,trim); port(s,(1.74,.2,1.6),(1,0,0),.55,trim); port(s,(-1.74,.2,1.6),(-1,0,0),.55,trim); s.box((-1.3,-2.05,.14),(1.3,1.9,.24),trim)
CP=[proto(lambda s:capsule(s,'gloss#'+c),f'cap{c}') for c in('orange','mustard','avocado')]
def dome(s,r,trim):
    lathe(s,[(r*1.04,0),(r*1.05,.35)]+[(r*math.cos(a),.35+r*.80*math.sin(a)) for a in[i*math.pi/2/16 for i in range(16)]]+[(.02,.35+r*.8)],'shell#white',56); lathe(s,[(r*.24,r*.78+.2),(r*.24,r*.86+.35),(r*.29,r*.88+.38),(r*.29,r*.92+.42),(.01,r*.95+.45)],trim,30)
    for a in(-90,-32,-148,30,150):
        q=math.radians(a); ax=V((math.cos(q),math.sin(q),.42)).normalized(); p=V((ax.x*r*.985,ax.y*r*.985,.35+ax.z*r*.80)); port(s,p,ax,.95 if a!=-90 else 1.25,trim)
    s.tube([(0,-r*.55,0),(0,-r-1.5,0)],[1.62,1.62],'shell#white',40); s.tube([(0,-r-1.5,0),(0,-r-1.5,0),(0,-r-1.56,0)],[1.30,1.62,1.62],trim,40); s.tube([(0,-r-1.44,0),(0,-r-1.45,0)],[1.32,.01],'amber',36)
DM=[proto(lambda s:dome(s,r,'gloss#'+c),f'dome{c}') for r,c in((4.6,'orange'),(3.7,'mustard'),(5.4,'teal'))]
def saucer(s):
    lathe(s,[(1.1,0),(.8,3),(.72,9),(.95,12.5),(1.8,14)],'shell#white',36); lathe(s,[(1.2,13.6),(4.2,14.7),(6.4,16.2),(6.5,16.5)],'gloss#orange',60); lathe(s,[(6.5,16.5),(6.35,17.0),(5.6,18.0),(3.2,19.2),(.02,19.7)],'shell#white',60)
    for i in range(18): q=i*6.28319/18; ax=V((math.cos(q),math.sin(q),.55)).normalized(); port(s,(math.cos(q)*6.02,math.sin(q)*6.02,17.45),ax,.50,'gloss#mustard')
SC=proto(saucer,'saucer')
def mast(s,floors): 
    lathe(s,[(1.7,0),(1.6,floors*3.2+3),(1.9,floors*3.2+3.4),(1.9,floors*3.2+4.4),(.02,floors*3.2+5.2)],'shell#cream',36); s.tube([(0,0,floors*3.2+5),(0,0,floors*3.2+11)],.07,'chrome',8); lathe(s,[(.02,0),(.35,.35),(.02,.7)],'gloss#orange',20,(0,0,floors*3.2+11))
def tower(x,y,floors,turn):
    put(proto(lambda s:mast(s,floors),f'mast{floors}'),(x,y,0))
    for f in range(floors):
        for a in range(4):
            if R.random()<.15: continue
            an=turn+a*90+(f%2)*45+R.choice((0,0,12)); q=math.radians(an-90); put(CP[R.randrange(3)],(x+math.cos(q)*3.4,y+math.sin(q)*3.4,3.2+f*3.2),an)
way=lambda y:3.2*math.sin(y/17)+.0045*max(0,y-10)**2
s=Set(); road_=lambda u,v:(way(-16+130*v)-3.7+7.4*u,-16+130*v,.02); s.grid(road_,8,150,'road',(1.5,26)); s.grid(lambda u,v:(-90+190*u,-30+190*v,0),4,4,'terrazzo')
for sg in(-1,1): s.tube([(way(-16+i)+sg*3.85,-16+i,.10) for i in range(131)],.15,'shell#cream',8); s.tube([(way(-16+i)+sg*3.3,-16+i,.03) for i in range(131)],.05,'gloss#orange',6)
for x,y,f,t in((-10.5,9,7,60),(-14,31,10,30),(12.5,45,9,-60),(-9,58,6,20)): tower(x,y,f,t)
for x,y,i,t in((9.6,7.5,0,-58),(12.2,22,1,-70),(-10.8,-4.6,1,70),(24,16,2,-80),(-22,20,2,60)): put(DM[i],(x,y,0),t)
for x,y,k in((26,62,1.6),(-24,80,1.9),(5,112,2.),(46,90,1.7)): put(SC,(x,y,0),R.uniform(0,90),k)
# monorail over the street on slim arms
rail=lambda y:V((way(y)+5.0-7.5*math.sin((y-2)/34),y,8.6)); s.tube([rail(-20+i*2) for i in range(70)],.42,'shell#white',12)
for y in(12,32,54,78): p=rail(y); b=V((way(y)+(5.0 if p.x>way(y) else -5.0),y,0)); s.tube(bend([b,b+V((0,0,4.2)),b.lerp(p,.35)+V((0,0,4.8)),p-V((0,0,.35))],8),[.55-.012*i for i in range(25)],'shell#white',16)
for k,y in enumerate((17,22.6,28.2)):
    p=rail(y); d=(rail(y+1)-rail(y-1)).normalized(); s.at=M.Translation(p+V((0,0,1.55)))@M.Rotation(math.atan2(-d.x,d.y),4,'Z'); pod(s,(0,0,0),(2.5,5.4,2.4),'gloss#orange',.30,40); pod(s,(0,0,.42),(2.56,4.7,.82),'amber',.22,32); pod(s,(0,0,-.55),(2.54,5.2,.20),'gloss#cream',.25,30); s.at=M.Identity(4)
# the farm stands inside a glass dome
t_=(1+5**.5)/2; P=[V(p).normalized() for p in((-1,t_,0),(1,t_,0),(-1,-t_,0),(1,-t_,0),(0,-1,t_),(0,1,t_),(0,-1,-t_),(0,1,-t_),(t_,0,-1),(t_,0,1),(-t_,0,-1),(-t_,0,1))]; F=[(0,11,5),(0,5,1),(0,1,7),(0,7,10),(0,10,11),(1,5,9),(5,11,4),(11,10,2),(10,7,6),(7,1,8),(3,9,4),(3,4,2),(3,2,6),(3,6,8),(3,8,9),(4,9,5),(2,4,11),(6,2,10),(8,6,7),(9,8,1)]; F=[tuple(P[i] for i in f) for f in F]
for _ in range(2): F=[q for a,b,c in F for ab,bc,ca in(((a+b).normalized(),(b+c).normalized(),(c+a).normalized()),) for q in((a,ab,ca),(ab,b,bc),(ca,bc,c),(ab,bc,ca))]
C=V((6.9,-1.6,.1)); rr=3.3; seen=set()
for f in F:
    if min(q.z for q in f)<-.05: continue
    s.face([C+q*rr for q in f],'clear')
    for a,b in((0,1),(1,2),(2,0)):
        k=tuple(sorted((tuple(round(x,3) for x in f[a]),tuple(round(x,3) for x in f[b]))))
        if k not in seen: seen.add(k); s.tube([C+f[a]*rr,C+f[b]*rr],.045,'gloss#white',6)
lathe(s,[(3.5,0),(3.5,.35),(3.2,.42)],'gloss#orange',50,(C.x,C.y,0))
for ring_,z in((2.5,.35),(1.6,.95),(.8,1.5)):
    lathe(s,[(ring_*.98+.1,z-.42),(ring_+.38,z-.05),(ring_+.38,z+.06),(ring_-.35,z+.06)],'shell#white',40,(C.x,C.y,.1)); n=int(ring_*6.28/.44)
    for i in range(n): a=i*6.28319/n; put('lettuce',(C.x+ring_*math.cos(a),C.y+ring_*math.sin(a),z+.15),R.uniform(0,360),1.25)
# a wedge of a pickup
def wedge(s):
    L=[(-2.35,.42,.62),(-2.30,.36,.70),(-.75,.30,1.08),(.15,.30,1.10),(2.25,.34,1.02),(2.32,.44,.98)]
    for (y0,a0,b0),(y1,a1,b1) in zip(L,L[1:]):
        for sg in(-1,1): q=[(sg*.98,y0,a0),(sg*.98,y1,a1),(sg*.90,y1,b1),(sg*.90,y0,b0)]; s.face(q if sg>0 else q[::-1],'gloss#orange')
        if y1<=.2: s.face([(-.90,y0,b0),(.90,y0,b0),(.90,y1,b1),(-.90,y1,b1)],'gloss#orange')
        s.face([(-.98,y1,a1),(.98,y1,a1),(.98,y0,a0),(-.98,y0,a0)],'gloss#black')
    s.face([(-.98,-2.35,.42),(.98,-2.35,.42),(.90,-2.35,.62),(-.90,-2.35,.62)],'gloss#black'); s.face([(.98,2.32,.44),(-.98,2.32,.44),(-.90,2.32,.98),(.90,2.32,.98)],'gloss#orange')
    A_=[(-.88,-.95,1.04),(.88,-.95,1.04),(.70,-.05,1.55),(-.70,-.05,1.55)]; B_=[(-.70,.35,1.55),(.70,.35,1.55),(.86,.62,1.08),(-.86,.62,1.08)]; s.face(A_,'gloss#black'); s.face([A_[3],A_[2],B_[1],B_[0]],'gloss#orange'); s.face([B_[0],B_[1],B_[2],B_[3]],'gloss#black')
    for sg in(-1,1): q=[(sg*.88,-.95,1.04),(sg*.86,.62,1.08),(sg*.70,.35,1.55),(sg*.70,-.05,1.55)]; s.face(q if sg>0 else q[::-1],'gloss#black')
    for lo,hi in(((-.90,.66,.98),(-.80,2.28,1.10)),((.80,.66,.98),(.90,2.28,1.10)),((-.90,2.2,.98),(.90,2.31,1.10))): s.box(lo,hi,'gloss#orange')
    s.box((-.80,.66,.60),(.80,2.2,.68),'gloss#black'); s.box((-.93,2.30,.72),(.93,2.36,.82),'red'); s.box((-.97,2.28,.50),(.97,2.44,.60),'chrome')
    for z in(.50,.58): s.box((-.985,-1.0,z),(.985,1.0,z+.04),'gloss#cream')
    for x in(-.90,.90):
        for y in(-1.45,1.45): sg=1 if x>0 else -1; s.tube([(x-sg*.14,y,.36),(x-sg*.14,y,.36),(x+sg*.08,y,.36),(x+sg*.12,y,.36)],[.02,.36,.36,.33],'gloss#black',32); s.tube([(x+sg*.12,y,.36),(x+sg*.13,y,.36),(x+sg*.08,y,.36)],[.27,.25,.01],'chrome',30)
glow('red',(1,.02,.005),.9); W=proto(wedge,'wedge'); put(W,(way(-2.6)-1.35,-3.4,.02),176)
bs=M.Translation((way(-2.6)-1.35,-3.4,.02))@M.Rotation(math.radians(176),4,'Z')
for x,y,z in((-.4,1.05,.80),(.3,1.05,.80),(-.4,1.55,.80),(.3,1.55,.80),(-.05,1.3,1.06)): put('crate_tomatoes',bs@V((x,y,z)),176+R.uniform(-5,5),1.12)
for x,y,k in((-5.6,3.4,1.3),(-6.2,16,1.6),(8.2,14.6,1.4),(-7,25,1.7),(9.8,32,1.9),(-5.8,44,1.8),(6.8,60,2.)): lathe(s,[(1.0,0),(1.25,.5),(1.15,.6),(.02,.55)],'gloss#mustard',36,(way(y)*.4+x,y,0)); put('island_tree_02',(way(y)*.4+x,y,.45),R.uniform(0,360),k)
for y,sg in((2,-1),(14,1),(26,-1),(38,1)): # lamps like flowers
    b=V((way(y)+sg*4.5,y,0)); s.tube(bend([b,b+V((0,0,2.6)),b+V((-sg*.2,0,4.4)),b+V((-sg*1.1,0,5.0))]),.07,'gloss#white',10); lathe(s,[(.04,.35),(.22,.28),(.52,0),(.48,-.02)],'gloss#orange',28,b+V((-sg*1.15,0,4.75))); lathe(s,[(.02,-.3),(.22,-.2),(.28,0),(.2,.1)],'bulb',20,b+V((-sg*1.15,0,4.78)))
glow('bulb',(1,.78,.45),2.5); s.build('Town'); light('SUN',(0,0,50),(1,.80,.56),5.2,.012,to=(34,30,12)); sky('qwantani_noon_puresky_2k',.62,200)
shoot(OUT+'/retro-street.jpg',(1.3,-12.0,2.7),(.2,8,3.9),56,.45,samples=int(A[4]))
