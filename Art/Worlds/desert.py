import sys; exec(open(sys.argv[sys.argv.index('--')+4],encoding='utf-8').read()); OUT=A[2]
fresh(); FOG.update(colour=(.86,.56,.32),k=.0062,power=1.15,near=10.); R=random.Random(8)
def look(m,t,b,st,tint):
    g=node(t,'NewGeometry')
    if st=='sand':
        n=node(t,'TexNoise'); n.inputs['Scale'].default_value=.6; n.inputs['Detail'].default_value=9; t.links.new(g.outputs['Position'],n.inputs[0]); r=node(t,'ValToRGB'); r.color_ramp.elements[0].position=.3; r.color_ramp.elements[1].position=.7; r.color_ramp.elements[0].color=(.42,.22,.095,1); r.color_ramp.elements[1].color=(.68,.42,.21,1); t.links.new(n.outputs[0],r.inputs[0]); t.links.new(r.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.95
        w=node(t,'TexWave'); w.inputs['Scale'].default_value=1.5; w.inputs['Distortion'].default_value=7.; w.inputs['Detail'].default_value=3.; w.inputs['Detail Scale'].default_value=.6; t.links.new(g.outputs['Position'],w.inputs[0]); f=node(t,'TexNoise'); f.inputs['Scale'].default_value=30; t.links.new(g.outputs['Position'],f.inputs[0]); h=math_(t,'ADD',w.outputs[0],math_(t,'MULTIPLY',f.outputs[0],.5)); bp=node(t,'Bump'); bp.inputs['Strength'].default_value=.45; bp.inputs['Distance'].default_value=.05; t.links.new(h,bp.inputs['Height']); t.links.new(bp.outputs[0],b.inputs['Normal']); return True
    if st=='hull':
        c=dict(red=(.42,.09,.05),blue=(.06,.17,.24),white=(.58,.55,.48),yellow=(.60,.34,.05),green=(.13,.22,.14),bare=(.26,.24,.22))[tint]; n=node(t,'TexNoise'); n.inputs['Scale'].default_value=.55; n.inputs['Detail'].default_value=12; n.inputs['Roughness'].default_value=.68; mp=node(t,'Mapping'); mp.inputs['Scale'].default_value=(1,1,.42); t.links.new(g.outputs['Position'],mp.inputs[0]); t.links.new(mp.outputs[0],n.inputs[0]); r=node(t,'ValToRGB'); e=r.color_ramp.elements; e[0].position=.44; e[0].color=(.14,.045,.018,1); e[1].position=.57; e[1].color=(*c,1); q=e.new(.505); q.color=(.30,.11,.035,1); t.links.new(n.outputs[0],r.inputs[0]); t.links.new(r.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.62; b.inputs['Metallic'].default_value=.15; bp=node(t,'Bump'); bp.inputs['Strength'].default_value=.35; bp.inputs['Distance'].default_value=.03; t.links.new(n.outputs[0],bp.inputs['Height']); t.links.new(bp.outputs[0],b.inputs['Normal']); return True
    if st=='mud': 
        n=node(t,'TexNoise'); n.inputs['Scale'].default_value=2.2; n.inputs['Detail'].default_value=10; t.links.new(g.outputs['Position'],n.inputs[0]); r=node(t,'ValToRGB'); r.color_ramp.elements[0].color=(.36,.18,.08,1); r.color_ramp.elements[1].color=(.66,.40,.21,1); t.links.new(n.outputs[0],r.inputs[0]); t.links.new(r.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.95; bp=node(t,'Bump'); bp.inputs['Strength'].default_value=.6; bp.inputs['Distance'].default_value=.06; t.links.new(n.outputs[0],bp.inputs['Height']); t.links.new(bp.outputs[0],b.inputs['Normal']); return True
    if st=='sail': c=dict(red=(.62,.10,.05),cream=(.78,.62,.40),teal=(.05,.32,.33),ochre=(.72,.36,.06))[tint]; b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=.9; tr=node(t,'BsdfTranslucent'); tr.inputs[0].default_value=(*c,1); mx=node(t,'MixShader'); mx.inputs[0].default_value=.5; t.links.new(b.outputs[0],mx.inputs[1]); t.links.new(tr.outputs[0],mx.inputs[2]); return mx.outputs[0]
    if st=='palm': c=(.10,.19,.035); b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=.5; tr=node(t,'BsdfTranslucent'); tr.inputs[0].default_value=(.22,.34,.05,1); mx=node(t,'MixShader'); mx.inputs[0].default_value=.4; t.links.new(b.outputs[0],mx.inputs[1]); t.links.new(tr.outputs[0],mx.inputs[2]); return mx.outputs[0]
    if st=='water': b.inputs['Base Color'].default_value=(.01,.07,.075,1); b.inputs['Roughness'].default_value=.05; return True
    if st=='body': textured(t,b,CORNER+'/Textures/green_metal_rust',(1.5,.85,.42),1.4); return True
    if st=='dark': b.inputs['Base Color'].default_value=(.02,.016,.014,1); return True
HOOK[0]=look; glow('lampion',(1,.45,.12),7); glow('win',(1,.42,.12),1.1)
def ship(s,L,B,H,col):
    """Half a freighter standing in the sand, bow towards -y."""
    def P(sg): 
        def f(u,v): y=-L/2+L*u; q=min(1,(u/.34))**.62; z=v; w=B/2*q*(z**(.30+.55*(1-q))*.86+.14*z); return (sg*w,y-(1-u)**4*3.2*z,H*z*(1+.20*(1-min(1,u*2.2))**2))
        return f
    s.grid(P(1),60,16,'hull#'+col); s.grid(lambda u,v:P(-1)(1-u,v),60,16,'hull#'+col)
    for sg in(-1,1): s.tube([V(P(sg)(i/40,1.)) for i in range(41)],.16,'hull#white',8); s.tube([V(P(sg)(i/40,.70))+V((sg*.02,0,0)) for i in range(41)],.10,'hull#bare',6)
    s.face([(-B/2,L/2,0),(-B/2,L/2,H),(B/2,L/2,H),(B/2,L/2,0)],'hull#bare')
    for i in range(9):
        u=.30+i*.075
        for sg in(-1,1): p=V(P(sg)(u,.50 if i%2 else .82)); ring(s,p+V((sg*.03,0,0)),(sg,0,.0),.34,.06,'hull#white',20,6); disc(s,p+V((sg*.05,0,0)),(sg,0,0),.33,'win',.0,18)
    for k,(w,d,h) in enumerate(((B*.70,L*.36,2.7),(B*.58,L*.28,2.5),(B*.46,L*.16,2.4))):
        z=H+sum((2.7,2.5,2.4)[:k]); y=L*.12; s.box((-w/2,y,z),(w/2,y+d,z+h),'hull#white'); s.box((-w/2-.5,y-.8,z+h-.02),(w/2+.5,y+d+.5,z+h+.12),'hull#bare')
        for i in range(int(w/1.3)): x=-w/2+.75+i*1.3; s.box((x-.35,y-.03,z+1.0),(x+.35,y,z+1.95),'win')
        for i in range(int(d/1.5)):
            for sg in(-1,1): yy=y+.9+i*1.5; s.box((sg*w/2-.03,yy-.38,z+1.0),(sg*w/2+.03,yy+.38,z+1.95),'win')
    s.tube([(0,L*.30,H+7),(0,L*.31,H+11.5)],[.9,.8],'hull#'+('red' if col!='red' else 'yellow'),20)
SH=[proto(lambda s:ship(s,*k),f'ship{i}') for i,k in enumerate(((26,8.5,7.5,'red'),(19,6.6,5.4,'blue')))]
def plane(s): # a cabin with its tail, cut off and turned into a house
    pr=[(1.0,.0),(1.0,.62),(.93,.74),(.55,.92),(.12,1.0)]; L=17; c=bend([(0,-L/2+L*q,2.4+.9*max(0,q-.6)**1.4) for _,q in pr],6); n=len(c); rad=[2.1*(1 if i/n<.6 else max(.10,1-((i/n-.6)/.4)**1.7)) for i in range(n)]
    s.tube(c,rad,'hull#white',36); s.tube([V((0,-L/2-.02,2.4))]*2+[V((0,-L/2+.4,2.4))],[2.02,2.16,2.16],'hull#bare',36); s.tube([(0,-L/2+.05,2.4),(0,-L/2+.06,2.4)],[2.05,.01],'mud',30)
    s.box((-.62,-L/2-.06,.45),(.62,-L/2+.08,2.75),'wood_shutter#blue'); s.box((-1.7,-L/2-.03,1.9),(-.85,-L/2+.1,2.8),'win'); s.box((.85,-L/2-.03,1.9),(1.7,-L/2+.1,2.8),'win')
    for sg in(-1,1):
        s.box((sg*2.09-.03,-L/2+.6,2.05),(sg*2.09+.03,L*.12,2.25),'hull#blue')
        for i in range(15): p=V((sg*2.04,-L/2+1.2+i*.66,2.78)); s.box((p.x-.05,p.y-.13,p.z-.2),(p.x+.05,p.y+.13,p.z+.2),'win')
        s.face([(sg*.3,L*.36,3.5),(sg*4.2,L*.45,3.9),(sg*4.2,L*.51,3.9),(sg*.3,L*.49,3.5)][::sg],'hull#white')
    for x in(-.1,.1): q=[(x,L*.26,4.3),(x,L*.46,8.8),(x,L*.54,8.8),(x,L*.50,3.4)]; s.face(q if x>0 else q[::-1],'hull#red')
    s.face([(-.1,L*.26,4.3),(.1,L*.26,4.3),(.1,L*.46,8.8),(-.1,L*.46,8.8)],'hull#red'); s.box((-2.4,-L/2-2.2,.05),(2.4,-L/2,.45),'wood_shutter#crate')
PL=proto(plane,'plane')
def box_(s,col,open_=True):
    L,w,h=6.1,2.44,2.6; n=44
    for sg in(-1,1): s.grid(lambda u,v:(sg*(w/2-.045+.045*max(-1,min(1,2.4*math.sin(u*n*6.283/2)))),(-L/2+L*u)*(sg),h*v),n*6,1,'hull#'+col,smooth=False)
    s.box((-w/2,-L/2,h-.06),(w/2,L/2,h),'hull#'+col); s.box((-w/2,-L/2,0),(w/2,L/2,.1),'hull#'+col); s.box((-w/2,L/2-.05,0),(w/2,L/2,h),'hull#'+col); s.box((-w/2,-L/2,0),(w/2,-L/2+.06,h),'hull#'+col)
    for x in(-w/2,w/2-.14): s.box((x,-L/2-.05,0),(x+.14,-L/2+.02,h),'hull#bare')
    s.box((-.95,-L/2-.03,.9),(-.05,-L/2+.02,1.95),'win'); s.box((.15,-L/2-.03,.1),(.98,-L/2+.02,2.15),'wood_shutter#dark')
BX=[proto(lambda s:box_(s,c),f'box{c}') for c in('red','blue','yellow','green','white')]
def hut(s,r):
    lathe(s,[(r*1.12,0),(r*1.02,.8),(r,2.4),(r*.86,3.2),(r*.55,3.95),(r*.12,4.3),(.02,4.32)],'mud',40)
    for i in range(12): a=i*.5236; p=V((math.cos(a)*r*.86,math.sin(a)*r*.86,3.05)); s.tube([p,p+V((math.cos(a)*.8,math.sin(a)*.8,.04))],.07,'wood_shutter#dark',6)
    s.box((-.55,-r*1.13,0),(.55,-r*.8,2.1),'dark'); s.box((-.75,-r*1.15,2.05),(.75,-r*.8,2.25),'wood_shutter#dark'); s.box((1.0,-r*.92,1.2),(1.5,-r*.6,1.8),'win')
HT=[proto(lambda s:hut(s,r),f'hut{r}') for r in(2.4,3.1)]
def mill(s,h):
    s.tube([(0,0,0),(0,0,h)],[.20,.10],'hull#bare',10); s.tube([(0,.5,h),(0,-.5,h)],.22,'hull#red',14)
    for i in range(5): a=i*1.2566+.3; d=V((math.cos(a),0,math.sin(a))); q=V((-d.z,0,d.x)); p=V((0,-.55,h)); f=[p+d*.2-q*.10,p+d*.2+q*.22,p+d*3.1+q*.16+V((0,.18,0)),p+d*3.2-q*.05]; s.face(f,'hull#white'); s.face(f[::-1],'hull#white')
MI=[proto(lambda s:mill(s,h),f'mill{h}') for h in(9,13)]
def palm(s,h,seed):
    r=random.Random(seed); c=bend([(0,0,0),(.25,.1,h*.35),(.35,.2,h*.7),(.9,.25,h)],7); s.tube(c,[.20-.09*i/len(c)+(.025 if i%2 else 0) for i in range(len(c))],'island_tree_02',10); top=c[-1]
    for i in range(20):
        a=i*2.39996+r.uniform(-.2,.2); up=r.uniform(-.1,1.); L=r.uniform(2.3,3.1); d=V((math.cos(a),math.sin(a),0)); f=lambda q:top+d*L*q*(1-.12*up)+V((0,0,L*(.75*up*q-1.02*q*q))); s.tube([f(j/8) for j in range(9)],[.035-.003*j for j in range(9)],'palm',5); side=V((-d.y,d.x,0))
        for j in range(3,34):
            q=j/34; p=f(q); l=.62*math.sin(min(1,q*1.25+.12)*math.pi)**.6+.10; tn=(f(min(1,q+.03))-p).normalized()
            for sg in(-1,1): e=p+(side*sg*.80+tn*.62+V((0,0,-.38))).normalized()*l; w=tn*.035; s.face([p-w,p+w,e],'palm'); s.face([p+w,p-w,e],'palm')
PA=[proto(lambda s:palm(s,h,i),f'palm{i}') for i,h in enumerate((5.6,7.4,4.2))]
s=Set(); gz=lambda x,y:.18*noise.noise(V((x*.16,y*.16,1)))+(max(0,abs(x)-16)*.10)*(1+noise.noise(V((x*.03,y*.03,4))))*1.3+max(0,y-60)*.05*(1+noise.noise(V((x*.02,y*.02,7)))); s.grid(lambda u,v:(-130+260*u,-24+300*v,gz(-130+260*u,-24+300*v)),220,220,'sand')
G=lambda x,y,z=0:(x,y,gz(x,y)+z)
put(SH[0],G(-12.5,19,-.6),24,1.12,tilt=0); put(SH[1],G(15.5,38,-.5),-38,1.2); put(SH[0],G(-24,64,-1),62,1.5); put(PL,G(9.6,12.5,-.35),-40,1.)
for x,y,z,i,t in((-7.6,-2.2,0,1,78),(-7.7,-2.0,2.6,2,68),(-8.2,4.6,0,0,88),(7.4,25,0,3,-80),(7.8,24.6,2.6,0,-66),(7.2,27.8,0,4,-84),(-6.8,33,0,2,80),(-7.0,33.5,2.6,3,96),(-7.2,33,5.2,0,74),(5.5,46,0,1,-40)): put(BX[i],G(x,y,z),t)
for x,y,i,t in((8.2,3.2,0,-70),(11.8,5.8,1,-60),(-5.8,40,1,60),(3.8,56,0,0),(18,22,1,-40),(-15,46,1,50)): put(HT[i],G(x,y,-.1),t)
for x,y,i,k in((-10.4,-1.4,0,.75),(11.4,20,1,1.),(-9,39,1,1.1),(1,70,1,1.4),(24,60,1,1.5),(-30,52,1,1.4),(13,64,0,1.2)): put(MI[i],G(x,y),R.uniform(-30,30),k)
def sail(a,b,c,d,mat,sag=.9):
    a,b,c,d=map(V,(a,b,c,d)); f=lambda u,v:(a*(1-u)*(1-v)+b*u*(1-v)+c*u*v+d*(1-u)*v)-V((0,0,sag*16*u*(1-u)*v*(1-v)*.55))+V((0,0,.05*math.sin(u*17+v*9))); e=lambda u,v:f(.5+(u-.5)*(1-.16*math.sin(v*math.pi)),.5+(v-.5)*(1-.16*math.sin(u*math.pi)))
    s.grid(e,26,26,mat); s.grid(lambda u,v:V(e(1-u,v))-V((0,0,.01)),26,26,mat)
    for p in(a,b,c,d): s.tube([p,V((p.x*1.0,p.y,gz(p.x,p.y)-.2))],.06,'wood_shutter#dark',7)
sail((-5.6,6.0,5.4),(4.6,7.4,4.6),(5.0,12.4,5.6),(-5.2,12.0,4.4),'sail#red'); sail((-4.8,14.6,4.6),(4.4,15.0,5.9),(4.8,20.0,4.7),(-4.6,20.4,6.0),'sail#cream'); sail((-4.6,24,5.8),(4.4,23.4,4.7),(4.2,29,5.9),(-4.6,29,4.8),'sail#teal'); sail((3.2,-3.4,3.0),(7.0,-3.8,3.9),(7.2,.4,3.1),(3.5,.6,3.9),'sail#ochre',.5)
for y in(4.5,13.4,22.2): # lamps between the houses
    a=V((-6,y,5.3)); b=V((6,y+1,5.0)); f=lambda q:a.lerp(b,q)-V((0,0,1.0*4*q*(1-q))); s.tube([f(i/20) for i in range(21)],.015,'iron',4)
    for i in range(2,19,3): q=f(i/20); lathe(s,[(.03,-.36),(.13,-.28),(.14,-.12),(.03,-.04)],'lampion',12,q)
# the oasis: beds in cut drums beside a pool, under palms
s.grid(lambda u,v:(5.2+math.cos(u*6.283)*2.0*v*(1+.2*math.sin(u*19)),-6.6+math.sin(u*6.283)*1.7*v,.22+.0*v),40,3,'water')
for i in range(26): a=i*.2417; pod(s,(5.2+math.cos(a)*2.15,-6.6+math.sin(a)*1.85,.20),(R.uniform(.35,.75),R.uniform(.3,.6),R.uniform(.25,.5)),'mud',.8,14)
for i,(x,y) in enumerate(((3.7,-3.2),(4.9,-3.3),(6.1,-3.2),(3.8,-1.9),(5.0,-1.9),(6.2,-1.8))):
    s.box((x-.5,y-.48,.0),(x+.5,y+.48,.62),'hull#'+('blue','yellow','red','white','green')[i%5]); s.box((x-.44,y-.42,.60),(x+.44,y+.42,.64),'brown_mud_02')
    for a in(-.22,.22):
        for b_ in(-.2,.2): put('lettuce',(x+a,y+b_,.62),R.uniform(0,360),1.15)
for x,y,i,k in((7.6,-6.2,1,.95),(3.3,-5.2,2,.85),(8.2,-1.2,0,1.),(-5.6,8.6,1,1.),(6.2,16.6,1,1.1),(-6.4,26,0,1.2),(5.8,34,1,1.2),(16,14,1,1.2)): put(PA[i],G(x,y),R.uniform(0,360),k)
cr=put('pickup',(-1.35,-3.6,.22),174,1.04,('Plates','Wheel')); bs=M.Translation((-1.35,-3.6,.02))@M.Rotation(math.radians(174),4,'Z')
for me,mx,n in load('pickup'):
    if n.startswith('Wheel'): vs=[mx@v.co for v in me.vertices]; c=(V([min(v[j] for v in vs) for j in range(3)])+V([max(v[j] for v in vs) for j in range(3)]))/2; o=bpy.data.objects.new(n,me); bpy.context.collection.objects.link(o); o.matrix_world=bs@M.Translation((c.x*1.20,c.y*1.04,.44))@M.Diagonal((1.35,1.3,1.3,1))@M.Translation(-c)@mx
s.at=bs
for x in(-.72,.72): s.tube([(x,.2,1.1),(x,.25,2.12),(x*.95,-1.0,2.12),(x,-1.05,1.75)],.035,'iron',8)
for y in(-1.,-.6,-.2,.22): s.tube([(-.72,y,2.12),(.72,y,2.12)],.025,'iron',6)
s.tube([(-.55,-.8,2.33),(-.55,.1,2.33)],.18,'sail#red',14); s.tube([(-.12,-.8,2.30),(-.12,.1,2.30)],.15,'sail#cream',14); s.box((.12,-.85,2.15),(.66,-.1,2.52),'hull#yellow'); s.tube([(.80,.4,1.2),(.92,.4,2.9)],.04,'hull#bare',8)
for x in(-.5,-.17,.17,.5): s.tube([(x,.32,2.2),(x,.40,2.2)],[.11,.12],'chromeish',14)
s.at=M.Identity(4)
for x,y,z in((-.35,1.05,1.12),(.32,1.05,1.12),(-.35,1.5,1.12),(.32,1.5,1.12),(0,1.25,1.4)): put('crate_tomatoes',bs@V((x,y,z)),174+R.uniform(-6,6),1.12)
for x,y in((-4.9,-6.),(-4.4,-5.3),(-4.6,1.8),(3.9,4.4)): put('wine_barrel_01',G(x,y),R.uniform(0,360),1.05)
for x,y,t in((-4.7,.7,10),(4.4,8.6,40),(-3.9,15.,15)): put('crate_tomatoes',G(x,y,.13),t,1.3)
for x,y in((-4.9,-4.6),(4.4,5.2)): put('old_tyre',G(x,y),20,1.)
s.build('Town'); light('SUN',(0,0,50),(1,.66,.38),6.2,.014,to=(40,26,20)); sky('qwantani_noon_puresky_2k',1.0,120)
shoot(OUT+'/desert-street.jpg',(1.0,-12.4,2.6),(.0,8,3.5),56,.25,samples=int(A[4]))
