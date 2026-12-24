import sys; exec(open(sys.argv[sys.argv.index('--')+4],encoding='utf-8').read()); OUT=A[2]
fresh(); FOG.update(colour=(.86,.60,.40),k=.0028,power=1.25,near=14.,low=(-75.,5.,2.4)); R=random.Random(4)
def rockmat(m,t,b,st,tint):
    if st!='cliff': return None
    g=node(t,'NewGeometry'); tc=node(t,'TexCoord'); mp=node(t,'Mapping'); mp.inputs['Scale'].default_value=(.16,)*3; t.links.new(tc.outputs['Object'],mp.inputs[0])
    out=[]
    for f in('_diff','_normal'):
        im=node(t,'TexImage',image=image(CORNER+'/Textures/rustic_stone_wall_02'+f+'.jpg',f!='_diff'),projection='BOX'); im.projection_blend=.35; t.links.new(mp.outputs[0],im.inputs[0]); out.append(im)
    n=node(t,'TexNoise'); n.inputs['Scale'].default_value=.05; n.inputs['Detail'].default_value=9; t.links.new(tc.outputs['Object'],n.inputs['Vector']); r=node(t,'ValToRGB'); r.color_ramp.elements[0].color=(.42,.34,.27,1); r.color_ramp.elements[0].position=.35; r.color_ramp.elements[1].color=(1.0,.86,.68,1); r.color_ramp.elements[1].position=.65; t.links.new(n.outputs[0],r.inputs[0])
    mix=node(t,'Mix',data_type='RGBA',blend_type='MULTIPLY'); mix.inputs[0].default_value=1; t.links.new(out[0].outputs[0],mix.inputs[6]); t.links.new(r.outputs[0],mix.inputs[7])
    up=node(t,'SeparateXYZ'); t.links.new(g.outputs['Normal'],up.inputs[0]); mr=node(t,'MapRange'); mr.inputs[1].default_value=.45; mr.inputs[2].default_value=.8; t.links.new(up.outputs[2],mr.inputs[0]); green=node(t,'Mix',data_type='RGBA'); t.links.new(mr.outputs[0],green.inputs[0]); t.links.new(mix.outputs[2],green.inputs[6]); green.inputs[7].default_value=(.085,.115,.03,1); t.links.new(green.outputs[2],b.inputs['Base Color'])
    b.inputs['Roughness'].default_value=.9; nn=node(t,'TexNoise'); nn.inputs['Scale'].default_value=1.2; nn.inputs['Detail'].default_value=8; t.links.new(tc.outputs['Object'],nn.inputs['Vector']); bp=node(t,'Bump'); bp.inputs['Strength'].default_value=.6; bp.inputs['Distance'].default_value=.4; t.links.new(nn.outputs[0],bp.inputs['Height']); t.links.new(bp.outputs[0],b.inputs['Normal']); return True
HOOK[0]=rockmat
cx=lambda y: 5.5*math.sin((y+4)/24)+ (0.0022*(y-30)**2 if y>30 else 0)
def rock(y,z,seed,big=1.):
    f=noise.fractal(V((y*.035,z*.05,seed)),1.,2.,5)*7*big; strata=.9*math.sin(z*.55+noise.noise(V((y*.05,z*.02,seed)))*5); return f+strata+1.5*noise.noise(V((y*.22,z*.25,seed+3)))
s=Set()
def left(u,v):
    y=-30+190*u; z=-90+210*v; 
    if z<-1.2: return (cx(y)+5.2+rock(y,z,2.)*.55+(-z)*.05,y,z)
    if z<-.1: return (cx(y)+4.4,y,z)
    if z<.9: return (cx(y)-5.6,y,-.12)
    t=z-.9; return (cx(y)-5.6-t*.30-max(0,rock(y,z,1.)*.7*min(1,t/8)+1.5*min(1,t/8)),y,z)
s.grid(left,190,210,'cliff'); far=lambda u,v:(64+rock(-60+320*u,-90+230*v,9.,1.6)+abs(v-.4)*20-18*max(0,u-.55),-60+320*u,-90+230*v); s.grid(lambda u,v:far(1-u,v),200,140,'cliff')
s.grid(lambda u,v:(cx(-30+190*v)-5.6+9.4*u,-30+190*v,.02*noise.noise(V((u*9,v*200,0)))),10,190,'cobblestone_floor_04',(4.7,95))
for i in range(190):
    y=-30+i; g=i%14
    if g>11: continue
    x=cx(y+.5)+3.9; s.at=M.Translation((x,y+.5,0))@M.Rotation(-math.atan(cx(y+1)-cx(y)),4,'Z'); s.box((-.24,-.52,-.4),(.24,.52,.78+.03*math.sin(i*7)),'rustic_stone_wall_02'); s.box((-.3,-.53,.78),(.3,.53,.9),'painted_plaster_wall#stone')
s.at=M.Identity(4); s.build('Rock')
H=homes(); wood='wood_shutter#dark'
def deck(s_,w,d,drop):
    s_.box((-w/2-.6,-1.7,-.22),(w/2+.6,d,0),wood,turn=True); n=max(2,int(w/2.2))
    for i in range(n+1):
        x=-w/2+w*i/n; s_.tube([(x,-1.5,-.2),(x*.9,d-.6,-drop)],.11,wood,7); s_.box((x-.05,-1.65,0),(x+.05,-1.57,1),wood)
    for z in(.5,.98): s_.box((-w/2-.6,-1.66,z),(w/2+.6,-1.6,z+.05),wood,turn=True)
DK=[proto(lambda s_:deck(s_,w,5,dr),f'deck{i}') for i,(w,dr) in enumerate(((6,3.6),(8,5)))]
def perch(x,y,z,turn,i,k):
    put(H[i],(x,y,z),turn,k); put(DK[1 if i in(2,5,4) else 0],(x,y,z),turn,k)
# our side: stacked above the road and a few roofs below it
for lv in range(9):
    z=0.0 if lv==0 else 4+lv*6.6; y=(4.5 if lv==0 else -9)+R.uniform(0,4)
    while y<118:
        i=R.randrange(8); w=(6,5,7.5,4.4,6.5,8,5.4,5)[i]
        yy=y+w/2; x=cx(yy)-5.3-(z*.30 if lv else 0)-(0 if lv==0 else R.uniform(-.8,1.6)); turn=90-math.degrees(math.atan(cx(yy+1)-cx(yy)))+R.uniform(-5,5)
        if lv==0: put(H[i],(x,yy,0),turn,1.)
        else: perch(x+2.2,yy,z+R.uniform(-1.4,1.4),turn,i,R.uniform(.9,1.08))
        y+=w+R.choice((.3,.5,3,5.5))
for n in range(16):
    y=6+n*7+R.uniform(-1,1); perch(cx(y)+7.4+R.uniform(0,2.5),y,-6.2-R.choice((0,3,8,13)),90+R.uniform(-8,8),R.choice((0,3,6,7)),1.)
# the far wall of the gorge
for lv in range(13):
    z=-62+lv*9.5; y=-40+R.uniform(0,9)
    while y<235:
        if R.random()<.80:
            u=(y+60)/320; x=far(u,(z+90)/230)[0]; perch(x-2.8,y,z+R.uniform(-2.5,2.5),-90+R.uniform(-14,14),R.randrange(8),R.uniform(1.,1.25))
        y+=R.uniform(7.5,15)
# bridges, cables, cranes
t=Set()
bridge(t,(cx(38)-6,38,13),(66,60,15),5); bridge(t,(cx(74)-9,74,30),(66,92,30),6); bridge(t,(cx(20)+5,20,-9),(62,34,-16),6)
def cable(a,b,sag): a=V(a);b=V(b); t.tube([a+(b-a)*(i/40)-V((0,0,sag*4*(i/40)*(1-i/40))) for i in range(41)],.045,'iron',5); return lambda q:a+(b-a)*q-V((0,0,sag*4*q*(1-q)))
def cab(s_):
    s_.box((-1.2,-.9,-3.2),(1.2,.9,-2.2),'body'); s_.box((-1.25,-.95,-1.05),(1.25,.95,-.85),'body')
    for x in(-1.17,-.4,.36,1.1):
        for y in(-.88,.82): s_.box((x,y,-2.2),(x+.07,y+.06,-1.05),'frame#white')
    s_.box((-1.12,-.84,-2.2),(1.12,.84,-1.05),'lit'); s_.box((-1.3,-1,-3.3),(1.3,1,-3.2),'iron'); s_.tube([(0,0,-.85),(0,.12,-.4),(0,0,.05)],.06,'iron',6); s_.box((-.4,-.08,-.05),(.4,.08,.14),'iron')
glow('lit',(1,.62,.28),2.2); CB=proto(cab,'cabin')
for a,b,sg,qs in(((cx(26)-6,26,23),(70,70,34),3,(.14,.62)),((cx(28)-6,28.8,23),(70,73,34),3,(.36,)),((cx(60)-9,60,44),(70,140,50),5,(.45,))):
    f=cable(a,b,sg)
    for q in qs: d=V(b)-V(a); put(CB,f(q),math.degrees(math.atan2(d.y,d.x)),1.25)
def crane(x,y,z,turn,L):
    keep=t.at; t.at=M.Translation((x,y,z))@M.Rotation(math.radians(turn),4,'Z'); t.box((-.16,-.16,0),(.16,.16,4.2),wood); t.tube([(0,0,1.8),(L,0,4.3)],.12,wood,7); t.tube([(0,0,4.2),(L,0,4.3)],.03,'iron',5); t.tube([(-1.4,0,.1),(0,0,4.1)],.08,wood,6); t.tube([(L,0,4.3),(L,0,-2.6)],.02,'rough_linen#sand',4); p=t.at@V((L,0,-2.8)); t.at=keep; put('crate_tomatoes',p,20,2.2)
crane(cx(15)+4.0,15,.7,8,4.2); crane(cx(46)-5,46,17,-5,5)
for y in range(-6,70,3): # lanterns on a line above the parapet
    a=V((cx(y)+3.9,y,3.1)); b=V((cx(y+3)+3.9,y+3,3.1)); t.tube([a+(b-a)*(i/8)-V((0,0,.35*4*(i/8)*(1-i/8))) for i in range(9)],.012,'iron',4)
    t.box((a.x-.032,y-.032,.0),(a.x+.032,y+.032,3.15),wood); m=(a+b)/2-V((0,0,.52)); t.tube([m-V((0,0,.12)),m-V((0,0,.06)),m+V((0,0,.08)),m+V((0,0,.14))],[.05,.10,.10,.04],'lantern',16)
    if y<40: light('POINT',m,(1,.55,.22),26,.12,shadow=y<12)
glow('lantern',(1,.42,.12),5)
for n in range(15): # washing across the alleys
    y=8+n*5; x=cx(y)-5.5-R.uniform(0,2); z=5.2+R.uniform(0,9)
    for i in range(6):
        a=x+1+i*.75; c=('rough_linen#sand','rough_linen#rust','denim_fabric#shirt','rough_linen#white')[R.randrange(4)]; h=R.uniform(.5,1.); 
        for flip in(0,1): t.grid(lambda u,v:(a+(.55*u if not flip else .55*(1-u)),y+.06*math.sin(u*6+v*3+i),z-.25-h*v),4,5,c)
    t.tube([(x,y,z),(x+5.4,y,z-.1)],.012,'iron',4)
for i in range(3): t.grid(lambda u,v:(58-14*0+ -2.5+math.sin(v*3)*.8,118+i*9+3.6*u,46-i*9-(100-i*8)*v+0),6,60,'fall',(1,8))
t.build('Rigging')
def water(m,tr,b,st,tint):
    if st=='fall':
        tc=node(tr,'TexCoord'); mp=node(tr,'Mapping'); mp.inputs['Scale'].default_value=(9,.35,1); tr.links.new(tc.outputs['UV'],mp.inputs[0]); n=node(tr,'TexNoise'); n.inputs['Scale'].default_value=2.2; n.inputs['Detail'].default_value=6; tr.links.new(mp.outputs[0],n.inputs[0]); r=node(tr,'MapRange'); r.inputs[1].default_value=.38; r.inputs[2].default_value=.6; tr.links.new(n.outputs[0],r.inputs[0]); tr.links.new(r.outputs[0],b.inputs['Alpha']); b.inputs['Base Color'].default_value=(.9,.93,.96,1); return True
    if st=='sea':
        b.inputs['Base Color'].default_value=(.02,.07,.085,1); b.inputs['Roughness'].default_value=.12; n=node(tr,'TexNoise'); n.inputs['Scale'].default_value=.6; n.inputs['Detail'].default_value=6; tc=node(tr,'TexCoord'); tr.links.new(tc.outputs['Object'],n.inputs[0]); bp=node(tr,'Bump'); bp.inputs['Strength'].default_value=.5; tr.links.new(n.outputs[0],bp.inputs['Height']); tr.links.new(bp.outputs[0],b.inputs['Normal']); return True
    if st=='glass': b.inputs['Base Color'].default_value=(.05,.04,.03,1); b.inputs['Roughness'].default_value=.1; oi=node(tr,'ObjectInfo'); b.inputs['Emission Color'].default_value=(1,.5,.18,1); tr.links.new(math_(tr,'MULTIPLY',math_(tr,'GREATER_THAN',oi.outputs['Random'],.35),2.6),b.inputs['Emission Strength']); return True
    return rockmat(m,tr,b,st,tint)
HOOK[0]=water
w=Set(); w.face([(-300,-200,-72),(500,-200,-72),(500,900,-72),(-300,900,-72)],'sea'); w.build('Sea')
car=put('pickup',(cx(-1)-.6,-1.5,.03),180-math.degrees(math.atan(cx(-3)-cx(-4)))*.6,1.,('Plates',)); 
for i in range(8): put('crate_tomatoes',(cx(-1)-.95+i%2*.68,-2.1-(i//2%2)*.42,.93+i//4*.27),i*4,1.12)
for y,x in((5.2,-4.9),(9.5,-4.7),(16.8,-4.8),(24,-4.8)): put('potted_plant_02',(cx(y)+x,y,0),y*50,1.5)
put('wine_barrel_01',(cx(7)-4.8,7,0)); put('wine_barrel_01',(cx(13)+3.1,13,0)); put('wooden_crate_01',(cx(12)+3.1,12,0),14)
for y,z,k in((12,10.5,.9),(31,16,1.2),(52,24,1.3),(68,9,1.2),(40,3,1.1)): put('island_tree_02',(cx(y)-7-z*.25,y,z),y*37,k)
light('SUN',(0,0,50),(1,.62,.34),5.5,.02,to=(30,62,8)); sky('belfast_sunset_puresky_2k',.85,150)
shoot(OUT+'/cliff-street.jpg',(cx(-9)+.9,-10.2,2.7),(cx(20)+3.2,24,5.2),58,.35,samples=int(A[4]) if len(A)>4 else 40)
