EYE=(.5,-10.4,1.95); AIM=(.0,12,4.7); FOG.update(colour=(.235,.24,.228),k=.026,power=1.25,near=6.); LIT=.55; PAPER=.10
for k in [k for k in COL if k.startswith('old_')]: g=sum(COL[k])/3; COL[k]=(g*1.02,g,g*.95)
_l=look
def look(m,t,b,st,tint):
    r=_l(m,t,b,st,tint)
    if st in('clay_roof_tiles_02','cobblestone_floor_04','cliff'):
        for n in t.nodes:
            if n.type=='HUE_SAT': n.inputs['Saturation'].default_value=0
            if n.type=='MIX' and n.blend_type=='MULTIPLY' and st!='cliff': g=n.inputs[7].default_value; v=sum(g[:3])/3; n.inputs[7].default_value=(v,v,v*.97,1)
    if st=='amber': b.inputs['Emission Color'].default_value=(.93,.90,.74,1)
    return r
HOOK[0]=look
s.grid(lambda u,v:(-14+28*u,-16+110*v,.03*noise.noise(V((u*12,v*40,0)))),12,60,'wet',(9,36))
W=[]
# the same street again: on the walls, and upside down for a sky
for side in(-1,1):
    for lv in range(4):
        for i in range(11): W.append(((side*(7.4+lv*.35),-9+i*6.6,.0+lv*9.6),90 if side<0 else -90,lv,i))
for (x,y,z),t,lv,i in W:
    g=GR[(i+lv*2)%4]; o=put(g,(x,y,z),t,R.uniform(.96,1.06))
    if lv in(1,3): o[0].matrix_world=M.Translation((x,y,z+9.3))@M.Rotation(math.radians(t),4,'Z')@M.Rotation(math.pi,4,'Y')
for i in range(13):
    for x in(-3.6,3.4): o=put(GR[(i+(x>0))%4],(0,0,0),0); o[0].matrix_world=M.Translation((x+R.uniform(-.5,.5),4+i*6.6,27+R.uniform(-1,1.5)))@M.Rotation(math.radians(R.uniform(-30,30)),4,'Z')@M.Rotation(math.pi,4,'X')
# stairs that arrive where they left
def stair(x,y,z,n,turn,w=1.5):
    k=s.at; s.at=M.Translation((x,y,z))@M.Rotation(math.radians(turn),4,'Z')
    for i in range(n): s.box((-w/2,i*.30,i*.19-.16),(w/2,i*.30+.33,i*.19),'shell#old_cream')
    for sg in(-1,1): s.tube([(sg*w/2,0,.95),(sg*w/2,n*.30,n*.19+.95)],.03,'iron',6); [s.tube([(sg*w/2,i*.30,i*.19),(sg*w/2,i*.30,i*.19+.95)],.014,'iron',4) for i in range(0,n,3)]
    e=s.at@V((0,n*.30,n*.19)); s.at=k; return e
e=stair(-4.4,4.5,0,30,-24); s.box((e.x-1.,e.y-.2,e.z-.2),(e.x+1.6,e.y+2.0,e.z),'shell#old_cream'); put(DR,(e.x+.3,e.y+1.7,e.z),0,1.1); e2=stair(e.x+1.4,e.y+1.0,e.z,34,-62); s.box((e2.x-.6,e2.y-1.2,e2.z-.2),(e2.x+1.8,e2.y+1.,e2.z),'shell#old_cream'); put(DR,(e2.x+1.2,e2.y,e2.z),-60,1.1); stair(4.9,21,0,46,18)
for y,z in((1,6.6),(10,6.9),(19,7.2),(28,7.5),(37,7.8),(46,8.)): put(TL,(.2*math.sin(y),y,z),90 if y%2 else 86); light('AREA',(.2*math.sin(y),y,z-.15),(.92,.96,.86),330,1.6,to=(.2*math.sin(y),y,0))
for x,y,z,t in((-5.9,13,5.8,82),(5.8,9.4,7.0,-84),(6.0,20,11,-90),(-6.1,25,12.4,90)): put(DR,(x,y,z),t,1.1)
# all seven, twice, and nobody blinks
for i,(x,y,o) in enumerate(((-2.7,-2.0,4),(3.0,-.4,-5),(-3.6,2.6,0),(2.3,5.2,6),(4.3,3.6,0),(-1.7,8.6,0),(3.9,10.5,0),(1.2,14,0),(-3.4,14.6,0),(-.6,20,0),(2.6,20,0),(-2.2,27,0),(.6,31,0),(1.9,37,0))): stare(i,(x,y,.03),EYE,o,1.04)
# you, and you again further on
for y,x in((-4.7,.95),(2.6,.70),(9.8,.45),(17.,.2),(24.2,-.05)): hero((x,y,.03),174,2.15)
p=(-1.55,-3.7,.02)
COL['call_red']=(.62,.10,.02)
def ph2(s_): phone(s_); s_.m=['gloss#call_red' if q=='gloss#old_orange' else q for q in s_.m]
put(proto(ph2,'phone2'),p,14,1.08); light('POINT',(p[0]+.05,p[1]-.12,2.05),(1,.42,.16),46,.08)
s.tube(bend([(-1.55,-3.4,.03),(-1.2,-1.,.04),(-1.9,3,.04),(-.6,8,.04),(-1.,16,.04),(0,30,.04)],10),.028,'gloss#black',7)
put(PO,(-6.25,-3.2,1.1),84,1.1)
s.build('Deep'); sky(strength=.62,top=(.30,.30,.285),low=(.22,.225,.215))
shoot(OUT+'/mix-deep.jpg',EYE,AIM,60,.55,samples=int(A[4]))
