# The hanging town: a dozen different houses, stood hundreds of times on two walls of rock.
HOMES=[(4.6,2,'gable'),(6.2,2,'gable'),(5.0,3,'lean'),(7.4,2,'flat'),(4.0,3,'gable'),(6.6,3,'gable'),(5.4,1,'gable'),(8.2,2,'lean'),(4.4,2,'flat'),(5.8,3,'flat'),(3.6,2,'gable'),(7.0,1,'lean')]; TALL=[]; HOMEOBJ={}
for i,(w,f,roof) in enumerate(HOMES):
    for rich in(True,False): s=Set(); z=home(s,w,f,i,i*13+5,roof,rich); HOMEOBJ[(i,rich)]=done(s,f'home{i}'+('' if rich else '_far'))
    TALL.append(z)
for i in(1,4): w,f,roof=HOMES[i]; s=Set(); home(s,w,f,i,i*13+5,roof,True,struts=False); HOMEOBJ[(i,'top')]=done(s,f'home{i}_top')
GORGE=34.
def rock(x,z,seed): return 3.4*noise.noise(V((x*.045,z*.05,seed)))+1.5*noise.noise(V((x*.15,z*.17,seed+4)))+.45*noise.noise(V((x*.5,z*.6,seed+9)))+.16*noise.noise(V((x*1.5,z*1.8,seed+2)))
def bendx(x): return 9.5*(x/75)**2*(1 if x>0 else -1) # the gorge turns away at both ends, so it never shows where it stops
def face(x,z,side): # how far the rock stands behind the line of the coffee house, on our side (1) and on the other (-1)
    near=max(0,1-max(abs(x)/7.5,abs(z-1.2)/4.4)); near=min(1,near*2.6); q=1.5+rock(x,z,3. if side>0 else 11.)+max(0,(z-6))*.085-max(0,-z-4)*.03; q=q*(1-near)+3.9*near
    return bendx(x)*side*0+(q if side>0 else -GORGE-q)
for side,n_ in((1,'cliff_near'),(-1,'cliff_far')):
    s=Set(); X=(-96,96); Z=(-70,74)
    f=lambda u,v:(X[0]+(X[1]-X[0])*u,face(X[0]+(X[1]-X[0])*u,Z[0]+(Z[1]-Z[0])*v,side)+bendx(X[0]+(X[1]-X[0])*u),Z[0]+(Z[1]-Z[0])*v)
    s.grid(f if side>0 else (lambda u,v:f(1-u,v)),230,170,'cliff_mix#cliff',(192/7,144/7)); done(s,n_)
TOWN=[]
def stand(k,x,z,side,out,turn,scale,kind=''):
    y=face(x,z+1,side)+bendx(x)-side*out; slope=math.degrees(math.atan2(bendx(x+1)-bendx(x-1),2)); a=(0 if side>0 else 180)+slope+turn; TOWN.append(dict(home=k,kind=kind,at=[round(x,3),round(y,3),round(z,3)],turn=round(a,2),size=round(scale,3)))
def keepout(side,x,z,w,h): # room for the coffee house and for the one that looks back at it
    return x+w/2>-6.6 and x-w/2<6.4 and z+h>-3.4 and z<3.35
rr=random.Random(41)
for side in(1,-1):
    z=-62.
    while z<62:
        x=-88+rr.uniform(0,5); k=rr.randrange(12)
        while x<88:
            k=(k+rr.choice((1,2,3,5,7)))%12; w=HOMES[k][0]; e=rr.uniform(.93,1.1); zz=z+rr.uniform(-1.6,1.6); gap=rr.choice((.1,.2,.5,1.4,3.2)) if abs(z)<40 else rr.uniform(.5,5)
            if not keepout(side,x+w/2,zz,w*e+.8,TALL[k]*e+2.2) and rr.random()<.93: stand(k,x+w/2,zz,side,rr.uniform(.6,2.4),rr.uniform(-7,7),e)
            x+=w*e+gap
        z+=rr.uniform(6.6,7.8)
# the neighbours, chosen by hand: over, under and beside us
for side in(1,-1):
    for k,x,z,out,turn in((1,-2.7,3.45,1.9,2),(4,3.1,3.7,1.4,-3),(6,8.4,-.7,2.3,-6),(10,-8.8,.6,2.0,7)): stand(k,x,z,side,out+(1.9 if abs(x)<7 else 0),turn,1.,'top' if k in(1,4) else '')
# bridges over the gorge, stairs along the wall
s=Set()
def span(a,b,sag,w=1.3):
    a,b=V(a),V(b); d=b-a; n=int(d.length/.3); sd=V((-d.y,d.x,0)).normalized()*w/2; P=lambda q:a+d*q-V((0,0,sag*4*q*(1-q)))
    for i in range(n):
        p,q=P(i/n),P((i+.82)/n); k=rr.randrange(5); uv=[((k+.1)/5,0),((k+.1)/5,.6),((k+.9)/5,.6),((k+.9)/5,0)]; t=V((0,0,.035)); s.face([p-sd,p+sd,q+sd,q-sd],GREY,uv); s.face([q-sd-t,q+sd-t,p+sd-t,p-sd-t],GREY,uv); s.face([p-sd-t,p+sd-t,p+sd,p-sd],GREY,uv)
    for sg in(-1,1):
        for h in(0,.55,1.05): s.tube([P(i/36)+sd*sg+V((0,0,h)) for i in range(37)],.022 if h!=.55 else .012,'rope',5)
        for i in range(0,n+1,4): s.tube([P(i/n)+sd*sg,P(i/n)+sd*sg+V((0,0,1.05))],.011,'rope',4)
BRIDGES=[((21,2.,6.),(24,-36,8.5),2.2),((-27,1.,-7.5),(-24,-37,-5.),2.6),((-41,3.,15),(-46,-39,13),2.8),((47,4,-12),(43,-34,-15),2.4)]
for a,b,sg in BRIDGES: span(a,b,sg)
done(s,'bridges')
# the cabin that crosses above the bridges, hung from its grip at the origin
s=Set(); w,d,h=.85,.70,1.75; Z0=-3.35
for x,y in((-w,-d),(w,-d),(-w,d),(w,d)): s.box((x-.045,y-.045,Z0),(x+.045,y+.045,Z0+h),'iron#rusty')
s.box((-w-.05,-d-.05,Z0-.08),(w+.05,d+.05,Z0+.02),'iron#rusty'); s.box((-w+.03,-d+.03,Z0),(w-.03,d-.03,Z0+.72),'wood_shutter#moss'); s.box((-w-.07,-d-.07,Z0+.70),(w+.07,d+.07,Z0+.76),'iron#rusty')
def roof(u,v): a=(u-.5)*2; b=(v-.5)*2; return (a*(w+.10),b*(d+.10),Z0+h+.22*(1-abs(a)**3)*(1-abs(b)**3))
s.grid(roof,12,12,'rusty_metal_sheet#dull',(.9,.8)); s.grid(lambda u,v:tuple(V(roof(1-u,v))-V((0,0,.02))),12,12,'rusty_metal_sheet#dull',(.9,.8))
s.box((-.05,-.05,Z0+h+.10),(.05,.05,Z0+h+.0+.3),'iron#rusty'); s.tube([(0,0,Z0+h+.2),(0,0,-.55),(0,.12,-.35),(0,.12,-.12)],.035,'iron#rusty',8); s.tube([(-.32,.10,-.05),(.32,.10,-.05)],.05,'iron#rusty',8)
for x in(-.28,.28): s.tube([(x,-.05,.03),(x,.05,.03)],.085,'iron#rusty',14)
s.box((-.07,-.07,Z0+h-.10),(.07,.07,Z0+h+.02),'lamp'); s.box((-.55,-.25,Z0+.35),(.55,.25,Z0+.40),GREY); done(s,'cabin')
