# A quick look in Blender, only to judge shapes and places. The pictures for the owner come from the game.
TINT.update(bone=(1.0,.97,.90),ash=(.55,.54,.52),cool=(.78,.82,.86),light=(1.7,1.7,1.7),dim=(.62,.62,.64),dull=(.72,.70,.68),slate=(.42,.48,.54),moss=(.40,.46,.40),floor=(1.15,1.05,.95),smoke=(.9,.75,.62),dark=(.55,.48,.42),deck=(1.25,1.22,1.18),dry=(.75,.72,.68),cliff=(1.1,1.1,1.1),rusty=(1.4,1.,.8),check=(.8,.4,.35))
PLAIN.update(rope=(.35,.30,.22,.9,0),cable=(.02,.02,.02,.5,0),canvas=(.42,.41,.38,.95,0),copper=(.72,.38,.22,.28,1),tin=(.6,.6,.6,.3,1),bark=(.10,.075,.055,.95,0),wood_ends=(.45,.32,.2,.8,0),surface=(.05,.03,.02,.3,0),embers=(.05,.04,.04,1,0),note=(.7,.66,.55,.9,0),cloth=(.55,.54,.5,.95,0))
glow('lamp',(1,.62,.3),6); glow('bulb',(1,.65,.32),14)
def hook(m,t,b,st,tint):
    if st=='room': g=node(t,'TexCoord'); w=node(t,'TexWhiteNoise',noise_dimensions='2D'); f=node(t,'VectorMath',operation='FLOOR'); t.links.new(g.outputs['UV'],f.inputs[0]); t.links.new(f.outputs[0],w.inputs[0]); k=math_(t,'MULTIPLY',math_(t,'GREATER_THAN',w.outputs[0],.62),1.6); b.inputs['Base Color'].default_value=(.02,.02,.025,1); b.inputs['Roughness'].default_value=.1; b.inputs['Emission Color'].default_value=(1,.66,.36,1); t.links.new(k,b.inputs['Emission Strength']); return True
    if st=='cloth': c=dict(white=(.68,.67,.64),bone=(.55,.5,.42),grey=(.28,.28,.28),dark=(.07,.07,.08),check=(.42,.16,.12),rust=(.36,.17,.09),blue=(.14,.19,.25))[tint]; b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=.95; return True
    p=f'{CORNER}/Textures/{st}_diff.png'
    if os.path.exists(p) and any(k in st for k in('plant','fern','nettle','weed','leaves')): textured(t,b,f'{CORNER}/Textures/{st}',cut=True); return True
HOOK[0]=hook
FOG.update(colour=(.42,.435,.44),k=.0125,power=1.15,low=(-60.,-8.,2.),near=5.)
for h in TOWN:
    o=HOMEOBJ[(h['home'],h['kind'] or abs(h['at'][0])<34 and abs(h['at'][2])<26)]; q=bpy.data.objects.new('h',o.data); bpy.context.collection.objects.link(q); q.matrix_world=M.Translation(h['at'])@M.Rotation(math.radians(h['turn']),4,'Z')@M.Scale(h['size'],4)
far=M.Translation((0,-GORGE,0))@M.Diagonal((1,-1,1,1))
for o in SETS:
    if o.name.startswith('home') or o.name in('sheave','crank','briki','spoon','log','disc','embers','note','coin','sling','door','flap'): o.hide_render=True
    if o.name in('shell','terrace','washing','bulbs'): q=bpy.data.objects.new('m',o.data); bpy.context.collection.objects.link(q); q.matrix_world=far
for n,at,rx in(('briki',(-.95,.62,.945),0),('embers',(-.55,.62,.98),0),('crank',(-3.3,-2.05,1.1),0),('sheave',(G,-TD-.42,2.2),0),('flap',(0,-.04,2.36),18),('door',(DOOR[1]-.06,.05,0),0),('sling',(G,-TD-.42,.75),0)):
    q=bpy.data.objects.new('d',bpy.data.objects[n].data); bpy.context.collection.objects.link(q); q.matrix_world=M.Translation(at)@M.Rotation(math.radians(rx),4,'X')@(M.Rotation(math.radians(80),4,'Z') if n=='door' else M.Identity(4))
light('AREA',(.25,1.75,1.95),(1,.68,.38),38,.3,(-.3,1.3,0)); light('POINT',(.25,1.75,1.9),(1,.68,.38),30,.1); light('POINT',(-1.88,2.0,.6),(1,.4,.12),14,.1)
for p in BULBS: light('POINT',V(p)-V((0,0,.05)),(1,.66,.34),5,.03,shadow=False)
light('SUN',(0,0,30),(.80,.88,1.),1.1,.5,to=(14,12,-12)); sky('overcast_soil_puresky_2k',.55)
SHOT_=dict(view=((-.45,1.75,1.62),(-.75,-20,.9),62),room=((.9,.42,1.62),(-1.2,3.2,1.05),72),room2=((-1.5,1.0,1.62),(1.9,2.6,1.0),72),deck=((3.9,-2.3,1.65),(-3.0,-.7,1.35),64),gorge=((-1.0,-2.3,1.65),(26,-19,3.5),66),front=((1.2,-9.5,2.2),(0,0,1.0),58),down=((0,-2.6,1.7),(5,-24,-14),70),lift=((-2.0,-.9,1.62),(-4.2,-4.2,1.4),66),counter=((-.5,1.25,1.62),(-.5,.2,.85),66))
e_,a_,f_=SHOT_[DO]; shoot(f'{OUT}/pic-{DO}.jpg',e_,a_,f_,.35,'AgX - Medium High Contrast',samples=int(A[4]),size=(1280,720))
