import sys; exec(open(sys.argv[sys.argv.index('--')+4],encoding='utf-8').read()); OUT=A[2]
fresh(); FOG.update(colour=(.72,.80,.62),k=.0085,power=1.3,near=8.); R=random.Random(9)
def look(m,t,b,st,tint):
    def noisy(scale,lo,hi,detail=8):
        g=node(t,'NewGeometry'); n=node(t,'TexNoise'); n.inputs['Scale'].default_value=scale; n.inputs['Detail'].default_value=detail; t.links.new(g.outputs['Position'],n.inputs[0]); r=node(t,'MapRange'); r.inputs[1].default_value=lo; r.inputs[2].default_value=hi; t.links.new(n.outputs[0],r.inputs[0]); return r.outputs[0],g
    if st=='leaf':
        i=node(t,'VertexColor' if hasattr(bpy.types,'ShaderNodeVertexColor') else 'Attribute'); i.layer_name='tone'; r=node(t,'ValToRGB'); e=r.color_ramp.elements; e[0].color=(.018,.05,.008,1); e[1].color=(.17,.27,.04,1); t.links.new(i.outputs[0],r.inputs[0]); t.links.new(r.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.42; tr=node(t,'BsdfTranslucent'); t.links.new(r.outputs[0],tr.inputs[0]); mx=node(t,'MixShader'); mx.inputs[0].default_value=.38; t.links.new(b.outputs[0],mx.inputs[1]); t.links.new(tr.outputs[0],mx.inputs[2]); return mx.outputs[0]
    if st=='water': b.inputs['Base Color'].default_value=(.015,.03,.022,1); b.inputs['Roughness'].default_value=.04; f,g=noisy(5.,0.,1.); bp=node(t,'Bump'); bp.inputs['Strength'].default_value=.12; t.links.new(f,bp.inputs['Height']); t.links.new(bp.outputs[0],b.inputs['Normal']); return True
    if st in('asphalt_02','concrete_pavement','cobblestone_floor_04') or st in('rough_plaster_broken','yellow_plaster','red_plaster_weathered','worn_mossy_plasterwall','ruin','painted_plaster_wall'):
        floor=st in('asphalt_02','concrete_pavement','cobblestone_floor_04'); a=textured(t,b,CORNER+'/Textures/'+('damaged_plaster' if st=='ruin' else st),tuple(c*(.62 if not floor else .75) for c in TINT.get(tint,(1,1,1))),1.); 
        g2=node(t,'TexImage',image=image(CORNER+'/Textures/leafy_grass_diff.jpg')); tc=node(t,'NewGeometry'); mp=node(t,'Mapping'); mp.inputs['Scale'].default_value=(.45,)*3; t.links.new(tc.outputs['Position'],mp.inputs[0]); t.links.new(mp.outputs[0],g2.inputs[0]); g2.projection='BOX'; g2.projection_blend=.3
        f,g=noisy(.55 if floor else .8,.44 if floor else .50,.53 if floor else .66)
        if not floor: s_=node(t,'SeparateXYZ'); t.links.new(g.outputs['Position'],s_.inputs[0]); mr=node(t,'MapRange'); mr.inputs[1].default_value=0; mr.inputs[2].default_value=9; mr.inputs[3].default_value=1.; mr.inputs[4].default_value=.35; t.links.new(s_.outputs[2],mr.inputs[0]); f=math_(t,'MULTIPLY',f,mr.outputs[0])
        mx=node(t,'Mix',data_type='RGBA'); t.links.new(f,mx.inputs[0]); t.links.new(a.outputs[2],mx.inputs[6]); dk=node(t,'Mix',data_type='RGBA',blend_type='MULTIPLY'); dk.inputs[0].default_value=1; t.links.new(g2.outputs[0],dk.inputs[6]); dk.inputs[7].default_value=(.24,.40,.15,1) if floor else (.40,.52,.22,1); t.links.new(dk.outputs[2],mx.inputs[7]); t.links.new(mx.outputs[2],b.inputs['Base Color']); return True
    if st=='island_tree_02_leaves': textured(t,b,CORNER+'/Textures/'+st,(.75,1.05,.45),1.,cut=True); return True
    if st=='grass_medium_01': textured(t,b,CORNER+'/Textures/'+st,(1.7,2.5,.95),1.,cut=True); return True
    if st=='clay_roof_tiles_02': textured(t,b,CORNER+'/Textures/'+st,(.55,.55,.42),1.); return True
    if st=='body': textured(t,b,CORNER+'/Textures/green_metal_rust',(.70,.72,.50),1.2); return True
HOOK[0]=look
street()
def ruin(s,w,H,f,b): 
    s_shop=('gate','window'); house(s,-w/2,w/2,H,11,'ruin','ruin',None,f,b,s_shop,5,False,{(i,j) for i in range(b) for j in range(1,f) if (i*3+j)%4<2})
RU=[proto(lambda s:ruin(s,16,31,9,5),'ruinA'),proto(lambda s:ruin(s,12,24,7,4),'ruinB')]
for x,y,t,k,l in((-19,8,90,0,0),(-21,30,90,1,-3),(-18,52,90,0,2),(20,14,-90,1,0),(21,34,-90,0,3),(19,62,-90,1,-2)): put(RU[k],(x,y,fall(y)),t,1.,tilt=l)
o=put(RU[0],(-15,88,-6),0,1.); o[0].matrix_world=M.Translation((-13,84,-5))@M.Rotation(math.radians(27),4,'Y')
# leaves: small folded cards, all in one mesh
Vv=[];Ff=[];tone=[]
def leaf(p,n,size,c):
    n=V(n).normalized(); a=n.orthogonal().normalized(); a=M.Rotation(R.uniform(0,6.28),3,n)@a; b_=n.cross(a); k=len(Vv); p=V(p)
    Vv.extend([p-a*size*.5,p+b_*size*.36+n*size*.10,p+a*size*.6,p-b_*size*.36+n*size*.10]); Ff.append((k,k+1,k+2)); Ff.append((k,k+2,k+3)); tone.extend([c]*6)
def ivy(side,y,z,spread,n):
    x=side*6.55; c0=R.uniform(.1,.6)
    for _ in range(n):
        a=R.gauss(0,spread); h=R.random()**.7*z; yy=y+a*(1.1-.55*h/z)+.5*math.sin(h*1.3+y); d=.04+.30*noise.noise(V((yy*1.7,h*1.7,side)))**2+R.random()*.16
        leaf((x-side*d,yy,fall(y)+h),(-side,R.uniform(-.7,.7),R.uniform(-.1,.9)),R.uniform(.09,.19),min(1,max(0,c0+R.uniform(-.3,.4))))
for side in(-1,1):
    for i in range(17): ivy(side,-11+i*4.6+R.uniform(-1.5,1.5),R.uniform(4,10),R.uniform(.7,1.7),R.randrange(2600,5200))
def hang(p,L,n=None):
    p=V(p)
    for i in range(int(L/.028)):
        q=i*.028; w=.05*math.sin(q*5+p.x*9); leaf(p+V((w+R.uniform(-.07,.07),R.uniform(-.07,.07),-q)),(R.uniform(-1,1),-1,R.uniform(0,.8)),R.uniform(.07,.14)*(1-.45*q/L),R.uniform(.25,.95))
for y,z0,z1 in((6,7.3,6.6),(17,6.9,7.4),(30,7.2,6.8)):
    for i in range(48):
        t=R.uniform(.4,19.6); hang((-6.6+13.2*t/20,y+2*t/20,z0+(z1-z0)*t/20-1.1*(1-(t/10-1)**2)),R.choice((.3,.6,.9,1.6,2.4)))
for side in(-1,1):
    for i in range(60): hang((side*(6.6-R.uniform(.1,1.15)),R.uniform(-10,48),R.choice((3.9,7.1,7.5))),R.uniform(.5,2.2))
me=bpy.data.meshes.new('Ivy'); me.from_pydata(Vv,[],Ff); me.materials.append(bpy.data.materials.new('leaf')); ca=me.color_attributes.new('tone','FLOAT_COLOR','CORNER'); ca.data.foreach_set('color',[v for c in tone for v in(c,c,c,1)]); bpy.context.collection.objects.link(bpy.data.objects.new('Ivy',me)); print('leaves',len(Ff)//2)
# trees that broke the road, grass in the cracks
for x,y,k,a in((2.6,12.5,2.3,40),(-3.4,21,2.7,200),(3.4,33,3.0,100),(-2.5,47,3.2,10),(-6.2,3.2,1.5,130),(7.0,20,2.4,20),(-14,18,3.5,70),(14,44,4,170),(2,64,3.6,250)): put('island_tree_02',(x,y,fall(y)-.05),a,k)
G=[p for p in load('grass_medium_01') if any(q in p[2] for q in('large','mid','small'))]
for i in range(5200):
    y=-10+R.random()**1.5*62; x=R.uniform(-6.4,6.4); d=noise.noise(V((x*.55,y*.55,3)))
    if d<.02 and abs(abs(x)-4.3)>.35 and abs(x)<6.0: continue
    if -2.8<x<.9 and y<1.5 and R.random()<.93: continue
    p=R.choice(G); o=bpy.data.objects.new('g',p[0]); bpy.context.collection.objects.link(o); o.matrix_world=M.Translation((x,y,fall(y)+(.13 if abs(x)>4.2 else .05)))@M.Rotation(R.uniform(0,6.28),4,'Z')@M.Diagonal((*(R.uniform(1.6,3.2),)*3,1))@p[1]
s=Set()
def brook(u,v): y=-14+70*v; c=2.75+.75*math.sin(y*.32)+.3*math.sin(y*.9); return (c+(u-.5)*(1.5+.4*math.sin(y*.7)),y,fall(y)+.105)
s.grid(brook,6,140,'water')
for i in range(150):
    y=R.uniform(-9,50); e=R.choice((0,1)); q=V(brook(e,(y+14)/70)); r=R.uniform(.07,.30); sd=R.random()*50
    s.grid(lambda u,v:q+V((math.cos(u*6.283)*math.sin(v*3.1416),math.sin(u*6.283)*math.sin(v*3.1416),.62*math.cos(v*3.1416)))*r*(1+.45*noise.noise(V((math.cos(u*6.283)*math.sin(v*3.14)*1.3+sd,math.sin(u*6.283)*math.sin(v*3.14)*1.3,math.cos(v*3.14)*1.3)))),12,8,'concrete_pavement',(.5,.3))
bridge(s,(-5.6,13.6,4.1),(5.6,14.6,4.0),.8,1.2); bridge(s,(-5.6,31,6.2),(5.6,29,5.4),.9,1.2)
# beds in the old lane: the farm is in the town
for k,(x,y) in enumerate(((-3.3,3.4),(-3.3,6.3),(-3.3,9.2))):
    for a,b in(((-.75,-1.25),(.75,-1.18)),((-.75,1.18),(.75,1.25)),((-.75,-1.25),(-.68,1.25)),((.68,-1.25),(.75,1.25))): s.box((x+a[0],y+a[1],.05),(x+b[0],y+b[1],.42),'wood_shutter#crate',turn=True)
    s.grid(lambda u,v:(x-.7+1.4*u,y-1.2+2.4*v,.36+.03*noise.noise(V((u*7,v*9,k)))),12,16,'brown_mud_02',(.7,1.2))
    for i in range(3):
        for j in range(5): put('lettuce',(x-.45+i*.45,y-.95+j*.47,.37),R.uniform(0,360),R.uniform(1.1,1.5))
s.build('Brook'); put('pickup',(-1.05,-3.4,.05),177,1.,('Plates',))
for i in range(8): put('crate_tomatoes',(-1.4+i%2*.68,-4.05-(i//2%2)*.42,.93+i//4*.27),i*4,1.12)
put('wooden_crate_01',(-4.7,1.7,.12),20,1.3); put('wine_barrel_01',(-5.2,.8,.14)); put('crate_tomatoes',(-4.7,1.7,.85),40,1.2)
light('SUN',(0,0,50),(1,.86,.62),8.5,.012,to=(-34,30,16)); sky('kloofendal_misty_morning_puresky_2k',.75,60)
shoot(OUT+'/wild-street.jpg',(.9,-10.2,2.5),(-.3,12,2.9),56,.55,samples=int(A[4]))
