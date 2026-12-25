# The courier, the creature, the paper people, the telephone and the hung-up moon.
# Actors are sculpted looking along +y with their feet at z=0; every part is saved around its own joint.
from clay import *
from plants import *
import huts
def sculpt(m,mat,c,paint=None,sway=None,uv=4.,ext=(0,0),wide=2):
    p,n,e,t=c.mesh(wide); a=np.arctan2(p[:,1]-p[:,1].mean(),p[:,0]-p[:,0].mean()); air=np.clip(.86+e*.7,.35,1); m.add(mat,p,n,t,np.stack([p[:,0]*uv,p[:,2]*uv],1),np.stack([0*air if sway is None else sway(p),air,.5+.5*e,0*air if paint is None else paint(p)],1),ext); return m
def basket(m,at,r=.150,h=.34):
    """Really woven: stakes, strands that pass in front of and behind them, a plaited rim, a lid that never closes."""
    a0=V(at); R=lambda z:r*(.80+.26*(z/h)-.05*math.sin(z/h*3.14)); n=22; sq=lambda a:1/ (np.abs(np.cos(a))**3+np.abs(np.sin(a))**3)**(1/3)
    rows=int(h/.0135); 
    for j in range(rows):
        z=(j+.5)*h/rows; a=np.linspace(0,2*np.pi,n*5+1); w=np.cos(a*n/2+j*np.pi)*.0062; q=(R(z)+w)*sq(a)*.94; P=np.stack([q*np.cos(a),q*np.sin(a)*.82,z+.0015*np.sin(a*3+j)],1)+a0; pipe(m,'wicker',P,.0072,6,(1,18),col=(0,.55+.45*z/h,.5,(j*7%5)/5),ext=(((j*13)%7)/7,0),caps=False)
    for i in range(n): a=2*np.pi*(i+.5)/n*1.; s=float(sq(np.array(a))); pipe(m,'wicker',[a0+V(R(z)*s*.94*math.cos(a),R(z)*s*.94*.82*math.sin(a),z) for z in np.linspace(0,h+.012,7)],.0055,5,(1,18),col=(0,.6,.5,.5))
    for k in(0,1): a=np.linspace(0,2*np.pi,90); s=sq(a)*.94; q=(R(h)+.004+.006*np.sin(a*24+k*np.pi))*s; pipe(m,'wicker',np.stack([q*np.cos(a),q*np.sin(a)*.82,h+.008+.007*np.cos(a*24+k*np.pi)],1)+a0,.0085,6,(1,18),col=(0,1,.7,.2),caps=False)
    lathe(m,'dark',[(.001,.03),(r*.8,.03),(r*.8,.02)],16,a0,uv=(1,1)); g=np.random.default_rng(3)
    for i in range(7): # letters standing in the basket
        x=g.uniform(-.07,.07); y=g.uniform(-.05,.05); H=g.uniform(.10,.16); W=H*.72; T=rot('z',g.uniform(-40,40))@rot('x',g.uniform(-16,16))@rot('y',g.uniform(-14,14)); c=a0+V(x,y,h-.03+g.uniform(0,.05)); grid(m,'letter',lambda u,v:np.stack([(u-.5)*W,.004*np.sin(u*3+i),v*H],1)@T.T+c,3,2,two=True,col=(0,.9,.5,0),ext=(g.random(),0))
    P=curve([V(-.17,-.02,h+.05),V(0,-.03,h+.065),V(.17,-.02,h+.05)],14)+a0; t=np.linspace(-1,1,14); pipe(m,'blanket',P,.052*(1-.10*t**6),16,(2,3),shape=lambda a:1+.05*np.sin(a*5))
    for x in(-.10,.10): pipe(m,'leather',[a0+V(x,-.03,h+.06)+V(0,math.cos(a)*.058,math.sin(a)*.058) for a in np.linspace(0,6.283,17)],.006,5,caps=False)
    pipe(m,'rope',[a0+V(.12,.115,h*.75),a0+V(.145,.15,h*.55),a0+V(.13,.16,h*.38)],.004,5); lathe(m,'brass',[(.001,.0),(.012,-.004),(.018,-.022),(.022,-.036),(.019,-.037)],12,a0+V(.13,.16,h*.38)) # a small bell
def hero():
    """Parts by name, each with its joint."""
    P={}; h=.0085
    m=Mesh(); c=Clay((-.36,-.32,.22),(.36,.32,1.0),h) # coat
    def coat(X,Y,Z):
        a=np.arctan2(Y,X); q=np.clip((.93-Z)/.62,0,1); r=.085+.105*np.sqrt(q)+.075*q**1.6; r=r*(1+q*q*(.075*np.sin(a*7+Z*5)+.05*np.sin(a*11-Z*9+1))); d=np.sqrt(X**2+(Y*1.18)**2)-r; low=.305+.018*np.sin(a*5+1)+.010*np.sin(a*13)-Z; top=Z-.945; return np.maximum(np.maximum(d,low),top)*.72
    c.put(coat,.02); c.put(lambda X,Y,Z:np.maximum(np.maximum(np.sqrt(X**2+(Y*1.18)**2)-(.085+.105*np.sqrt(np.clip((.93-Z)/.62,0,1))+.075*np.clip((.93-Z)/.62,0,1)**1.6)+.030,Z-.62),.2-Z)*.72,.012,cut=True)
    c.tube([(.0,.205,.36),(.0,.185,.60),(.0,.12,.86)],.011,.02); c.shape(lambda p:-.0035*fbm(p*V(24,24,9),5)-.004*np.sin(p[:,2]*46+3*noise(p*7,2))*ease(.62,.80,p[:,2]),.05)
    sculpt(m,'coat',c,lambda p:ease(.44,.31,p[:,2]+.03*noise(p*16,4)),lambda p:ease(.75,.3,p[:,2])*.8)
    for z,x in((.56,.024),(.68,.022),(.80,.02)): lathe(m,'brass',[(.001,.006),(.010,.005),(.013,0),(.010,-.003)][::-1],10,(x,.20-(z-.5)*.16,z),rot('x',-80))
    for i,(a,z,s) in enumerate(((-.9,.46,.055),(.6,.52,.045),(2.3,.42,.06))): # patches and their stitches
        f=lambda u,v,a=a,z=z,s=s:(lambda A,Z:np.stack([np.cos(A)*(.10+.105*np.sqrt((.93-Z)/.62)+.075*((.93-Z)/.62)**1.6),np.sin(A)*(.10+.105*np.sqrt((.93-Z)/.62)+.075*((.93-Z)/.62)**1.6)/1.18,Z],1))(a+(u-.5)*s*5.2,z+(v-.5)*s*2); grid(m,'patch',f,5,5,(1,1),col=(.4,.9,.6,0),ext=(i*.31,0))
    P['coat']=(m,(0,0,0))
    m=Mesh(); c=Clay((-.24,-.27,.84),(.24,.25,1.36),h) # hood with its drooping point
    c.ball((0,-.012,1.045),(.158,.165,.165),.03); c.tube([(0,-.07,1.13),(0,-.135,1.20),(.012,-.185,1.215),(.03,-.215,1.175)],[.10,.066,.040,.018],.06); c.tube([(-.10,.0,.92),(0,-.05,.90),(.10,0,.92)],[.075,.085,.075],.05); c.ball((0,.10,1.030),(.098,.135,.120),.022,cut=True); c.tube([(math.cos(a)*.105,.105+.02*math.sin(a),1.030+math.sin(a)*.125) for a in np.linspace(0,6.283,25)],.0135,.014); c.shape(lambda p:-.004*np.sin(np.arctan2(p[:,2]-1.0,p[:,0])*9+p[:,1]*40)*ease(.05,-.12,p[:,1])-.003*fbm(p*22,8),.05); sculpt(m,'coat',c,None); 
    c=Clay((-.14,-.10,.90),(.14,.16,1.16),.0065); c.ball((0,.035,1.028),(.102,.092,.112),.02); c.ball((0,.128,1.010),(.017,.017,.014),.022); c.ball((-.045,.105,.985),(.03,.02,.024),.03); c.ball((.045,.105,.985),(.03,.02,.024),.03); sculpt(m,'skin',c)
    for s in(-1,1):
        R=upto((s*.30,1,-.02)); lathe(m,'eye',[(.0200,.000),(.0165,.0055),(.009,.0085),(.0005,.0092)],16,(s*.041,.121,1.036),R); lathe(m,'pupil',[(.0125,.0085),(.008,.0110),(.0005,.0118)],14,(s*.040,.1215,1.035),R); pipe(m,'hair',[(s*.066,.108,1.064),(s*.043,.131,1.072),(s*.018,.133,1.066)],[.003,.0055,.003],6)
    g=np.random.default_rng(8)
    for i in range(26): x=g.uniform(-.082,.082); k=g.uniform(.03,.062); pipe(m,'hair',curve([V(x*.8,.085,1.135),V(x*1.02,.127,1.112),V(x*1.1+g.uniform(-.014,.014),.140,1.112-k)],7),np.linspace(.0105,.0016,7),5,ext=(g.random(),0))
    P['head']=(m,(0,0,.93))
    m=Mesh(); 
    for k in range(3): a=np.linspace(0,2*np.pi,40); q=.112+.012*k; pipe(m,'scarf',np.stack([q*np.cos(a),q*np.sin(a)*1.02+.012,.932-.026*k+.016*np.sin(a+k*2)+.006*np.sin(a*5+k)],1),.027-.002*k,10,(1,6),col=(0,.8-.12*k,.5,k/3),caps=False,shape=lambda x:1+.10*np.sin(x*6))
    for s,L in((-.045,.30),(.02,.22)):
        f=lambda u,v:np.stack([s+(u-.5)*.075*(1-.12*v)+.01*np.sin(v*6),-.125-.055*v-.016*np.sin(u*3.14)-.012*np.sin(v*8),.905-L*v],1); grid(m,'scarf',f,5,14,(1,5),two=True,col=lambda u,v:np.stack([v*1.0,.9+0*u,.5+0*u,.3+0*u],1)); [pipe(m,'scarf',[f(np.array([u]),np.array([1.]))[0],f(np.array([u]),np.array([1.]))[0]-V(0,0,.028)],.0028,4,col=(1.,1,.5,.3)) for u in np.linspace(.06,.94,8)]
    P['scarf']=(m,(0,0,.93))
    for s,nm in((-1,'L'),(1,'R')):
        m=Mesh(); c=Clay((-.10,-.12,-.40),(.10,.12,.09),h); c.tube([(0,0,0),(s*.018,-.006,-.13),(s*.012,.018,-.27)],[.058,.050,.054],.03); c.shape(lambda p:-.0055*np.sin(p[:,2]*52+3*noise(p*9,3))-.003*fbm(p*20,3),.04); sculpt(m,'coat',c,lambda p:ease(-.22,-.28,p[:,2])); lathe(m,'patch',[(.056,-.018),(.061,-.012),(.061,.012),(.056,.018)][::-1],14,(s*.012,.018,-.262),ext=(.8,0))
        c=Clay((-.07,-.05,-.41),(.07,.10,-.24),.0065); c.ball((s*.010,.024,-.312),(.026,.034,.038),.02)
        for k in range(3): c.tube([(s*.010+(k-1)*.017,.036,-.338),(s*.010+(k-1)*.018,.052,-.360),(s*.010+(k-1)*.016,.040,-.378)],[.0125,.012,.010],.007)
        c.tube([(-s*.016,.030,-.305),(-s*.024,.055,-.328),(-s*.012,.060,-.347)],[.012,.012,.010],.008); sculpt(m,'glove',c); P['arm'+nm]=(m,(s*.128,0,.855),True)
        m=Mesh(); c=Clay((-.11,-.13,-.46),(.11,.20,.09),h); c.tube([(0,0,0),(0,.004,-.16),(0,-.004,-.27)],[.070,.058,.062],.03); c.shape(lambda p:-.006*np.sin(p[:,2]*48+2*noise(p*9,4))-.003*fbm(p*20,3),.04); sculpt(m,'trousers',c)
        c=Clay((-.10,-.12,-.46),(.10,.19,-.18),.0075); c.tube([(0,-.006,-.225),(0,-.008,-.36)],[.066,.060],.03); c.ball((0,.052,-.385),(.064,.112,.056),.04,power=2.4); c.put(lambda X,Y,Z:-.415-Z,.01,cut=True) if 0 else None; c.tube([(-.05,-.004,-.232),(0,-.066,-.232),(.05,-.004,-.232),(0,.056,-.232),(-.05,-.004,-.232)],.017,.012); c.shape(lambda p:-.004*np.sin(p[:,2]*70+2*noise(p*12,4))*ease(-.33,-.25,p[:,2])-.002*fbm(p*26,3),.04); sculpt(m,'leather',c,lambda p:ease(-.36,-.43,p[:,2]))
        c=Clay((-.10,-.12,-.48),(.10,.20,-.39),.0065); c.put(lambda X,Y,Z:np.maximum(np.sqrt((X/.071)**2+((Y-.045)/.128)**2)*.071-.071,np.abs(Z+.434)-.013),.004); sculpt(m,'sole',c)
        for k in range(5): z=-.262-.026*k; y=.054+.004*k+.02*max(0,k-3); pipe(m,'rope',[(-.026,y,z),(0,y+.010,z-.008),(.026,y,z)],.0035,5)
        P['leg'+nm]=(m,(s*.072,0,.447),True)
    m=Mesh(); basket(m,(0,-.262,.50)); 
    for s in(-1,1): pipe(m,'leather',curve([V(s*.075,-.155,.80),V(s*.098,-.05,.905),V(s*.100,.075,.850),V(s*.098,.150,.70),V(s*.11,.05,.56),V(s*.075,-.16,.545)],22),.0125,6,(1,8),shape=lambda a:np.where(np.abs(np.sin(a))>.7,.55,1.)); 
    P['basket']=(m,(0,0,.60))
    m=Mesh(); pipe(m,'wood#trim',[(0,-.05,0),(0,.14,.012),(0,.30,.045)],[.011,.0115,.009],8,(1,2)); pipe(m,'iron',[(0,.30,.045),(0,.318,.040),(0,.316,.022),(0,.302,.018)],.004,5); huts.lamp(m,(0,.306,.032),.95); P['lamp']=(m,(0,0,0),True)
    out={}
    for k,v in P.items():
        me,j=v[0],V(v[1]); q=Mesh(); q.put(me,(0,0,0) if len(v)>2 else -j); out[k]=(q.join(),j)
    return out
def fur(m,p,n,t,length,layers=18,uv=9.,mat='fur',tint=0.,droop=.5):
    """The same skin many times over, each layer a bit further out; the shader keeps fewer hairs as it goes up."""
    for i in range(1,layers+1): q=i/layers; o=n*(length*q)[:,None]-V(0,0,1)*(length*q*q*droop)[:,None]; m.add(mat,p+o,n,t,np.stack([p[:,0]*uv,p[:,1]*uv],1),np.stack([0*length+q*q*.10,.42+.58*q+0*length,length/.12,0*length+tint],1),(0,q))
    return m
def creature():
    """Kin to the moss: a pear that watches. Its eyes are drawn on paper."""
    P={}; m=Mesh(); c=Clay((-.24,-.24,-.02),(.24,.26,.48),.010); c.ball((0,-.005,.145),(.135,.130,.140),.05); c.ball((0,.010,.275),(.105,.100,.105),.07); c.ball((0,.108,.232),(.024,.022,.015),.03); c.shape(lambda p:-.006*fbm(p*14,3),.05); p,n,e,t=c.mesh(3); belly=ease(.25,.8,n[:,1]*.9-.25*np.abs(n[:,0])+.1)*ease(.30,.20,p[:,2]); L=.036*(1-.55*belly)*(1-.75*ease(.30,.95,n[:,1]*ease(.17,.23,p[:,2])))*ease(-.01,.06,p[:,2]); m.add('hide',p,n,t,p[:,:2]*4,np.stack([0*e,.6+.3*e,.5+.5*e,belly],1)); 
    for i in range(1,21): q=i/20; m.add('fur',p+n*(L*q)[:,None]-V(0,0,1)*(L*q*q*.6)[:,None],n,t,np.stack([np.arctan2(p[:,1],p[:,0])*.35+n[:,2]*.1,p[:,2]*1.0],1)*V(8,8),np.stack([.12*q*q+0*L,.38+.62*q+0*L,L/.12,belly],1),(0,q))
    g=np.random.default_rng(6)
    for i in range(9): a=g.uniform(2.6,6.8); z=g.uniform(.10,.30); d=V(math.cos(a),math.sin(a),.2); leaf(m,'clover',.045,.040,V(0,0,z)+d*V(.145,.14,1)*V(1,1,0)+d*.012,aim(V(0,0,-1)+d*.5,d),g,'round',.2,.2,3,(.02,.06),(.4,1.))
    m.put(mushrooms(np.random.default_rng(4),3,.055,.022,.03),(-.055,-.085,.335),rot('x',24)@rot('y',-22)); P['body']=(m,V(0,0,0))
    for s,nm in((-1,'L'),(1,'R')):
        m=Mesh(); leaf(m,'broad',.155,.082,(0,0,0),aim((s*.55,-.18,1),(0,.95,.35)),g,'heart',.28,.30,9,(.05,.35),(.35,1),(.8,1)); pipe(m,'stem',[(0,0,-.02),(s*.012,-.003,.02),(s*.03,-.01,.055)],[.009,.007,.004],6); P['ear'+nm]=(m,V(s*.062,-.012,.362))
        m=Mesh(); c=Clay((-.06,-.05,-.03),(.06,.12,.05),.0065); c.ball((0,.030,.004),(.036,.055,.024),.02)
        for k in(-1,0,1): c.ball((k*.022,.078,-.002),(.013,.018,.014),.012)
        sculpt(m,'hide',c,lambda p:0*p[:,0]+.5); P['foot'+nm]=(m,V(s*.066,.035,.022))
        m=Mesh(); a=np.linspace(0,2*np.pi,28); rr=.036*(1+.045*np.sin(a*3+s)+.03*np.sin(a*5)); lathe(m,'paper',[(.0365,-.003),(.0372,.0),(.036,.0030)],27,(0,0,0),rot('x',-90),wob=lambda A,z:.045*np.sin(A*3+s)+.03*np.sin(A*5)); q=np.concatenate([[[0,0,0]],np.stack([rr*np.cos(a),0*a,rr*np.sin(a)],1)]); m.add('eyecard',q+V(0,.0032,0),(0,1,0),[[0,i,i+1] for i in range(1,28)],np.stack([q[:,0]/.08+.5,q[:,2]/.08+.5],1),ext=(.5+s*.3,0)); P['eye'+nm]=(m,V(s*.046,.112,.292))
        m=Mesh(); a=np.linspace(0,2*np.pi,20); r2=.0128*(1+.05*np.sin(a*4+s)); q=np.concatenate([[[0,0,0]],np.stack([r2*np.cos(a),0*a,r2*np.sin(a)],1)]); m.add('ink',q,(0,1,0),[[0,i,i+1] for i in range(1,20)]); P['pupil'+nm]=(m,V(s*.046,.1165,.292))
    m=Mesh(); a=np.linspace(0,1,40); T=np.concatenate([curve([V(0,0,0),V(0,-.05,.0),V(0,-.10,.03),V(0,-.115,.075)],14),np.stack([0*a,-.075-.040*np.cos(a*13)*(1-a*.85),.080+.040*np.sin(a*13)*(1-a*.85)],1)[1:]]); q=np.linspace(0,1,len(T)); pipe(m,'coil',T,.012*(1-.6*q),8,col=np.stack([q*.2,.6+.4*q,q,.2+0*q],1)); P['tail']=(m,V(0,-.115,.10)); return {k:(v[0].join(),v[1]) for k,v in P.items()}
def paper(k,img,size,step=5):
    """One drawing cut out of card: front, back and the raw edge. img is its alpha, rows from the top."""
    H,W=img.shape; m=Mesh(); a=img>.5; a[[0,-1]]=False; a[:,[0,-1]]=False; b=a[::step,::step]; h,w=b.shape; s=size*step/H; X=lambda j:(j-w/2)*s; Z=lambda i:(h-1-i)*s
    idx=-np.ones(b.shape,int); used=np.zeros(b.shape,bool); q=b[:-1,:-1]&b[1:,:-1]&b[:-1,1:]&b[1:,1:]
    for d in((0,0),(1,0),(0,1),(1,1)): used[d[0]:h-1+d[0],d[1]:w-1+d[1]]|=q
    i,j=np.nonzero(used); idx[i,j]=np.arange(len(i)); x,z=X(j),Z(i); bend=.030*np.sin(z/size*3.1+k)*size+.22*x*x+.012*np.sin(x*9+k); p=np.stack([x,bend,z],1); uv=np.stack([j*step/W,1-i*step/H],1); a_,b_=np.nonzero(q); A,B,C,D=idx[a_,b_],idx[a_,b_+1],idx[a_+1,b_+1],idx[a_+1,b_]; T=np.concatenate([np.stack([A,D,C],1),np.stack([A,C,B],1)]); n=unit(np.stack([-.44*x-.108*np.cos(x*9+k),1+0*x,-.03*3.1*np.cos(z/size*3.1+k)],1)); th=.022; col=np.stack([ease(0,size,z)*.25,1+0*z,.5+0*z,0*z],1)
    # it looks along +y, so its drawing is mirrored in x
    F_=p.copy(); F_[:,0]*=-1; nf=n*V(-1,1,1); m.add(f'person{k}',F_+nf*th/2,nf,T,uv,col); m.add('card',F_-nf*th/2,-nf,T,uv*V(3,6),col); E={}
    for t in(np.stack([A,D],1),np.stack([D,C],1),np.stack([C,B],1),np.stack([B,A],1)):
        for u,v in t: E[(u,v)]=1
    R=[(u,v) for u,v in E if (v,u) not in E]; u=np.array([r[0] for r in R]); v=np.array([r[1] for r in R]); f0,f1=F_[u],F_[v]; n0,n1=nf[u],nf[v]; o=unit(np.cross(f1-f0,n0)); c=F_.mean(0); g=len(u); P=np.concatenate([f0+n0*th/2,f1+n1*th/2,f1-n1*th/2,f0-n0*th/2]); y=np.arange(g); tr=np.concatenate([np.stack([y,y+g,y+2*g],1),np.stack([y,y+2*g,y+3*g],1)]); L=np.cumsum(np.linalg.norm(f1-f0,axis=1)); w0=np.zeros(g); m.add('edge',P,np.tile(o,(4,1)),tr,np.concatenate([np.stack([L*8,w0],1),np.stack([L*8,w0],1),np.stack([L*8,w0+1],1),np.stack([L*8,w0+1],1)]),np.concatenate([col[u],col[v],col[v],col[u]]))
    r=np.random.default_rng(k); between(m,'wood#trim',(0,-.03,size*.60),(0,-size*.24,.0),.045,.03,rng=r,side=(1,0,0)); between(m,'wood#trim',(0,-.03,size*.62),(0,-.035,.05),.05,.025,rng=r,side=(1,0,0)); between(m,'wood#trim',(-.10,-.02,.03),(.10,-.02,.03),.05,.05,rng=r); return m.join()
def phone():
    """The only red thing in the world. It hangs by its cord at the balcony."""
    m=Mesh(); c=Clay((-.09,-.10,-.17),(.09,.09,.17),.0055); c.tube([(0,.006,-.095),(0,.030,-.04),(0,.032,.04),(0,.006,.095)],[.024,.021,.021,.024],.02)
    for s in(-1,1): c.put(lambda X,Y,Z,s=s:np.maximum(np.sqrt(X**2+(Z-s*.108)**2)-.044,np.abs(Y+.014)-.024),.022); c.put(lambda X,Y,Z,s=s:np.maximum(np.sqrt(X**2+(Z-s*.108)**2)-.033,np.abs(Y+.046)-.012),.006,cut=True)
    c.shape(lambda p:-.0014*fbm(p*30,2),.03); p,n,e,t=c.mesh(2); m.add('red',p,n,t,p[:,[0,2]]*4,np.stack([0*e,np.clip(.9+e*.5,.5,1),.5+.5*e,0*e],1))
    for s in(-1,1):
        for i in range(7): a=i*1.0472; r=0 if i==6 else .018; lathe(m,'dark',[(.0035,0),(.0005,.0006)],7,(r*math.cos(a),-.0345,s*.108+r*math.sin(a)),rot('x',90))
    pipe(m,'dark',[(0,.0,-.15),(0,0,-.17)],.009,8); return m.join()
def coil_cord(m,a,b,sag,turns=70,r=.016):
    a,b=V(a),V(b); n=turns*9; t=np.linspace(0,1,n); P=a+(b-a)*t[:,None]-V(0,0,1)*(sag*4*t*(1-t))[:,None]; _,u,w=frames(P); q=t*turns*2*np.pi; pipe(m,'dark',P+(u*np.cos(q)[:,None]+w*np.sin(q)[:,None])*r,.0042,5,col=(.12,1,.5,0),caps=False)
def moon(r=2.6):
    """A big plywood moon: craters are bolted on, wires hold it, and one corner has come loose."""
    m=Mesh(); g=np.random.default_rng(12); f=lambda u,v:np.stack([np.cos(u*6.2832)*r*v,-.55*r*(1-np.sqrt(np.clip(1-(v*.86)**2,0,1)))*-1*0-.42*np.sqrt(np.clip(1-v*v*.98,0,1)),np.sin(u*6.2832)*r*v],1); grid(m,'moon',f,72,22,col=(0,1,.5,0)); m.parts['moon'][-1][2][:]=m.parts['moon'][-1][0][:,[0,2]]/(2*r)+.5; lathe(m,'iron',[(r*1.0,-.10),(r*1.025,-.06),(r*1.025,.12),(r*.99,.14)][::-1],72,(0,0,0),rot('x',90))
    for a in np.arange(0,360,30): x=math.radians(a); lathe(m,'iron',[(.001,.05),(.035,.04),(.045,.0)][::-1],8,(math.cos(x)*r*.965,-.13,math.sin(x)*r*.965),rot('x',90))
    return m.join()
