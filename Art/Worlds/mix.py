import sys; exec(open(sys.argv[sys.argv.index('--')+4],encoding='utf-8').read()); OUT=A[2]
import ast
SHOT=A[5]; SITE=A[6]; HERE=os.path.dirname(A[3]); R=random.Random(33)
def take(file,*names):
    """Borrows single functions and tables from the other worlds without drawing them."""
    for n in ast.parse(open(f'{HERE}/{file}.py',encoding='utf-8').read()).body:
        k=n.name if isinstance(n,ast.FunctionDef) else n.targets[0].id if isinstance(n,ast.Assign) and isinstance(n.targets[0],ast.Name) else None
        if k in names: exec(compile(ast.Module([n],[]),file,'exec'),globals())
fresh(); take('cliff','rockmat','cx','rock','left','far'); take('retro','look','COL','port','wedge'); look_retro=look; take('tale','look','lamp','person','pumpkin','KEEPFOG'); look_tale=look
for k in('white','cream','mustard','orange','teal'): c=COL[k]; g=sum(c)/3; COL['old_'+k]=tuple((x*.62+g*.38)*(.80 if k!='white' else .74) for x in c)
def look(m,t,b,st,tint):
    if st=='paper':
        im=node(t,'TexImage',image=image(f'{SITE}/{tint}.png')); t.links.new(im.outputs[0],b.inputs['Base Color']); t.links.new(im.outputs[1],b.inputs['Alpha']); b.inputs['Roughness'].default_value=.95; t.links.new(im.outputs[0],b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value=PAPER; return True
    if st=='sheet': b.inputs['Base Color'].default_value=(.52,.49,.41,1); b.inputs['Roughness'].default_value=.95; return True
    if st=='amber':
        g=node(t,'NewGeometry'); n=node(t,'TexNoise'); n.inputs['Scale'].default_value=.5; t.links.new(g.outputs['Position'],n.inputs[0]); r=node(t,'MapRange'); r.inputs[1].default_value=.42; r.inputs[2].default_value=.58; r.inputs[3].default_value=.05; r.inputs[4].default_value=LIT; t.links.new(n.outputs[0],r.inputs[0]); b.inputs['Base Color'].default_value=(.06,.03,.012,1); b.inputs['Roughness'].default_value=.06; b.inputs['Emission Color'].default_value=(1,.44,.12,1); t.links.new(r.outputs[0],b.inputs['Emission Strength']); return True
    if st=='brown_mud_02' : textured(t,b,CORNER+'/Textures/'+st,(.72,.62,.58),1.3); return True
    if st=='leafy_grass': textured(t,b,CORNER+'/Textures/'+st,(.42,.62,.26),1.2); return True
    if st=='wet': textured(t,b,CORNER+'/Textures/concrete_pavement',(.40,.40,.39),.5,rough=.55,sat=.2); return True
    for f in(rockmat,look_tale,look_retro):
        r=f(m,t,b,st,tint)
        if r:
            if st=='shell': # forty years of rain under every window
                q=[n for n in t.nodes if n.type=='VALTORGB'][0].color_ramp.elements; q[0].position=.36; q[1].position=.62; q[0].color=(*[x*.22 for x in COL[tint]],1); q[1].color=(*[x*.72 for x in COL[tint]],1)
            return r
HOOK[0]=look; PAPER=.05; LIT=1.7
glow('lamp',(1,.42,.09),5); glow('tube',(.93,.97,.86),5.5); glow('red',(1,.02,.005),.5); glow('call',(1,.62,.32),2.4)
NIGHT=SHOT!='deep'
# a house of 1970 pods, grown crooked, under a witch's hat
def odd(s,i,floors,deep=4.4,struts=True,plain=False):
    r=random.Random(i*17+3); z=0.; tr=['gloss#old_orange','gloss#old_teal','gloss#old_mustard'][i%3]; sh='shell#'+['old_white','old_cream','old_white','old_teal','old_mustard'][i%5]; top=0; w=4.2
    for f in range(floors):
        w=r.uniform(3.5,5.)*(1.12 if f==floors-1 else 1); h=r.uniform(2.7,3.25); ox=r.uniform(-.45,.45); oy=-r.uniform(0,.55) if f else 0; c=V((ox,deep/2+oy,z+h/2)); pod(s,c,(w,deep,h),sh if f%2==0 or plain else 'shell#old_cream',.34,34); fy=c.y-deep/2
        if f==0: q=ox+r.choice((-.9,.9)); s.tube([(q,fy+.35,.95),(q,fy-.28,.95)],[1.08,1.08],tr,30); disc(s,(q,fy-.27,.95),(0,-1,0),.94,'wood_shutter#dark',.02,28); port(s,(q,fy-.27,1.35),(0,-1,0),.26,tr); s.box((q-.8,fy-.9,0),(q+.8,fy,.14),'painted_plaster_wall#stone'); port(s,(ox-(q-ox)*1.15,fy+.02,1.65),(0,-1,0),.55,tr)
        elif r.random()<.55: port(s,(ox,fy+.0,c.z),(0,-1,0),r.uniform(.85,1.02),tr)
        else:
            for sg in(-1,1): port(s,(ox+sg*w*.21,fy+.02,c.z+r.uniform(-.2,.2)),(0,-1,0),r.uniform(.46,.62),tr)
        for sg in(-1,1): port(s,(ox+sg*(w/2+.0),c.y+r.uniform(-.7,.3),c.z),(sg,0,0),.5,tr)
        if f and r.random()<.6: pod(s,(ox,fy-.55,z+.10),(w*.8,1.5,.22),'shell#old_cream',.5,24); n=9; a=[V((ox+w*.38*math.sin(q),fy-.05-1.15*abs(math.cos(q))**.6,z+1.05)) for q in[-1.57+3.14*k/n for k in range(n+1)]]; s.tube(bend(a,3),.035,tr,6); [s.tube([p,p-V((0,0,.92))],.018,'iron',4) for p in a]
        if f<floors-1: ring(s,(ox,deep/2,z+h-.02),(0,0,1),min(w,deep)*.40,.24,tr,34,8)
        z+=h-.10; top=c.x
    rb=max(w,deep)*.60; H=r.uniform(5.2,8.2); lean=r.choice((-1,1))*r.uniform(.8,1.9); cy=deep/2; cen=lambda q:V((top+lean*q**2.2,cy-.4*q*q,z-.35+H*q)); rad=lambda q:rb*(1-q)**.92*(1+.0*q)+.34*max(0,1-q*6)+.02; n=17
    lathe_=[(rad(j/24)-.07,cen(j/24)) for j in range(25)]; s.tube([p for _,p in lathe_],[max(.01,x) for x,_ in lathe_],'clay_roof_tiles_02',22)
    for j in range(n):
        q0=j/n-.012; q1=(j+1)/n; k=max(6,int(6.283*rad(max(0,q0))/.36))
        for a in range(k):
            a0=(a+(j%2)*.5+.04)/k*6.283; a1=(a+(j%2)*.5+.96)/k*6.283; up=r.uniform(.03,.10); u,v=r.random(),r.random()
            if r.random()<.02: continue
            P=lambda an,qq,e:cen(max(0,qq))+V((math.cos(an),math.sin(an),0))*(rad(max(0,qq))+e); s.face([P(a0,q0,up),P(a1,q0,up),P(a1,q1,.0),P(a0,q1,.0)],'clay_roof_tiles_02',[(u,v),(u+.13,v),(u+.13,v+.13),(u,v+.13)]); s.face([P(a0,q0,-.02),P(a1,q0,-.02),P(a1,q0,up),P(a0,q0,up)],'clay_roof_tiles_02',[(u,v)]*4)
    p=cen(1.); s.tube([p-V((0,0,.2)),p+V((0,0,.9))],.03,'iron',5); lathe(s,[(.01,-.16),(.17,0),(.01,.16)],tr,14,p+V((0,0,.75)))
    q=.30; d=cen(q); port(s,d+V((0,-rad(q)-.12,0)),(0,-1,.35),.42,tr); a=.12; c0=cen(a)+V((rad(a)*.7,.5,0)); s.tube(bend([c0,c0+V((.05,0,1.5)),c0+V((-.18,0,2.6)),c0+V((.15,0,3.5))]),.20,'shell#old_cream',12); s.tube([c0+V((.15,0,3.4)),c0+V((.17,0,3.75))],[.27,.30],tr,14)
    if struts:
        for x in(-1.4,1.4): s.tube(bend([(x,-.1,.25),(x*.95,.8,-1.0),(x*.8,2.9,-2.6),(x*.7,5.4,-3.6)]),.24,'shell#old_cream',10)
        pod(s,(0,1.6,-.05),(5.6,6.4,.34),'shell#old_cream',.4,26)
    T_=z+H
    for k,v in enumerate(s.v): e=v.z/T_; s.v[k]=V((v.x+math.sin(e*4+i)*.35*max(0,e),v.y,v.z)) if v.z>0 else v
HO=[proto(lambda s:odd(s,i,f),f'odd{i}') for i,f in enumerate((2,3,1,4,2,3,1,2))]
GR=[proto(lambda s:odd(s,i+20,f,struts=False),f'oddg{i}') for i,f in enumerate((3,2,3,2))]
# seven cardboard people, the same seven everywhere
def card(s,i):
    h=1.92; w=h*240/520; q=[(-w/2,0,-.07),(w/2,0,-.07),(w/2,0,h-.07),(-w/2,0,h-.07)]; uv=[(0,0),(1,0),(1,1),(0,1)]; s.face(q,f'paper#p{i}f',uv); q=[(x,.022,z) for x,y,z in q][::-1]; s.face(q,f'paper#p{i}b',[(0,1),(1,1),(1,0),(0,0)]); s.box((-.03,.02,0),(.03,.06,1.0),'wood_shutter#crate'); s.box((-.03,.04,.0),(.03,.62,.05),'wood_shutter#crate')
CD=[proto(lambda s:card(s,i),f'card{i}') for i in range(7)]
def face(at,eye): d=V(eye)-V(at); return math.degrees(math.atan2(d.y,d.x))+90
def stare(i,at,eye,off=0.,k=1.,lean=0): put(CD[i%7],at,face(at,eye)+off,k,tilt=lean)
# the telephone: a 1970 shell on a stalk, the receiver left hanging
def phone(s,off=True):
    s.tube(bend([(0,.25,0),(0,.25,.7),(0,.22,1.3)]),[.10]*13,'gloss#old_orange',14); lathe(s,[(.34,0),(.30,.05),(.10,.10)],'gloss#old_orange',24,(0,.25,0)); c=V((0,.12,1.68)); n=30
    def sh(u,v,r): a=-2.2+4.4*u; e=(v-.5)*2.5; return c+V((math.sin(a)*math.cos(e)*r,math.cos(a)*math.cos(e)*r*.92,math.sin(e)*r*1.02))
    s.grid(lambda u,v:sh(1-u,v,.60),n,18,'gloss#old_orange'); s.grid(lambda u,v:sh(u,v,.555),n,18,'shell#old_cream'); s.tube([sh(i/20,1,.578) for i in range(21)]+[sh(1,1-i/20,.578) for i in range(21)]+[sh(1-i/20,0,.578) for i in range(21)]+[sh(0,i/20,.578) for i in range(21)],.03,'gloss#old_orange',8)
    s.box((-.17,.32,1.42),(.17,.58,1.92),'gloss#black'); ring(s,(0,.31,1.62),(0,-1,0),.085,.018,'chrome',20,6); s.box((-.12,.27,1.84),(.12,.33,1.88),'chrome'); disc(s,(0,.40,2.13),(0,-.6,-1),.16,'call',0,20)
    h=V((-.02,-.32,.62)) if off else V((0,.24,1.9)); a=V((-.14,.32,1.48)); L=[a.lerp(h+V((0,0,.14)),i/150)+V((0,0,-.10*math.sin(i/150*3.14)))+V((math.cos(i*.75),math.sin(i*.75),0))*.022 for i in range(151)]; s.tube(L,.0065,'gloss#black',5)
    s.tube(bend([h+V((0,0,.13)),h+V((.045,0,.05)),h+V((.045,0,-.10)),h+V((0,0,-.18))]),.024,'gloss#black',9)
    for z in(.13,-.18): s.tube([h+V((.01,0,z)),h+V((-.05,0,z*1.02))],[.046,.05],'gloss#black',14); disc(s,h+V((-.051,0,z*1.02)),(-1,0,0),.05,'gloss#black',.01,14)
PH=proto(phone,'phone')
def door(s,ajar=52): # stands on its own, and somebody left the light on
    f='wood_shutter#dark'; s.box((-.62,-.09,0),(-.48,.09,2.3),f); s.box((.48,-.09,0),(.62,.09,2.3),f); s.box((-.62,-.09,2.18),(.62,.09,2.34),f); s.face([(-.48,.06,.02),(.48,.06,.02),(.48,.06,2.18),(-.48,.06,2.18)],'call'); k=s.at; s.at=k@M.Translation((-.48,-.06,0))@M.Rotation(math.radians(-ajar),4,'Z'); s.box((0,-.05,.02),(.94,0,2.16),'wood_shutter#blue'); s.tube([(.84,-.05,1.05),(.84,-.12,1.05)],[.035,.04],'chrome',10); s.at=k
DR=proto(door,'door')
def poster(s,w,h,img):
    n=8; f=lambda u,v,o:(w*(u-.5)+.0,-.015-.06*max(0,u-.8)*max(0,v-.6)*30-.01*math.sin(u*9+v*5)-o,h*v); s.grid(lambda u,v:f(u,v,0),n,n,'sheet'); s.grid(lambda u,v:f(.06+.88*u,.05+.9*v,.006),n,n,'paper#'+img)
PO=proto(lambda s:poster(s,1.35,2.0,'player'),'poster')
def folk(h,seed,hat,arm,at,turn): put(proto(lambda s:person(s,h,seed,hat,arm),f'p{seed}{arm}'),at,turn)
PK=proto(lambda s:pumpkin(s,1.),'pumpkin')
def tall(s): # the 1970 wedge on farm wheels
    wedge(s); s.box((-.78,-2.2,.26),(.78,2.2,.44),'iron'); s.v[:]=[V((v.x,v.y,v.z+.32)) for v in s.v]
    for x in(-1.,1.):
        for y in(-1.45,1.45): ring(s,(x*1.02,y,.58),(x,0,0),.42,.165,'iron',36,14); disc(s,(x*1.10,y,.58),(x,0,0),.34,'gloss#old_cream',.02,30); disc(s,(x*.94,y,.58),(-x,0,0),.40,'iron',.02,30)
WE=proto(tall,'wedge')
LP=[proto(lambda s:lamp(s,h,b),f'lamp{i}') for i,(h,b) in enumerate(((4.3,1.),(3.7,-.9)))]
def lampat(x,y,k,z=0,p=260,turn=0): put(LP[k],(x,y,z),turn); h,b=((4.3,1.),(3.7,-.9))[k]; q=M.Rotation(math.radians(turn),4,'Z')@V((b*.93,0,0)); light('POINT',(x+q.x,y+q.y,z+h*.8-.75),(1,.48,.15),p,.12)
def cabin(s): pod(s,(0,0,-2.1),(2.7,3.6,2.5),'gloss#old_orange',.36,40); pod(s,(0,0,-1.75),(2.78,3.2,.95),'amber',.3,34); s.tube(bend([(0,0,-.9),(0,.2,-.4),(0,0,.1)]),.08,'iron',8); pod(s,(0,0,.1),(.4,1.1,.3),'iron',.6,12)
CN=proto(cabin,'cabin')
def moon(at,rad):
    m=bpy.data.materials.new('moon'); m.use_nodes=True; t=m.node_tree; t.nodes.clear(); KEEP.add('moon'); tc=node(t,'TexCoord'); n=node(t,'TexNoise'); n.inputs['Scale'].default_value=1.7/rad*1.; n.inputs['Detail'].default_value=10; t.links.new(tc.outputs['Object'],n.inputs[0]); r=node(t,'ValToRGB'); r.color_ramp.elements[0].position=.40; r.color_ramp.elements[0].color=(.52,.47,.36,1); r.color_ramp.elements[1].position=.60; r.color_ramp.elements[1].color=(1,.90,.68,1); t.links.new(n.outputs[0],r.inputs[0]); e=node(t,'Emission'); e.inputs[1].default_value=1.25; t.links.new(r.outputs[0],e.inputs[0]); o=node(t,'OutputMaterial'); t.links.new(e.outputs[0],o.inputs[0])
    C=V(at); d=(V(EYE)-C).normalized(); a=d.orthogonal().normalized(); b=d.cross(a); mo=bpy.data.meshes.new('Moon'); mo.from_pydata([(a*math.cos(6.28319*i/96)+b*math.sin(6.28319*i/96))*rad for i in range(96)],[],[tuple(range(96))]); mo.materials.append(m); ob=bpy.data.objects.new('Moon',mo); ob.location=C; ob.visible_shadow=False; bpy.context.collection.objects.link(ob)
def tubelamp(s): s.box((-1.1,-.14,0),(1.1,.14,.09),'gloss#old_white'); s.tube([(-1.02,0,-.04),(1.02,0,-.04)],.045,'tube',8); [s.tube([(x,0,.05),(x,0,30)],.012,'iron',4) for x in(-.9,.9)]
TL=proto(tubelamp,'tubelamp')
def hero(at,turn,h=2.2): folk(h,1,True,1,at,turn); q=M.Rotation(math.radians(turn),4,'Z'); light('POINT',V(at)+q@V((.35,-.72,.9)),(1,.48,.15),36,.08)
s=Set()
exec(compile(open(f'{HERE}/mix_{SHOT}.py',encoding='utf-8').read(),SHOT,'exec'))
