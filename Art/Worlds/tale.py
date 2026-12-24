import sys; exec(open(sys.argv[sys.argv.index('--')+4],encoding='utf-8').read()); OUT=A[2]
fresh(); FOG.update(colour=(.045,.085,.13),k=.012,power=1.2,near=7.,low=(-1.,9.,1.9)); R=random.Random(12)
glow('lamp',(1,.42,.09),5); glow('ember',(1,.36,.06),9)
def look(m,t,b,st,tint):
    if st=='glass':
        oi=node(t,'NewGeometry'); n=node(t,'TexNoise'); n.inputs['Scale'].default_value=.9; t.links.new(oi.outputs['Position'],n.inputs[0]); r=node(t,'MapRange'); r.inputs[1].default_value=.40; r.inputs[2].default_value=.56; r.inputs[4].default_value=2.2; t.links.new(n.outputs[0],r.inputs[0]); b.inputs['Base Color'].default_value=(.03,.025,.02,1); b.inputs['Emission Color'].default_value=(1,.47,.13,1); t.links.new(r.outputs[0],b.inputs['Emission Strength']); return True
    if st=='clay_roof_tiles_02': textured(t,b,CORNER+'/Textures/'+st,(.24,.27,.36),1.3,sat=.35,rough=.25); return True
    if st=='cobblestone_floor_04': textured(t,b,CORNER+'/Textures/'+st,(.50,.55,.66),1.4,rough=.42); return True
    if st in('coat','hat','scarf','skin','pumpkin','stem'):
        c=dict(coat=(.022,.022,.03),hat=(.014,.013,.018),scarf=(.34,.035,.02),skin=(.42,.25,.17),pumpkin=(.72,.19,.02),stem=(.12,.13,.05))[st]; b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=.85 if st!='pumpkin' else .42
        if st in('coat','hat','scarf'): b.inputs['Sheen Weight'].default_value=.5
        return True
    if st=='moon':
        tc=node(t,'TexCoord'); n=node(t,'TexNoise'); n.inputs['Scale'].default_value=.035; n.inputs['Detail'].default_value=9; t.links.new(tc.outputs['Object'],n.inputs[0]); r=node(t,'ValToRGB'); r.color_ramp.elements[0].position=.40; r.color_ramp.elements[0].color=(.50,.49,.42,1); r.color_ramp.elements[1].position=.60; r.color_ramp.elements[1].color=(1,.94,.76,1); t.links.new(n.outputs[0],r.inputs[0]); e=node(t,'Emission'); e.inputs[1].default_value=1.5; t.links.new(r.outputs[0],e.inputs[0]); KEEPFOG.append(1); return e.outputs[0]
    return None
KEEPFOG=[]; HOOK[0]=look
PAL=[('worn_mossy_plasterwall#blue','wood_shutter#dark'),('rough_plaster_broken#grey','wood_shutter#brown'),('red_plaster_weathered#dark','wood_shutter#dark'),('yellow_plaster#brown','wood_shutter#green'),('worn_mossy_plasterwall#brown','wood_shutter#dark')]
def crooked(i,w,H,f,b,shop,rise,lean,twist,belly):
    a,sh=PAL[i%5]; D=5.5; s=Set(); house(s,-w/2,w/2,H,D,a,'painted_plaster_wall#dark',sh,f,b,shop,i*5+3,False,set())
    o=.45; r=Set()
    # the ridge runs front to back, so the point faces the street
    keep=r.at
    for sg in(1,-1): r.at=M.Translation((0,D/2,0))@M.Rotation(math.radians(90*sg),4,'Z')@M.Translation((0,0,0)); tiles(r,-D/2-o,D/2+o,-w/2-o,H-.35,0,H+rise)
    r.at=keep; r.face([(-w/2,0,H-.02),(w/2,0,H-.02),(0,0,H+rise-.25)],a); r.face([(w/2,D,H-.02),(-w/2,D,H-.02),(0,D,H+rise-.25)],a)
    for z in(.30,.58): r.box((-w/2*(1-z),-.09,H+rise*z-.09),(w/2*(1-z),.02,H+rise*z+.09),'wood_shutter#dark',turn=True)
    r.box((-.42,-.05,H+rise*.32),(.42,.0,H+rise*.32+1.15),'wood_shutter#dark'); r.box((-.32,-.07,H+rise*.32+.1),(.32,-.04,H+rise*.32+1.05),'glass')
    c=w*.24; r.box((c-.35,D*.45,H+rise*.3),(c+.35,D*.45+.7,H+rise*1.12),'rustic_stone_wall_02'); r.box((c-.45,D*.45-.1,H+rise*1.12),(c+.45,D*.45+.8,H+rise*1.17),'rustic_stone_wall_02')
    for x in(-w/2+.05,w/2-.05): r.tube([(x,-.05,0),(x,-.07,H)],.11,'wood_shutter#dark',5)
    for k in range(1,f+1): r.box((-w/2,-.10,H*k/f-.1),(w/2,.02,H*k/f+.12),'wood_shutter#dark',turn=True)
    T=H+rise
    def warp(v):
        q=v.z/T; sw=1+.17*math.sin(min(1,v.z/H)*math.pi*.5)+belly*math.sin(q*6.5+i); x=v.x*sw; y=v.y-(.55*min(1,v.z/H)**2); x+=lean*q*q*T*.16+.22*math.sin(q*5+i*2)*q; 
        if v.z>H: k=(v.z-H)/rise; x+=.42*lean*k*k*2; y+=.5*k*k*math.sin(i*3)
        an=twist*q; return V((x*math.cos(an)-(y-2.5)*math.sin(an),x*math.sin(an)+(y-2.5)*math.cos(an)+2.5,v.z))
    out=[]
    for q in(s,r):
        q.v=[warp(v) for v in q.v]; ob=q.build(f'tale{i}'); out.append((ob.data,M.Identity(4),ob.name)); bpy.data.objects.remove(ob)
    return out
SH=[('door','window'),('door',),('window','door'),('door','window')]
H_=[crooked(i,*a) for i,a in enumerate([(5.2,6.9,2,2,SH[0],6.2,1.3,.12,.05),(3.8,8.6,3,1,SH[1],7.4,-1.7,-.14,.04),(6,6.4,2,2,SH[2],7.2,-1.1,.10,.06),(4.2,7.6,2,1,SH[1],9.4,2.0,.16,.04),(5,6.0,2,2,SH[3],5.6,-1.5,-.12,.06),(3.6,9.8,3,1,SH[1],8.2,1.3,.14,.05)])]
W=[5.2,3.8,6,4.2,5,3.6]
way=lambda y: 1.9*math.sin(y/9.5)-.012*max(0,y-10)**2*.35; hill=lambda y: .055*max(0,y-6)+.0012*max(0,y-6)**2
g=Set(); g.grid(lambda u,v:(way(-16+80*v)-12+24*u,-16+80*v,hill(-16+80*v)+.09*noise.noise(V((u*14,v*50,2)))),40,170,'cobblestone_floor_04',(12,40)); g.build('Ground')
for side in(-1,1):
    y=-13
    while y<56:
        i=R.randrange(6); w=W[i]; c=y+w/2; put(H_[i],(way(c)+side*(5.6+R.uniform(-.15,.35)),c,hill(c)-.1),(90 if side<0 else -90)-math.degrees(math.atan(way(c+1)-way(c)))+R.uniform(-5,5),R.uniform(.94,1.1)); y+=w+R.choice((.0,.25,.6,1.6))
for x,y,z,k in((-26,60,3,1.5),(-34,72,4,1.8),(20,66,4,1.6),(9,80,6,1.8),(-14,84,6,1.7),(29,54,2,1.5)): put(H_[R.randrange(6)],(x,y,z),R.uniform(-30,30),k)
# lamps that hang from bent iron
def lamp(s,h,b):
    c=bend([(0,0,0),(.05,0,h*.3),(-.10,0,h*.62),(.02,0,h*.9),(b*.35,0,h*1.02),(b*.8,0,h*.98),(b,0,h*.88),(b*.93,0,h*.80)]); s.tube(c,[.085-.065*i/len(c) for i in range(len(c))],'iron',8); x=b*.93; z=h*.80
    s.tube([(x,0,z+.02),(x,0,z-.03),(x,0,z-.12),(x,0,z-.16)],[.02,.05,.21,.23],'iron',6); s.tube([(x,0,z-.16),(x,0,z-.52)],[.17,.11],'lamp',6); s.tube([(x,0,z-.52),(x,0,z-.56),(x,0,z-.62)],[.13,.13,.02],'iron',6)
LP=[proto(lambda s:lamp(s,h,b),f'lamp{i}') for i,(h,b) in enumerate(((4.3,1.),(3.7,-.9)))]
for y,sd,k in((-3.6,1,1),(4.2,-1,0),(12.5,1,1),(21,-1,0),(30,1,1)):
    x=way(y)+sd*4.1; put(LP[k],(x,y,hill(y)),0); h,b=((4.3,1.),(3.7,-.9))[k]; light('POINT',(x+b*.93,y,hill(y)+h*.8-.75),(1,.48,.15),240,.12)
# long thin people
def person(s,h,seed,hat,arm):
    rr=random.Random(seed); fold=lambda a,q:1+.10*q*math.sin(a*9+seed)+.05*q*math.sin(a*17)
    pr=[(.0,.30),(.05,.31),(.30,.235),(.52,.165),(.66,.150),(.78,.185),(.835,.135),(.86,.055)]
    def P(u,v):
        z=v*.86; k=max(j for j in range(len(pr)-1) if pr[j][0]<=z+1e-6 ); a,b_=pr[k],pr[min(k+1,len(pr)-1)]; q=min(1,(z-a[0])/max(1e-6,b_[0]-a[0])); r=(a[1]+(b_[1]-a[1])*q)*h*.40; an=u*2*math.pi; return (math.cos(an)*r*fold(an,1-v),math.sin(an)*r*.74*fold(an,1-v)+.03*h*v*v,.05*h+z*h)
    s.grid(P,40,40,'coat'); top=.91*h
    s.tube([(0,.028*h,top-.045*h),(0,.03*h,top-.01*h)],.027*h,'skin',10); s.tube([(0,.03*h,top+.03*h+.042*h*math.sin(t)) for t in[-1.55+3.1*j/9 for j in range(10)]],[max(.004,.035*h*math.cos(t)) for t in[-1.55+3.1*j/9 for j in range(10)]],'skin',14)
    s.tube([(0,.03*h,top-.05*h),(0,.03*h,top-.025*h),(0,.03*h,top-.0*h)],[.062*h,.066*h,.045*h],'scarf',14); s.grid(lambda u,v:(-.03*h+.045*h*u+.02*math.sin(v*4),-.075*h-.02*v,top-.03*h-.24*h*v),4,10,'scarf'); 
    z=top+.055*h
    if hat: s.tube([(0,.03*h,z-.004),(0,.03*h,z+.006)],[.10*h,.098*h],'hat',22); s.tube([(0,.03*h,z),(0,.03*h,z+.05*h),(.005,.035*h,z+.16*h),(.01,.045*h,z+.165*h),(.01,.045*h,z+.166*h)],[.050*h,.046*h,.054*h,.05*h,.001],'hat',18)
    else: s.tube([(0,.03*h,z-.004),(0,.03*h,z+.006)],[.12*h,.118*h],'hat',22); s.tube([(0,.03*h,z),(.01,.04*h,z+.07*h),(.03,.07*h,z+.15*h),(.07,.11*h,z+.19*h),(.12,.13*h,z+.18*h)],[.050*h,.038*h,.021*h,.012*h,.002],'hat',18)
    for sg in(-1,1):
        e=(sg*.16*h,-.02*h+(0 if sg<0 else -.1*h*arm),.56*h); hd=(sg*.13*h,-.03*h-(0 if sg<0 else .22*h*arm),.42*h+(0 if sg<0 else .12*h*arm)); c=bend([(sg*.07*h,.02*h,.795*h),(sg*.125*h,.01*h,.70*h),e,hd],5); s.tube(c,[.034*h-.008*h*i/len(c) for i in range(len(c))],'coat',12); d=(V(hd)-V(e)).normalized(); s.tube([hd,V(hd)+d*.05*h],[.013*h,.010*h],'skin',7)
        s.tube([(sg*.035*h,0,0),(sg*.035*h,0,.10*h)],.02*h,'hat',7); s.tube([(sg*.035*h,.02*h,.014*h),(sg*.04*h,-.055*h,.012*h)],[.02*h,.013*h],'hat',7)
    if arm: s.tube([V(hd)+V((0,-.02,0)),V(hd)+V((0,-.03,-.16))],.008,'iron',4); q=V(hd)+V((0,-.03,-.16)); s.tube([q,q-V((0,0,.05)),q-V((0,0,.07))],[.02,.085,.09],'iron',6); s.tube([q-V((0,0,.07)),q-V((0,0,.25))],[.075,.06],'lamp',6)
def folk(h,seed,hat,arm,at,turn): put(proto(lambda s:person(s,h,seed,hat,arm),f'p{seed}'),at,turn)
hero=(way(-3.2)+1.55,-4.5,.0); folk(2.18,1,True,1,hero,172); light('POINT',(hero[0]-.32,hero[1]+.62,.98),(1,.48,.15),45,.08)
for h,sd,hat,arm,dx,y,tn in((2.45,2,False,0,-2.5,3.6,30),(2.1,3,True,0,-2.1,4.3,205),(1.35,4,False,0,2.3,5.6,-100),(2.55,5,True,0,2.75,6.5,80),(2.4,6,False,1,.7,16.5,0),(2.3,7,True,0,-1.6,25,20)): folk(h,sd,hat,arm,(way(y)+dx,y,hill(y)),tn)
# pumpkins, some of them far too big
def pumpkin(s,r):
    def P(u,v): a=u*2*math.pi; t=math.pi*(v-.5); k=1-.13*(1-abs(math.cos(a*6)))**1.5; q=math.cos(t)*r*k; return (q*math.cos(a),q*math.sin(a),r*.76*(.97+math.sin(t)*(1-.18*math.exp(-(math.cos(t)*3)**2))))
    s.grid(P,72,18,'pumpkin'); s.tube([(0,0,r*1.25),(.04*r,0,r*1.5),(.22*r,.05*r,r*1.72)],[.15*r,.09*r,.10*r],'stem',7)
PK=proto(lambda s:pumpkin(s,1.),'pumpkin')
for dx,y,k in((-3.0,-2.6,.52),(-2.4,-1.9,.30),(-3.15,-1.4,.36),(3.0,.6,.58),(2.45,1.4,.30),(3.05,1.9,.38),(-2.9,9.4,.95),(-2.0,10.4,.4),(3.0,10.6,.6)): put(PK,(way(y)+dx,y,hill(y)),R.uniform(0,360),k)
# the lorry is the same pickup drawn tall and thin on big wheels
cy=2.0; base=M.Translation((way(cy)-.5,cy,.02+hill(cy)))@M.Rotation(math.radians(184-6),4,'Z'); K=V((.86,.80,1.52)); lift=.42
for me,mx,n in load('pickup',('Plates',)):
    o=bpy.data.objects.new(n,me); bpy.context.collection.objects.link(o)
    if n.startswith('Wheel'): vs=[mx@v.co for v in me.vertices]; c=(V([min(v[j] for v in vs) for j in range(3)])+V([max(v[j] for v in vs) for j in range(3)]))/2; o.matrix_world=base@M.Translation((c.x*1.02,c.y*K.y,.52))@M.Diagonal((.7,1.5,1.5,1))@M.Translation(-c)@mx
    else: o.matrix_world=base@M.Translation((0,0,lift-.38*K.z+.25))@M.Diagonal((*K,1))@mx
for x,y,z,k in((-.02,1.25,1.42,.52),(.25,.75,1.4,.33),(-.30,.62,1.38,.30),(.10,1.0,2.05,.30)): p=base@V((x,y,z)); put(PK,p,R.uniform(0,360),k)
for sg in(-1,1): p=base@V((sg*.52,1.86,1.2)); light('POINT',p,(1,.05,.02),5,.05)
light('SPOT',base@V((0,-2.0,1.25)),(1,.72,.36),900,.1,to=base@V((0,-12,.2)),angle=60)
s=Set()
for y in(7,15.5,24): # signs and wires between the roofs
    a=V((way(y)-5.4,y,hill(y)+5.6)); b=V((way(y)+5.4,y+1.4,hill(y)+6.3)); s.tube([a+(b-a)*(i/20)-V((0,0,1.3*4*(i/20)*(1-i/20))) for i in range(21)],.018,'iron',4)
    for i in(4,8,12,16): q=a+(b-a)*(i/20)-V((0,0,1.3*4*(i/20)*(1-i/20))); s.tube([q,q-V((0,0,.14))],.01,'iron',4); s.tube([q-V((0,0,.14)),q-V((0,0,.22)),q-V((0,0,.38)),q-V((0,0,.46))],[.05,.13,.13,.05],'lamp',8)
s.build('Wires'); m=Set(); m.face([(-46,330,18),(74,330,18),(74,330,138),(-46,330,138)],'moon'); mo=bpy.data.meshes.new('Moon'); n=96; C=V((-22,330,150)); rad=37
mo.from_pydata([C+V((math.cos(6.28319*i/n)*rad,0,math.sin(6.28319*i/n)*rad)) for i in range(n)],[],[tuple(range(n))]); mo.materials.append(bpy.data.materials.new('moon')); bpy.context.collection.objects.link(bpy.data.objects.new('Moon',mo))
for x,y,k in((-3.4,8.2,1.5),(3.5,19,1.7)): put('island_tree_02',(way(y)+x,y,hill(y)),R.uniform(0,360),k,skip=('island_tree_02_LOD0.002',),stretch=(.8,.8,1.6))
light('SUN',(0,0,50),(.50,.66,1.),5.,.02,to=(26,-34,24)); sky(strength=.8,top=(.010,.022,.055),low=(.055,.10,.14))
_fog=fog
def fog(t,sh):
    if KEEPFOG: KEEPFOG.clear(); return sh
    return _fog(t,sh)
shoot(OUT+'/tale-street.jpg',(1.2,-10.8,1.9),(-.7,12,5.9),60,1.1,samples=int(A[4]),roll=-1.5)
