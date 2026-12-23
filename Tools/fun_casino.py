# Casino models. blender -b --factory-startup --python Tools/fun_casino.py -- [names]
import sys,os,math; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from bx import *
A=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []; PV=os.environ.get('PV','')
V=lambda x,y,z:(x,-z,y)          # unity (x,y up,z front) -> blender
GOLD='C=ecbc58;s=.74;m=.72;g=.03'; WOOD='C=4a1f1a;s=.62;g=.06'; DARK='C=1b1420;s=.65'; LEA='C=5a1428;s=.45'; VEL='C=b02a62;s=.22'; MAR='C=efe2e4;s=.85'; PLUM='C=571f5e;s=.4'
def sweep(name,path,sec,m,cyc=False,smooth=35):
    """section [(out,up)] swept along a flat path [(x,y)] ; out = to the right of the walking direction"""
    n=len(path); v=[]; f=[]; k=len(sec)
    for i in range(n):
        a=path[(i-1)%n] if cyc or i>0 else path[i]; b=path[(i+1)%n] if cyc or i<n-1 else path[i]; dx,dy=b[0]-a[0],b[1]-a[1]; l=math.hypot(dx,dy) or 1; nx,ny=dy/l,-dx/l
        for o,u in sec: v.append((path[i][0]+nx*o,path[i][1]+ny*o,u))
    for i in range(n if cyc else n-1):
        for j in range(k): a=i*k+j; b=i*k+(j+1)%k; c=((i+1)%n)*k+(j+1)%k; d=((i+1)%n)*k+j; f.append((a,b,c,d))
    if not cyc: f.append(tuple(range(k))); f.append(tuple(range((n-1)*k,n*k))[::-1])
    return new(name,v,f,m,smooth=smooth)
def slab(name,pts,z0,z1,m,bevel=0):
    n=len(pts); o=new(name,[(x,y,z0) for x,y in pts]+[(x,y,z1) for x,y in pts],[tuple(range(n))[::-1],tuple(range(n,2*n))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],m,smooth=35)
    if bevel: bev(o,bevel)
    return o
def dee(a,b,n=40,y0=.45,back=0): return [(math.cos(math.pi*i/n)*a,y0-math.sin(math.pi*i/n)*b) for i in range(n+1)]   # dealer edge at blender y=.45, curve to -Y
def circ(r,n=24): return [(math.cos(2*math.pi*i/n)*r,math.sin(2*math.pi*i/n)*r) for i in range(n)]
def rrect(w,h,r,n=6):
    p=[]
    for cx,cy,a0 in ((w/2-r,h/2-r,0),(-w/2+r,h/2-r,90),(-w/2+r,-h/2+r,180),(w/2-r,-h/2+r,270)):
        for i in range(n+1): a=math.radians(a0+90*i/n); p.append((cx+math.cos(a)*r,cy+math.sin(a)*r))
    return p
def bj_table():
    wood,gold,lea=mat(WOOD),mat(GOLD),mat(LEA); slab('apron',dee(1.22,1.04),.70,.86,wood,.01); slab('top',dee(1.30,1.12),.86,.905,wood,.008)
    P=dee(1.30,1.12,48); sec=[(math.cos(a)*.075+.0,.915+math.sin(a)*.042) for a in [i*math.pi/6 for i in range(12)]]; sweep('rest',P[::-1],sec,lea,smooth=80); sweep('trim',dee(1.232,1.052,48)[::-1],[(0,.715),(.012,.715),(.012,.735),(0,.735)],gold); sweep('trim2',dee(1.232,1.052,48)[::-1],[(0,.835),(.012,.835),(.012,.85),(0,.85)],gold)
    box('back',(0,.465,.885),(2.62,.05,.06),wood,.01)
    for i in range(7):
        a=math.pi*(i+.5)/7; x,y=math.cos(a)*1.215,.45-math.sin(a)*1.035; o=box('panel%d'%i,(x,y,.785),(.36,.02,.075),mat(PLUM),.006); o.rotation_euler[2]=math.atan2(-math.cos(a)*1.035,-math.sin(a)*1.215)
    lathe('col',(0,-.05,0),[(.42,.0),(.42,.05),(.36,.08),(.2,.13),(.15,.2),(.14,.3),(.17,.42),(.15,.55),(.19,.66),(.3,.71),(0,.71)],wood,sides=36); lathe('ring',(0,-.05,0),[(.405,.052),(.425,.052),(.425,.066),(.4,.07)],gold,sides=36); lathe('ring2',(0,-.05,0),[(.16,.41),(.182,.42),(.16,.43)],gold,sides=36)
    for s in (-1,1): lathe('leg',(s*.85,.2,0),[(.1,0),(.1,.03),(.05,.06),(.045,.3),(.06,.4),(.045,.5),(.06,.68),(.09,.71),(0,.71)],wood,sides=20); lathe('foot',(s*.85,.2,0),[(.09,.031),(.104,.036),(.09,.042)],gold,sides=20)
def rack():
    # chip tray 0.62 x .14, six channels, open top; origin = middle, on the felt
    d,g=mat(DARK),mat(GOLD); box('tray',(0,0,.012),(.66,.15,.024),d,.006); 
    for i in range(7): box('w%d'%i,(-.3+i*.1,0,.03),(.008,.14,.03),g,.002)
    for s in (-1,1): box('e',(0,s*.072,.03),(.66,.008,.03),g,.002)
def shoe():
    d,g=mat(DARK),mat(GOLD); o=new('b',[(-.065,-.14,0),(.065,-.14,0),(.065,.17,0),(-.065,.17,0),(-.065,-.14,.04),(.065,-.14,.04),(.065,.17,.14),(-.065,.17,.14)],[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],d); bev(o,.006); box('lip',(0,-.15,.012),(.12,.03,.02),g,.004,rot=(20,0,0)); box('card',(0,-.142,.03),(.1,.03,.003),mat('C=fffdf8;s=.5'),rot=(35,0,0)); box('win',(0,.02,.108),(.1,.2,.004),mat('G=ffffff30'),rot=(17.8,0,0))
def rl_table():
    wood,gold,lea=mat(WOOD),mat(GOLD),mat(LEA); pts=[(x,y) for x,y in rrect(2.94,1.36,.16)]; slab('top',pts,.84,.892,wood,.006); slab('apron',rrect(2.76,1.18,.12),.68,.84,wood,.008)
    sweep('rail',pts[::-1],[(math.cos(a)*.055,.905+math.sin(a)*.035) for a in [i*math.pi/5 for i in range(10)]],lea,True,80); sweep('t1',rrect(2.77,1.19,.12)[::-1],[(0,.70),(.012,.70),(.012,.718),(0,.718)],gold,True); sweep('t2',rrect(2.77,1.19,.12)[::-1],[(0,.80),(.012,.80),(.012,.812),(0,.812)],gold,True)
    for s in (-1,1):
        for q in (-1,1): lathe('leg',(s*1.12,q*.36,0),[(.11,0),(.11,.04),(.06,.07),(.05,.2),(.075,.33),(.1,.4),(.075,.47),(.05,.56),(.07,.66),(.1,.68),(0,.68)],wood,sides=24); lathe('r',(s*1.12,q*.36,0),[(.095,.041),(.115,.047),(.095,.053)],gold,sides=24); lathe('r2',(s*1.12,q*.36,0),[(.09,.395),(.107,.4),(.09,.405)],gold,sides=24)
        box('st',(s*1.12,0,.2),(.07,.66,.05),wood,.012)
    box('st2',(0,0,.2),(2.2,.07,.05),wood,.012)
    for s in (-1,1):
        for i in range(5): box('p',(-1.06+i*.53,s*.592,.76),(.44,.014,.06),mat(PLUM),.005)
    # wheel housing
    lathe('bowl',(-.94,0,.892),[(.505,-.01),(.52,.02),(.515,.1),(.495,.128),(.47,.135),(.45,.122),(.44,.1),(.365,.052),(.36,.014),(0,.006)],mat('C=6b3324;s=.85;g=.04'),sides=72); lathe('bring',(-.94,0,.892),[(.462,.131),(.47,.143),(.482,.142),(.487,.13)],gold,sides=72)
    for i in range(8): a=i*math.pi/4; o=ball('def',(-.94+math.sin(a)*.405,math.cos(a)*.405,.978),(.014,.04,.014),gold); o.rotation_euler[2]=-a
def stool():
    g,v=mat(GOLD),mat(VEL); lathe('b',(0,0,0),[(.21,0),(.21,.018),(.17,.03),(.05,.05),(.026,.08),(.024,.58),(.05,.6),(.15,.61),(.15,.625),(0,.625)],g,sides=32); tube('foot',[(math.cos(a)*.15,math.sin(a)*.15,.24) for a in [i*math.pi/8 for i in range(16)]],.011,g,cyclic=True)
    for i in range(3): a=i*2*math.pi/3; tube('sp',[(0,0,.24),(math.cos(a)*.15,math.sin(a)*.15,.24)],.007,g)
    lathe('seat',(0,0,0),[(0,.622),(.17,.622),(.2,.64),(.205,.67),(.19,.70),(.14,.715),(.0,.708)],v,sides=36,smooth=80); lathe('pip',(0,0,0),[(.199,.638),(.21,.643),(.199,.65)],g,sides=36)
    n=16; vs=[];
    for i in range(n+1):
        a=math.pi*(.18+.64*i/n); 
        for r,z in ((.175,.70),(.215,.70),(.24,.90),(.2,.94-.0),(.19,.9)): vs.append((math.cos(a)*r,math.sin(a)*r,z+(.03*math.sin(math.pi*i/n) if z>.8 else 0)))
    f=[]
    for i in range(n):
        for j in range(5): a=i*5+j; b=i*5+(j+1)%5; f.append((a,b,b+5,a+5))
    f+= [(0,1,2,3,4),tuple(range(n*5,n*5+5))[::-1]]; new('back',vs,f,v,smooth=60)
def slot(col,glow,name):
    b,g,d,l=mat('C=%s;s=.78;m=.25;g=.03'%col),mat(GOLD),mat(DARK),mat('C=%s;s=.4;e=%s;p=1.6;g=0'%(glow,glow))
    slab('foot',[(x,y+.0) for x,y in rrect(.78,.66,.06)],0,.1,d,.01)
    # side profile (z front, y up) extruded: belly, deck, screen wall, brow
    pr=[(-.3,.1),(.27,.1),(.29,.2),(.27,.62),(.30,.74),(.36,.80),(.36,.845),(.16,.93),(.105,.99),(.085,1.60),(.13,1.70),(.16,1.94),(.12,2.02),(-.3,2.02)]
    W=.37; n=len(pr); o=new('body',[(-W,-z,y) for z,y in pr]+[(W,-z,y) for z,y in pr],[tuple(range(n)),tuple(range(n,2*n))[::-1]]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],b); bev(o,.018,3,25)
    for s in (-1,1):
        tube('neon',[(s*.385,-z,y) for z,y in ((.3,.16),(.30,.62),(.38,.80),(.2,.93),(.13,1.0),(.11,1.6),(.18,1.72),(.19,1.95))],.011,l); tube('gold',[(s*.372,-z,y) for z,y in ((.31,.16),(.31,.62),(.39,.80),(.21,.93),(.14,1.0),(.12,1.6),(.19,1.72),(.2,1.95))],.014,g)
    # window bezel around 0.60 x .5 centred 1.28
    fr=slab('bez',rrect(.68,.60,.05),-.02,.02,g,.006); c=slab('c',rrect(.59,.50,.03),-.1,.1,g); cut(fr,c); fr.rotation_euler[0]=math.radians(90); fr.location=(0,-.115,1.28)
    box('dark',(0,-.105,1.27),(.6,.02,.53),mat('C=0c080f;s=.3'))
    for s in (-1,1): box('div',(s*.095,-.128,1.28),(.013,.018,.5),g,.004)
    # belly glass with frame, coin tray
    fr=slab('bel',rrect(.6,.42,.05),-.012,.012,g,.005); c=slab('c',rrect(.54,.36,.035),-.1,.1,g); cut(fr,c); fr.rotation_euler[0]=math.radians(88); fr.location=(0,-.29,.43); box('belart',(0,-.281,.43),(.56,.012,.38),mat('C=2b1033;s=.8;e=5a1c66;p=.6'),rot=(-2,0,0)); box('tray',(0,-.35,.16),(.46,.12,.04),g,.012); box('tray2',(0,-.355,.176),(.4,.085,.02),d,.005)
    # deck: button plate
    box('plate',(0,-.262,.895),(.64,.17,.012),d,.004,rot=(-23,0,0))
    lathe('coin',(.29,-.17,.93),[(.03,0),(.03,.02),(.0,.02)],g,sides=16)
    # crown sign
    sg=slab('sign',rrect(.84,.30,.13,10),-.09,.09,d,.014); sg.rotation_euler[0]=math.radians(90); sg.location=(0,-.02,2.17); r=[(x,z) for x,z in rrect(.84,.30,.13,10)]; tube('sn',[(x,-.112,2.17+z) for x,z in r],.013,l,cyclic=True); tube('sg2',[(x,.0,2.17+z) for x,z in rrect(.862,.322,.14,10)],.014,g,cyclic=True)
    lathe('lamp',(0,-.02,2.32),[(.05,0),(.05,.02),(.035,.03),(.035,.09),(.02,.115),(0,.12)],l,sides=20)
    box('sg3',(0,-.135,1.80),(.62,.012,.17),mat('C=1a0a20;s=.7;e=3a1244;p=.8'),rot=(7,0,0))
def lever():
    g=mat(GOLD); cyl('hub',(0,0,0),.045,.07,g,rot=(0,90,0),bevel=.008); tube('arm',[(.04,0,0),(.05,0,.12),(.05,0,.34)],.012,g,smooth=False); ball('k',(.05,0,.37),.085,mat('C=ff3b6b;s=.85;e=ff3b6b;p=.35'))
def chand():
    g,c,b=mat(GOLD),mat('G=ffe6f060'),mat('C=ffe9c4;s=.5;e=ffdca8;p=2.6;g=0'); lathe('stem',(0,0,0),[(.0,-.42),(.03,-.4),(.05,-.36),(.02,-.3),(.06,-.2),(.09,-.1),(.05,0),(.03,.1),(.06,.16),(.03,.22),(.015,.3),(.015,.85),(.09,.86),(.1,.9),(0,.9)],g,sides=24)
    for tier,(R,n,z) in enumerate(((.85,12,-.08),(.5,8,.22))):
        tube('ring',[(math.cos(a)*R*.8,math.sin(a)*R*.8,z+.02) for a in [i*2*math.pi/24 for i in range(24)]],.012,g,cyclic=True)
        for i in range(n):
            a=2*math.pi*i/n; u=(math.cos(a),math.sin(a)); tube('arm',[(u[0]*r,u[1]*r,z+h) for r,h in ((.03,0),(R*.3,-.1),(R*.7,-.08),(R*.95,.02),(R,.1))],.011,g,res=4); lathe('cup',(u[0]*R,u[1]*R,z+.1),[(.0,0),(.045,.01),(.05,.02),(.02,.025),(.018,.09),(0,.09)],g,sides=8); lathe('fl',(u[0]*R,u[1]*R,z+.19),[(.012,0),(.022,.03),(.016,.06),(0,.1)],b,sides=8)
            for r,h,l in ((R,-.02,.13),(R*.62,-.1,.1)): lathe('dr',(u[0]*r,u[1]*r,z+h-l),[(0,0),(.017,.03),(.006,l*.8),(0,l)],c,sides=6,smooth=10)
            a2=a+math.pi/n; pts=[(math.cos(a+(2*math.pi/n)*t)*R*.8,math.sin(a+(2*math.pi/n)*t)*R*.8,z-.13*math.sin(math.pi*t)) for t in (0,.25,.5,.75,1)]; tube('chain',pts,.006,c,res=4)
    lathe('ball',(0,0,0),[(0,-.56),(.03,-.52),(.03,-.46),(0,-.42)],c,sides=8,smooth=10)
def sofa():
    v,v2,g=mat(VEL),mat('C=8c2054;s=.22'),mat(GOLD); n=40; seat=[]; W=1.05
    slab('base',rrect(2.2,.86,.2),.1,.34,v2,.03)
    for s in (-.52,.52): o=box('cu',(s,-.04,.4),(1.02,.76,.17),v,.06,seg=4); shade(o,80)
    path=[(1.12,-.42),(1.14,-.1),(1.1,.2),(.95,.38),(.6,.44),(0,.46),(-.6,.44),(-.95,.38),(-1.1,.2),(-1.14,-.1),(-1.12,-.42)]
    import mathutils; P=[]
    for i in range(len(path)-1):
        p0=path[max(0,i-1)];p1=path[i];p2=path[i+1];p3=path[min(len(path)-1,i+2)]
        for k in range(5): t=k/5; P.append(tuple(.5*((2*p1[j])+(-p0[j]+p2[j])*t+(2*p0[j]-5*p1[j]+4*p2[j]-p3[j])*t*t+(-p0[j]+3*p1[j]-3*p2[j]+p3[j])*t**3) for j in (0,1)))
    P.append(path[-1]); N=len(P); vs=[]; f=[]
    for i,(x,y) in enumerate(P):
        h=.62+.33*max(0,min(1,(y+.1)/.5)); a=P[max(0,i-1)]; b=P[min(N-1,i+1)]; dx,dy=b[0]-a[0],b[1]-a[1]; l=math.hypot(dx,dy); nx,ny=dy/l,-dx/l; puff=.02*abs(math.sin(i*math.pi/3.5))
        for o,z in ((-.09-puff,.3),(-.1-puff,h-.06),(-.05,h),(.05,h),(.09,h-.06),(.08,.12),(-.07,.12)): vs.append((x+nx*o,y+ny*o,z))
    for i in range(N-1):
        for j in range(7): a=i*7+j; b=i*7+(j+1)%7; f.append((a,b,b+7,a+7))
    f+=[tuple(range(7)),tuple(range((N-1)*7,N*7))[::-1]]; new('back',vs,f,v,smooth=70)
    for x in (-.95,.95):
        for y in (-.32,.32): lathe('ft',(x,y,0),[(.02,0),(.03,.02),(.04,.1),(0,.1)],g,sides=12)
    for s,c in ((-.75,'f3cf7a'),(.72,'ff9cc8')): o=box('pil',(s,.17,.62),(.4,.13,.36),mat('C=%s;s=.25'%c),.06,rot=(-14,s*14,s*12),seg=4); shade(o,80)
def table():
    g=mat(GOLD); lathe('t',(0,0,0),[(.24,0),(.24,.02),(.05,.05),(.03,.1),(.03,.42),(.08,.46),(0,.46)],g,sides=28); lathe('m',(0,0,0),[(0,.46),(.4,.46),(.42,.475),(.42,.49),(.41,.5),(0,.5)],mat(MAR),sides=40)
def piano():
    k=mat('C=16121a;s=.93;g=.02'); g=mat(GOLD); pts=[(-.75,-.75),(.75,-.75),(.75,.0),(.72,.3),(.55,.55),(.3,.75),(.12,1.0),(-.05,1.2),(-.3,1.32),(-.55,1.28),(-.72,1.1),(-.75,.9)]; slab('case',pts,.62,.95,k,.012); slab('lidin',[(x*.94,y*.95+.03) for x,y in pts[1:] if y>-.7]+[(-.70,-.4),(.7,-.4)][::1],.951,.956,mat('C=9a5a2a;s=.7')) if 0 else None
    lid=slab('lid',[(x,y) for x,y in pts if y>-.7]+[(-.75,-.42),(.75,-.42)],0,.022,k,.006); lid.rotation_euler=(0,math.radians(-32),0); lid.location=(-.12,0,1.36+.0)
    box('kb',(0,-.82,.72),(1.46,.24,.09),k,.01); box('white',(0,-.83,.772),(1.26,.15,.018),mat('C=fbf6ea;s=.7'),.002)
    for i in range(36):
        if i%7 in (0,1,3,4,5): box('bk',(-.6+i*.035,-.795,.787),(.016,.09,.02),mat('C=16121a;s=.7'))
    box('fall',(0,-.7,.86),(1.46,.03,.16),k,.006,rot=(12,0,0)); box('stand',(0,-.6,1.08),(.66,.02,.24),k,.006,rot=(-18,0,0)); box('sheet',(0,-.622,1.09),(.42,.006,.2),mat('C=fff8e6;s=.2'),rot=(-18,0,0))
    for x,y in ((-.62,-.6),(.62,-.6),(-.4,1.05)): lathe('leg',(x,y,0),[(.03,0),(.035,.04),(.05,.06),(.045,.3),(.07,.55),(.08,.63),(0,.63)],k,sides=16); ball('w',(x,y,.02),.05,g)
    tube('prop',[(.62,.0,.95),(.45,.1,1.62)],.008,g,smooth=False); box('bench',(0,-1.42,.44),(.72,.34,.09),mat(VEL),.03,seg=4)
    for x in (-.3,.3):
        for y in (-1.55,-1.3): box('bl',(x,y,.2),(.04,.04,.4),k)
def bottles():
    # a run of 12 different bottles, .9 m wide
    import random; r=random.Random(5); cols=['2f8a4a','b8651f','d84a7c','58a8d8','f0dfa8','7a45d0','c02a2a','e8e8ee']; lab=mat('C=fff1df;s=.25'); cap=mat(GOLD)
    for i in range(13):
        c=mat('C=%s;s=.92;m=.05'%cols[(i*5+2)%8]); x=-.45+i*.075; t=i%4; h=.24+.05*r.random(); R=.03
        pr={0:[(R,0),(R,h*.6),(.012,h*.78),(.011,h)],1:[(R*1.05,0),(R*1.1,h*.35),(R*.7,h*.5),(.012,h*.62),(.012,h)],2:[(R*.95,0),(R*.95,h*.72),(.018,h*.8),(.016,h)],3:[(R*.6,0),(R*1.1,h*.2),(R*1.05,h*.45),(.012,h*.7),(.013,h)]}[t]
        lathe('b',(x,0,0),[(0,0)]+pr+[(0,h)],c,sides=14); lathe('l',(x,0,0),[(pr[1][0]+.0012 if t!=1 else R*1.08,h*.12),(pr[1][0]+.0012 if t!=1 else R*1.08,h*.42)] if t!=3 else [(R*1.1,h*.22),(R*1.08,h*.42)],lab,sides=14); lathe('c',(x,0,0),[(.0145,h-.012),(.0145,h+.012),(0,h+.012)],cap,sides=10)
def tap():
    g=mat(GOLD); lathe('b',(0,0,0),[(.07,0),(.07,.02),(.035,.04),(.03,.25),(.045,.3),(.045,.34),(0,.38)],g,sides=20); 
    for s in (-1,0,1): cyl('n',(s*.1,-.07,.27),.012,.12,g,rot=(90,0,0)); cyl('n2',(s*.1,-.13,.245),.01,.05,g); lathe('h',(s*.1,-.06,.29),[(.01,0),(.016,.06),(.012,.13),(0,.14)],mat('C=%s;s=.8'%('2f9e62','ffcf4a','e84a8a')[s+1]),sides=14)
    cyl('bar',(0,-.02,.27),.022,.3,g,rot=(0,90,0))
def vase():
    lathe('v',(0,0,0),[(0,0),(.17,0),(.18,.03),(.12,.08),(.2,.3),(.26,.52),(.22,.66),(.24,.7),(.2,.7),(.18,.62),(0,.6)],mat('C=efe2e4;s=.85'),sides=32); lathe('g',(0,0,0),[(.255,.5),(.268,.52),(.255,.54)],mat(GOLD),sides=32)
    import random; r=random.Random(2); G=mat('C=3f8a4f;s=.35'); 
    for i in range(13):
        a=i*2.4; R=.12+.42*r.random(); h=.75+.75*r.random(); w=.055+.03*r.random(); p=[(math.cos(a)*R*t,math.sin(a)*R*t,.62+(h-.62+.25)*math.sin(t*1.9)/1.0) for t in (0,.35,.7,1)]; vs=[]
        for k,q in enumerate(p): s=(1.0,1.5,1.2,.05)[k]*w; vs+= [(q[0]-math.sin(a)*s,q[1]+math.cos(a)*s,q[2]),(q[0],q[1],q[2]-.02),(q[0]+math.sin(a)*s,q[1]-math.cos(a)*s,q[2])]
        fs=[]
        for k in range(3): b=k*3; fs+=[(b,b+1,b+4,b+3),(b+1,b+2,b+5,b+4)]
        o=new('leaf',vs,fs,G,smooth=60); o2=new('leafb',vs,[f[::-1] for f in fs],G,smooth=60); o2.location=(0,0,-.001)
        for q in (o2,): 
            for pl in q.data.polygons: pl.flip() if pl.normal.z>0 else None
        if i%2==0: q=p[2]; 
        if i%3==0:
            for k in range(5): t=k*72; ball('fl',(p[3][0]+math.cos(math.radians(t))*.035,p[3][1]+math.sin(math.radians(t))*.035,p[3][2]+.03),(.06,.06,.03),mat('C=ff9cc8;s=.35;e=ff5fa8;p=.15'),seg=10)
def remesh(objs,name,m,vox=.02,sm=6):
    o=join(objs,name); o.data.transform(o.matrix_world); o.matrix_world=Matrix(); r=o.modifiers.new('r','REMESH'); r.mode='VOXEL'; r.voxel_size=vox; q=o.modifiers.new('s','SMOOTH'); q.iterations=sm; q.factor=.6; apply(o); d=o.modifiers.new('d','DECIMATE'); d.ratio=.22; apply(o); o.data.materials.clear(); o.data.materials.append(m)
    for p in o.data.polygons: p.material_index=0
    return shade(o,80)
def capy(body='C=ffc95a;s=.8;m=.7;g=.02;e=ff9a20;p=.10',eye='C=2a1a10;s=.9',orange='C=ff9a2e;s=.5',nose=None):
    """sitting capybara, 1 m tall, front -Y"""
    b=mat(body); B=lambda p,s,r=None: ball('x',p,s,None,rot=r)
    parts=[B((0,.14,.34),(.62,.72,.64)),B((0,.02,.46),(.54,.56,.66)),B((0,-.04,.66),(.42,.44,.44)),B((0,-.14,.79),(.35,.42,.33)),B((0,-.27,.775),(.30,.40,.30)),B((0,-.39,.755),(.285,.26,.29)),B((0,-.44,.74),(.27,.2,.27))]
    for q in (-1,1): parts+=[B((q*.15,-.22,.25),(.17,.2,.5)),B((q*.15,-.27,.05),(.15,.22,.1)),B((q*.25,.12,.16),(.24,.46,.32)),B((q*.27,-.1,.05),(.15,.32,.1)),B((q*.125,.0,.945),(.095,.06,.11),(15,0,q*15)),B((q*.09,-.40,.72),(.16,.2,.2))]
    o=remesh(parts,'capy',b,.018,5)
    for s in (-1,1): ball('e',(s*.147,-.25,.86),(.03,.055,.04),mat(eye),seg=12); ball('n',(s*.055,-.525,.80),(.04,.03,.03),mat(nose or eye),seg=10)
    ball('or',(0,-.13,1.0),(.15,.15,.135),mat(orange),seg=20); ball('lf',(.03,-.13,1.07),(.09,.035,.012),mat('C=3f8a4f;s=.4'),rot=(0,-20,25),seg=10); return o
def sconce():
    g=mat(GOLD); lathe('p',(0,-.012,0),[(0,-.012),(.07,-.012),(.075,0),(.06,.012),(0,.014)],g,rot=(90,0,0),sides=24); tube('a',[(0,-.02,0),(0,-.1,-.05),(0,-.15,.0),(0,-.15,.06)],.011,g)
    lathe('c',(0,-.15,.06),[(0,0),(.05,.005),(.055,.018),(.02,.022),(0,.022)],g,sides=20); lathe('s',(0,-.15,.08),[(.05,0),(.085,.05),(.1,.13),(.115,.2)],mat('C=ffd9a8;s=.4;e=ffc27a;p=1.5;g=0'),sides=24); lathe('si',(0,-.15,.08),[(.113,.2),(.098,.13),(.083,.05),(.048,0),(0,0)],mat('C=ffe9c8;s=.4;e=ffdca0;p=2.4;g=0'),sides=24)
def curtain():
    # 2 m wide, 3.6 high pleated velvet, origin bottom centre
    n=90; v=[]; f=[]; zs=[0,.03,1.2,2.4,3.6]
    for i in range(n+1):
        t=i/n; x=-1+2*t; 
        for k,z in enumerate(zs): a=.055*(1-.35*k/4); v.append((x,math.sin(t*2*math.pi*11)*a+math.sin(t*31+k)*.012,z))
    for i in range(n):
        for k in range(4): a=i*5+k; f.append((a,a+5,a+6,a+1))
    new('c',v,f,mat('C=9c1f4a;s=.3;g=.05'),smooth=80); v2=[(x,y+.012,z) for x,y,z in v]; o=new('cb',v2,[q[::-1] for q in f],mat('C=5a1230;s=.2'),smooth=80); tube('fr',[(-1+2*i/60,math.sin(i/60*2*math.pi*11)*.06-.004,.05) for i in range(61)],.014,mat(GOLD),res=4)
def mic():
    g,k=mat('C=d8dce4;s=.85;m=.9'),mat(DARK); lathe('b',(0,0,0),[(.15,0),(.15,.015),(.03,.03),(0,.03)],k,sides=28); cyl('p',(0,0,.7),.011,1.36,g,sides=12); lathe('m',(0,-.03,1.38),[(0,0),(.02,.0),(.03,.06),(.045,.1),(.05,.14),(.045,.19),(0,.21)],g,rot=(35,0,0),sides=20); tube('r',[(math.cos(a)*.05,math.sin(a)*.05-.09,1.475) for a in [i*math.pi/6 for i in range(12)]],.006,mat(GOLD),cyclic=True)
def speaker():
    k=mat(DARK); box('b',(0,0,.55),(.5,.42,1.1),k,.02); 
    for z,r in ((.36,.19),(.8,.12)): lathe('c',(0,-.212,z),[(r,0),(r,.01),(r*.9,.014),(r*.82,-.005),(r*.35,-.05),(r*.3,-.03),(0,-.02)][::1],mat('C=2c2833;s=.45'),rot=(90,0,0),sides=32); lathe('r',(0,-.212,z),[(r*1.0,0),(r*1.06,0),(r*1.06,.014),(r*1.0,.016)],mat('C=ff5fa8;s=.4;e=ff5fa8;p=1.2;g=0'),rot=(90,0,0),sides=32)
def coral():
    import random; r=random.Random(4); box('sand',(0,0,.03),(3.0,.62,.06),mat('C=e8d2a0;s=.1;g=.2'),.02); cols=['ff6f91','ff9a3c','b06bff','ffd35a','3fd0b0']
    for i in range(9):
        x=-1.35+i*.33+r.uniform(-.08,.08); y=r.uniform(-.18,.18); m=mat('C=%s;s=.35;e=%s;p=.18'%(cols[i%5],cols[i%5])); 
        if i%3==0:
            for k in range(6): a=k*1.05; h=.2+.2*r.random(); tube('br',[(x,y,.05),(x+math.cos(a)*.05,y+math.sin(a)*.05,.05+h*.5),(x+math.cos(a)*.13,y+math.sin(a)*.1,.05+h)],.018,m,res=4)
        elif i%3==1: o=ball('rk',(x,y,.1),(.34,.3,.26),mat('C=7a7488;s=.2;g=.25'),seg=12); ball('sp',(x+.05,y-.1,.22),(.13,.13,.1),m,seg=12)
        else:
            for k in range(5): h=.35+.35*r.random(); a=k*1.3; vs=[(x+a*.02,y+k*.02,.05),(x+a*.02+.05,y+k*.02,.05),(x+a*.05+.06,y+k*.03,.05+h*.6),(x+a*.05+.03,y+k*.03,.05+h)]; new('w',vs,[(0,1,2,3)],mat('C=3fae6a;s=.4')); new('w2',vs,[(3,2,1,0)],mat('C=2f8a52;s=.4')).location=(0,.003,0)
def fish():
    m=mat('C=ff8a2e;s=.7;e=ff8a2e;p=.25'); w=mat('C=fff6ea;s=.7;e=fff6ea;p=.2'); ball('b',(0,0,0),(.05,.15,.085),m,seg=14); ball('s',(0,-.015,0),(.052,.02,.08),w,seg=12); 
    for s in (1,-1): new('t',[(0,.06,0),(0,.13,.055),(0,.11,0),(0,.13,-.055)][::s],[(0,1,2,3)],m); new('d',[(0,-.02,.035),(0,.04,.07),(0,.05,.03)][::s],[(0,1,2)],m)
    for s in (-1,1): ball('e',(s*.019,-.05,.014),(.012,.016,.016),mat('C=1a1018;s=.9'),seg=8)
def column():
    m,g=mat('P=marble_01;m=1.8;c=ffeef2'),mat(GOLD); box('b',(0,0,.14),(.78,.78,.28),mat(WOOD),.02); box('bg',(0,0,.29),(.72,.72,.03),g,.008); n=20; pr=[]; v=[];f=[]
    N=n*4; zs=[.3,.42,3.7,3.82]
    for z in zs:
        for i in range(N): a=2*math.pi*i/N; r=.27 if z in(.3,3.82) else .262-.02*(.5+.5*math.cos(a*n)); v.append((math.cos(a)*r,math.sin(a)*r,z))
    for k in range(3):
        for i in range(N): f.append((k*N+i,k*N+(i+1)%N,(k+1)*N+(i+1)%N,(k+1)*N+i))
    new('s',v,f,m,smooth=70); lathe('ba',(0,0,0),[(.33,.3),(.35,.33),(.33,.37),(.29,.39),(.3,.42),(.27,.44)],g,sides=40); lathe('ca',(0,0,0),[(.27,3.7),(.3,3.72),(.28,3.76),(.3,3.85),(.36,4.0),(.46,4.12),(.46,4.16),(0,4.16)],g,sides=40); box('t',(0,0,4.25),(.95,.95,.18),mat(WOOD),.02)
    for i in range(8): a=i*math.pi/4; o=ball('lf',(math.cos(a)*.35,math.sin(a)*.35,3.95),(.12,.05,.26),g,seg=10); o.rotation_euler=(0,math.radians(18),a)
def poolc():
    g=mat(GOLD); lathe('p',(0,0,0),[(1.25,0),(1.25,.34),(1.29,.36),(1.29,.42),(1.12,.42),(1.12,.3),(1.1,.3)],mat('P=marble_01;m=1.8;c=ffeef2'),sides=64); lathe('r',(0,0,0),[(1.252,.1),(1.27,.12),(1.252,.14)],g,sides=64); lathe('w',(0,0,0),[(1.12,.34),(0,.341)],mat('C=2f9fc0;s=.97;e=2090c0;p=.5;g=0'),sides=64); lathe('i',(0,0,0),[(.62,.3),(.62,.62),(.66,.64),(.66,.70),(0,.70)],mat('P=marble_01;m=1.8;c=ffeef2'),sides=48); lathe('ir',(0,0,0),[(.625,.45),(.645,.47),(.625,.49)],g,sides=48)
    for i in range(16): a=i*math.pi/8; ball('co',(math.cos(a*1.7)*(.75+.02*(i%5)),math.sin(a*1.7)*(.78+.03*(i%7)),.345),(.05,.05,.01),g,seg=10)
def frame():
    g=mat(GOLD); o=slab('f',rrect(1.3,1.8,.03,3),-.03,.03,g,.012); c=slab('c',rrect(1.1,1.6,.02,3),-.1,.1,g); cut(o,c); o.rotation_euler[0]=math.radians(90); 
    for x in (-.62,.62):
        for z in (-.87,.87): ball('k',(x,-.03,z),(.13,.06,.13),g,seg=14)
    lathe('top',(0,-.03,.93),[(0,-.02),(.16,-.02),(.17,0),(.12,.03),(0,.04)],g,rot=(90,0,0),sides=5)
    box('mir',(0,.0,0),(1.12,.01,1.62),mat('C=e8e2f0;s=.98;m=1;g=0'))
def capyc(): capy()
def turn():
    # these scripts are written with the front at -Y; the game wants +Y
    bpy.context.view_layer.update()
    for o in bpy.data.objects:
        if not o.parent: o.matrix_world=Matrix.Rotation(math.pi,4,'Z')@o.matrix_world
    bpy.context.view_layer.update()
ALL={'capy':capyc,'sconce':sconce,'curtain':curtain,'mic':mic,'speaker':speaker,'coral':coral,'fish':fish,'column':column,'pool':poolc,'mirror':frame,'bj_table':bj_table,'rack':rack,'shoe':shoe,'rl_table':rl_table,'stool':stool,'slot0':lambda:slot('b3202f','ffb02e','slot0'),'slot1':lambda:slot('ff77b4','ff5fc0','slot1'),'lever':lever,'chand':chand,'sofa':sofa,'table':table,'piano':piano,'bottles':bottles,'tap':tap,'vase':vase}
for n in (A or ALL):
    reset(); ALL[n]()
    if PV: preview(os.path.join(PV,n+'.png'),(480,360),view=eval(os.environ.get("VW","(.6,-1.3,.6)")),samples=8)
    turn(); export('fun/'+n,dist=.35)
