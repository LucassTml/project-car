"""New hairstyles grown from the skull: tied back hair, ponytails, braids, buns, curls, bobs."""
from people import *
SK=np.array([0,.085,-.004]); SR=np.array([.0975,.1195,.1085])
def sk(az,el,off=.0): 
    """point on the skull: az 0 = front, 90 = her right (+x), el 90 = top"""
    a,e=math.radians(az),math.radians(el); d=np.array([math.sin(a)*math.cos(e),math.sin(e),math.cos(a)*math.cos(e)]); return SK+d*(SR+off)
def onskull(p,off): d=(np.array(p)-SK)/SR; return SK+norm(d)*(SR+off)
def pulled(L,tie,n=46,w=.026,off=.007,hair_el=(34,-14),seed=1,part=None):
    """strands from the hair line over the skull to the tie point"""
    r=np.random.RandomState(seed); tie=np.array(tie,float)
    for i in range(n):
        az=-180+360*(i+.5)/n; a=abs(az); el=np.interp(a,[0,35,62,80,105,140,180],[52,50,34,10,-8,-26,-30]); s=sk(az,el+r.uniform(-2,2),.002); pts=[s]
        for k in(.25,.5,.75): pts.append(onskull(mix(s,onskull(tie,0),k)+[0,.012*math.sin(k*3.14)*(1 if a<90 else .2),0],off+r.uniform(-.001,.0025)))
        pts.append(mix(onskull(tie,off),tie,.8)); L.lock(pts,w*r.uniform(.9,1.2),.22,seg=9,sides=6,u=(r.uniform(0,.5),r.uniform(.6,1)),v=(0,.55),taper=(.75,1,.45))
def tail(L,tie,length,n=16,w=.03,spread=.045,dir=(0,-.25,-1),wave=None,seed=2,bones=6,up=.02,v=(.2,1.),th=.4,curl=0):
    """ponytail falling from the tie point"""
    r=np.random.RandomState(seed); d=norm(np.array(dir,float)); tie=np.array(tie,float); c=[tie,tie+d*.045+[0,up,0],tie+d*.085+[0,-length*.22,0]]+[tie+d*(.085-.01*k)+[0,-length*(.22+.78*k/3),0] for k in(1,2,3)]; c=np.array(c); ch=L.chain([spline(c,np.array([t]))[0] for t in np.linspace(.12,1,bones)]); sx=norm(np.cross(d,[0,1,0]))
    for i in range(n):
        a=i/n*6.283; q=math.sqrt(r.uniform(.25,1)); o=sx*math.cos(a)*q*spread+d*math.sin(a)*q*spread*.75; e=r.uniform(-.12,.06)*length; pts=[c[0]+o*.12]+[c[k]+o*(.75 if k==1 else 1.05 if k<5 else .55)+[0,e*(k/5)**2,0]+sx*curl*math.sin(k*1.3+i)*(k/5) for k in range(1,6)]
        L.lock(pts,w*r.uniform(.8,1.25),th,ch,seg=14,sides=6,u=(r.uniform(0,.4),r.uniform(.6,1)),v=v,taper=(.5,1.05,.08),wave=None if not wave else (wave[0],wave[1]*r.uniform(.85,1.15),r.uniform(0,6.28)))
def ring(L,tie,r,dir=(0,-.25,-1),n=10): 
    d=norm(np.array(dir,float)); a=norm(np.cross(d,[0,1,0])); b=np.cross(d,a); L.lock([np.array(tie)+(a*math.cos(k/n*6.283)+b*math.sin(k/n*6.283))*r for k in range(n+1)],.014,.7,seg=18,sides=6,u=(.2,.5),v=(.1,.3),taper=(1,1,1))
def braid(L,start,length,r=.017,dir=(0,-1,-.1),turns=None,bones=6,curve=None,seed=3):
    """three-strand plait"""
    d=norm(np.array(dir,float)); s=np.array(start,float); path=curve or [s+d*length*k/4+[0,0,-.012*math.sin(k/4*3.14)] for k in range(5)]; path=np.array(path); ch=L.chain([spline(path,np.array([t]))[0] for t in np.linspace(0,1,bones)]); turns=turns or length/.052; T=np.linspace(0,1,64); c=spline(path,T); tg=norm(np.gradient(c,axis=0)); a=norm(np.cross(tg,[.25,.1,1])); b=np.cross(tg,a)
    for k in range(3):
        ph=k*2.0944; f=1-.45*T**3; o=a*(np.sin(T*turns*6.283+ph)*r*f)[:,None]+b*(np.sin(2*(T*turns*6.283+ph))*r*.55*f)[:,None]; L.lock(c+o,r*1.75,.8,ch,seg=70,sides=6,u=(.1+.25*k,.4+.25*k),v=(.2,.9),taper=(.9,1.,.55))
    e=c[-1]; dd=tg[-1]
    for i in range(6): an=i*1.05; o=a[-1]*math.cos(an)+b[-1]*math.sin(an); L.lock([e-dd*.004,e+dd*.02+o*.009,e+dd*.045+o*.007],.012,.5,ch,seg=5,sides=5,v=(.85,1),taper=(.6,1,.05))
def bun(L,c,r=.042,seed=4,n=9):
    """coiled bun"""
    rs=np.random.RandomState(seed); c=np.array(c,float); L.ball(c,r*.78,(1,.95,.95),14,(0,.8))
    for i in range(n):
        ax=norm(rs.normal(size=3)*[.5,.5,1.]); u=norm(np.cross(ax,[.1,1,.2])); v=np.cross(ax,u); a0=rs.uniform(0,6.28); L.lock([c+(u*math.cos(a0+t)+v*math.sin(a0+t))*r*(.82+.03*i/n)+ax*r*.22*math.sin(t*1.5+i) for t in np.linspace(0,5.2,8)],r*.75,.42,seg=22,sides=6,u=(rs.uniform(0,.4),rs.uniform(.6,1)),v=(.15,.8),taper=(.5,1,.3))
def curls(L,length=.16,n=120,r=.0085,turns=4.5,w=.013,face=40,el0=-22,seed=5,vol=.02,low=0,bones=3,top=1.):
    """a head full of curls; length at the sides"""
    rs=np.random.RandomState(seed); g=math.pi*(3-math.sqrt(5)); k=0; i=0; N=int(n*1.9); chains={}
    for i in range(N):
        y=1-2*(i+.5)/N; el=math.degrees(math.asin(y)); az=math.degrees((i*g)%(2*math.pi)); az=az-360 if az>180 else az; a=abs(az); lim=np.interp(a,[0,face,face+18,90,180],[40,32,8,el0+8,el0])
        if el<lim: continue
        s=sk(az,el,.001); d=norm((s-SK)/SR*[1,.8,1]); L0=length*rs.uniform(.75,1.15)*(1 if el<60 else top); fr=a<face+8; 
        if fr: L0=min(L0,.062)
        o=np.array([d[0],0,d[2]]); o=o/max(np.linalg.norm(o),.3); p1=s+d*vol*rs.uniform(.6,1.3); p2=p1+o*vol*.9+[0,-L0*.4,0]; p3=p1+o*vol*.75+[0,-L0,0]
        if el>60: p2=p1+o*.045+[0,-L0*.18,0]; p3=p1+o*.085+[0,-L0*.75,0]
        def out(p,m): q=(p-SK)/(SR+m); l=np.linalg.norm(q); return SK+q/l*(SR+m) if l<1 and p[1]>.0 else p
        p2=out(p2,.012); p3=out(p3,.014); key=(int((az+180)//40),el>40)
        if key not in chains and length>.09: chains[key]=L.chain([s,mix(p2,p3,.3),p3])
        L.lock([s,p1,p2,p3],w*rs.uniform(.8,1.25),.65,chains.get(key),seg=int(10+turns*4),sides=5,u=(rs.uniform(0,.4),rs.uniform(.55,1)),v=(.05,1),taper=(.7,1.05,.35),wave=(r*rs.uniform(.7,1.3),turns*rs.uniform(.8,1.2)*L0/length+.6,rs.uniform(0,6.28)))
def cover(L,length,n=54,w=.034,flare=.0,face=48,seed=6,bones=4,wave=None,tipin=0,layers=2,el_top=78,part=8,vol=.012,back=1.):
    """loose straight / wavy hair hanging from a parting; length = metres below the ears"""
    rs=np.random.RandomState(seed); chains={}
    for ly in range(layers):
        for i in range(n):
            az=-180+360*(i+.5*ly+.25)/n; a=abs(az)
            if a<face-ly*3: continue
            r0=sk(part if az>0 else part-6,el_top-ly*13,.001) if a<130 else sk(az*.5,el_top-ly*16,.001); m=vol*(1-.35*ly); mid=onskull(mix(r0,sk(az,18),.55),m); s1=sk(az,12,m); s2=sk(az,-14,m*1.1); ln=length*(1-.12*ly)*rs.uniform(.9,1.08)*(back if a>110 else 1); o=norm(np.array([s2[0],0,s2[2]*1.0])); e0=np.array([s2[0]*1.0,s2[1]-.0,s2[2]]); p4=e0+o*(flare*.5)+[0,-ln*.5,0]; p5=e0+o*(flare-tipin)+[0,-ln,0]
            if a>95: p4[2]=min(p4[2],-.062-.02*(1-abs(p4[0])/.1)); p5[2]=min(p5[2],-.066-.02*(1-abs(p5[0])/.1))
            elif ln>.1: p4[2]=min(p4[2],.055); p5[2]=min(p5[2],.06)
            key=int((az+180)//30)
            if key not in chains and ln>.07: chains[key]=L.chain([s2,p4,mix(p4,p5,.5),p5][:bones])
            L.lock([r0,mid,s1,s2,p4,p5],w*rs.uniform(.85,1.25),.24,chains.get(key),seg=18,sides=6,u=(rs.uniform(0,.4),rs.uniform(.6,1)),v=(0,1),taper=(.45,1.1,.12),wave=None if not wave else (wave[0],wave[1]*rs.uniform(.85,1.15),(az*.05)%6.28))
def fringe(L,style='side',n=11,w=.030,length=.075,seed=7,off=.010,span=50):
    """front hair. side = swept, bangs = straight cut, curtain = parted in the middle"""
    rs=np.random.RandomState(seed)
    for i in range(n):
        t=(i+.5)/n; az=-span+2*span*t
        if style=='side': r0=sk(28,64,.002); e=sk(az-14,60-length*700*(.72+.32*abs(t-.72)/.72),off+.006); m=onskull(mix(r0,sk(az,56),.62),off+.005)
        elif style=='curtain': s=1 if az>0 else -1; r0=sk(s*3,66,.002); u=abs(az)/span; e=sk(s*(24+44*u),34-length*560*u,off+.010); m=onskull(mix(r0,sk(s*(14+34*u),52),.75),off+.010)
        else: r0=sk(az*.5,72,.002); e=sk(az,60-length*700+rs.uniform(-3,3),off+.006); m=onskull(mix(r0,sk(az*.9,56),.6),off+.004)
        L.lock([r0,m,onskull(mix(m,e,.5),off+.008),e],w*rs.uniform(.85,1.2),.26,seg=9,sides=6,u=(rs.uniform(0,.4),rs.uniform(.6,1)),v=(.0,.8),taper=(.5,1.1,.05))
def sidelocks(L,length=.12,w=.02,az=66,n=2,wave=None):
    for s in(-1,1):
        for k in range(n):
            a=s*(az+k*9); r0=sk(a*.8,40,.004); e=sk(a,0,.012); L.lock([r0,onskull(mix(r0,e,.5),.012),e,e+[s*.004,-length*.6,.004],e+[-s*.006,-length,.006]],w,.3,L.chain([e,e+[0,-length*.5,0],e+[0,-length,0]]) if length>.06 else None,seg=12,sides=6,v=(0,1),taper=(.5,1,.05),wave=wave)
def short(L,length=.05,n=150,w=.024,seed=8,sweep=(0,0,0),lift=.012,face=44,el0=-24,th=.35):
    """short cropped / messy hair"""
    rs=np.random.RandomState(seed); g=math.pi*(3-math.sqrt(5)); N=int(n*1.8); sw=np.array(sweep,float)
    for i in range(N):
        y=1-2*(i+.5)/N; el=math.degrees(math.asin(y)); az=math.degrees((i*g)%(2*math.pi)); az=az-360 if az>180 else az; a=abs(az); lim=np.interp(a,[0,face,face+16,92,180],[42,36,14,el0+10,el0])
        if el<lim: continue
        s=sk(az,el,.0); l=length*rs.uniform(.7,1.2)*(1 if el>20 else .7); d=norm((s-SK)/SR); dn=norm(np.array([d[0]*.6,-1,d[2]*.6])+sw*3+rs.normal(size=3)*.18); dn=norm(dn-d*(dn@d)); p1=onskull(s+dn*l*.5,lift*rs.uniform(.6,1.2)); p2=onskull(s+dn*l,lift*rs.uniform(.5,1.4)); L.lock([s,p1,p2],w*rs.uniform(.8,1.2),th,seg=6,sides=5,u=(rs.uniform(0,.4),rs.uniform(.6,1)),v=(0,1),taper=(.7,1.1,.06))
def bangs(src,t,col=None,tex=None,sc=1.02,zmin=.035,ymin=-.045,xmax=.085,sx=1.,**k):
    """only the front hair of a VRoid hairstyle"""
    return hair(src,t,col,scale=sc,tex=tex,sx=sx,back=False,drop=lambda q,l:not(q[:,2].mean()>zmin and q[:,1].min()>ymin and abs(q[:,0].mean())<xmax and np.ptp(q[:,1])>.03),**k)
def scalp(t,col):
    """painted skull cap"""
    m=Model('BF'); b=m.part('Body','HairBack'); b.P=(b.P-m.pos['J_Bip_C_Head'])*t.headr*1.006+t.pos['J_Bip_C_Head']; b.tex=resize(b.tex,256,256).copy(); l=lum(b.tex); b.tex[...,:3]=ramp(np.clip(l,0,1),col); b.tex[...,3]=b.tex[...,3]>.4; b.kind='hair'; b.out=0; b.name='scalp'; b.dens=.35; return b
