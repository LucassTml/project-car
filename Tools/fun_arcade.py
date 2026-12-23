# Arcade models. blender -b --factory-startup --python Tools/fun_arcade.py -- [names]      (front at -Y here, turned round on export)
import sys,os,math; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
_a=sys.argv; sys.argv=_a[:_a.index('--')+1]+['__none__'] if '--' in _a else _a+['--','__none__']
src=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'fun_casino.py'),encoding='utf8').read(); exec(src[:src.index('for n in (A or ALL):')])
A=_a[_a.index('--')+1:] if '--' in _a else []
K='C=17141d;s=.5;g=.04'; MET='C=c8ccd6;s=.75;m=.85;g=.05'; WH='C=f2f0ee;s=.7;g=.04'; RUB='C=1c1a20;s=.25'
def glow(c,p=1.6): return mat('C=%s;s=.4;e=%s;p=%s;g=0'%(c,c,p))
def prof(name,pr,w,m,bevel=.01,x=0):
    """side profile [(z front,y up)] extruded across x"""
    n=len(pr); o=new(name,[(x-w/2,-z,y) for z,y in pr]+[(x+w/2,-z,y) for z,y in pr],[tuple(range(n)),tuple(range(n,2*n))[::-1]]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],m)
    if bevel: bev(o,bevel,2,25)
    return o
def stick(x,z,y,tilt,col='e83048'):
    cyl('sb',(x,-z,y+.004),.024,.01,mat(K),rot=(tilt,0,0),sides=20); tube('st',[(x,-z,y),(x,-z,y+.055)],.006,mat(MET),smooth=False); ball('sk',(x,-z,y+.07),.034,mat('C=%s;s=.85'%col),seg=18)
def button(x,z,y,tilt,col): lathe('bt',(x,-z,y),[(.017,0),(.017,.006),(.0135,.007),(.0135,.012),(0,.0135)],glow(col,.5),rot=(tilt,0,0),sides=18)
CAB=[(-.36,.0),(.30,.0),(.30,.10),(.27,.12),(.27,.78),(.40,.90),(.40,.955),(.17,1.02),(.06,1.52),(.18,1.62),(.18,1.84),(-.30,1.84),(-.36,1.6)]
def cab(col):
    k=mat(K); prof('l',CAB,.022,k,.004,-.345); prof('r',CAB,.022,k,.004,.345); t=glow(col,1.1)
    for s in (-1,1): tube('tm',[(s*.345,-z*1.004,y) for z,y in CAB[1:]],.0125,t,res=6,smooth=False)
    inner=[(-.34,.02),(.25,.02),(.25,.79),(.37,.905),(.37,.935),(.145,1.0),(.02,1.0),(-.075,1.54),(.10,1.60),(.155,1.63),(.155,1.82),(-.30,1.82),(-.34,1.6)]
    prof('in',inner,.67,mat('C=221d2b;s=.45'),.004); box('mq',(0,-.158,1.73),(.66,.012,.18),mat(MET),.003); box('coin',(0,-.255,.42),(.34,.016,.42),mat('C=2b2534;s=.5'),.008)
    for x in (-.08,.08): box('slot',(x,-.268,.5),(.07,.012,.12),mat(MET),.004); box('sl2',(x,-.276,.52),(.05,.006,.03),glow('ff3040',1.4)); box('sl3',(x,-.276,.47),(.05,.006,.03),mat(K))
    cyl('lock',(0,-.268,.33),.014,.02,mat(MET),rot=(90,0,0)); stick(-.17,.27,.968,-16); [button(.02+i*.065,.285-(.012 if i%2 else 0),.965+(.004 if i%2 else 0),16,c) for i,c in enumerate(('ffd040','40b8ff','ff5a9a'))]; [button(x,.16,1.0,16,'f4f4f4') for x in (-.05,.03)]
    for x in (-.2,.2): cyl('sp',(x,-.14,1.585),.045,.006,mat(MET),rot=(35,0,0))
    # bezel frame round the screen (centre y 1.27, tilted)
def candy():
    w=mat(WH); p=mat('C=ff8fc0;s=.7'); g=mat('C=3a3644;s=.6'); prof('base',[(-.34,.06),(.22,.06),(.26,.12),(.22,.60),(.30,.72),(.30,.76),(-.34,.76)],.66,w,.03); box('foot',(0,.05,.03),(.6,.5,.06),g,.01)
    prof('panel',[(.02,.76),(.43,.70),(.46,.74),(.44,.78),(.02,.86)],.74,w,.014); prof('pl',[(.10,.852),(.43,.788),(.43,.792),(.10,.856)],.70,p,0)
    prof('head',[(-.36,.80),(-.02,.80),(.10,.87),(.02,1.62),(-.04,1.72),(-.32,1.72),(-.40,1.5)],.76,w,.05); prof('scr',[(.05,.92),(.104,.92),(.03,1.60),(.0,1.60)],.62,g,.012)
    box('mq',(0,.10,1.83),(.74,.18,.2),w,.03); box('mq2',(0,.0,1.83),(.68,.012,.15),mat(MET),.003); stick(-.2,.30,.825,-10,'f4f4f4'); [button(-.02+(i%3)*.07,.33-(i//3)*.07,.822+(i//3)*.012,10,c) for i,c in enumerate(('ff5a9a','ffd040','40d890','40b8ff','b070ff','ff8a30'))]; box('coin',(.0,-.245,.36),(.3,.016,.3),g,.008); box('sl',(.08,-.256,.42),(.06,.01,.09),mat(MET),.003); box('sl2',(.08,-.263,.43),(.036,.006,.03),glow('40d890',1.4))
    for s in (-1,1): box('vent',(s*.383,.12,1.25),(.006,.3,.5),p,.002); tube('n',[(s*.375,-z,y) for z,y in ((.24,.12),(.21,.6),(.29,.73))],.008,glow('ff8fc0',1.3))
def racer():
    r=mat('C=d8242e;s=.75'); k=mat(K); w=mat(WH); prof('front',[(-.45,0),(.28,0),(.28,.5),(.40,.72),(.40,.78),(.16,.90),(.05,1.50),(.16,1.58),(.16,1.80),(-.36,1.80),(-.45,1.5)],.84,r,.03); prof('dash',[(.05,.80),(.42,.70),(.44,.76),(.12,.95),(.05,.95)],.78,k,.012); box('mq',(0,-.165,1.69),(.74,.012,.17),mat(MET),.003)
    lathe('wheel',(0,-.50,.88),[(.0,-.02),(.05,-.02),(.05,.02),(0,.03)],k,rot=(62,0,0),sides=20)
    import mathutils; R=mathutils.Euler((math.radians(62),0,0)).to_matrix(); c=mathutils.Vector((0,-.50,.88)); q=lambda x,y:tuple(c+R@mathutils.Vector((x,y,0)))
    tube('rim',[q(math.cos(a)*.155,math.sin(a)*.155) for a in [i*math.pi/12 for i in range(24)]],.017,mat('C=2a2430;s=.35'),cyclic=True); [tube('sp',[q(0,0),q(math.cos(a)*.15,math.sin(a)*.15)],.012,mat(MET),smooth=False) for a in (math.radians(0),math.radians(180),math.radians(-90))]; cyl('col',(0,-.43,.84),.03,.16,k,rot=(62,0,0))
    box('base',(0,-.95,.05),(.84,1.5,.1),k,.02); box('stripe',(0,-.95,.102),(.3,1.46,.006),mat('C=f4f4f4;s=.5')); 
    for x in (-.12,.06): box('ped',(x,-.36,.24),(.08,.03,.14),mat(MET),.008,rot=(30,0,0))
    o=box('seat',(0,-1.18,.40),(.52,.5,.16),r,.06,seg=4); o=box('back',(0,-1.46,.78),(.50,.14,.74),r,.06,rot=(-12,0,0),seg=4); box('bs',(0,-1.385,.78),(.2,.03,.62),mat('C=f4f4f4;s=.5'),.01,rot=(-12,0,0)); 
    for s in (-1,1): box('bol',(s*.24,-1.2,.47),(.09,.46,.13),k,.04,seg=3); box('bol2',(s*.235,-1.40,.8),(.08,.14,.6),k,.035,rot=(-12,0,0),seg=3); tube('nn',[(s*.426,-z,y) for z,y in ((.28,.05),(.28,.5),(.40,.73),(.18,.9),(.07,1.5),(.17,1.6),(.17,1.78))],.011,glow('ffd040',1.5),smooth=False)
    box('sup',(0,-1.2,.2),(.3,.3,.24),k,.02); box('head',(0,-1.56,1.2),(.3,.1,.17),k,.04,rot=(-12,0,0),seg=3); box('sh',(-.33,-.62,.5),(.06,.06,.8),k,.01); ball('shk',(-.33,-.62,.93),.055,mat(WH))
def dance():
    k=mat(K); m=mat(MET); box('plat',(0,-1.02,.11),(1.5,1.2,.22),k,.02); box('edge',(0,-1.62,.12),(1.5,.012,.1),glow('ff5fc0',1.6)); 
    for s in (-1,1): box('es',(s*.752,-1.02,.12),(.012,1.18,.1),glow('40d8ff',1.6))
    for i in range(3):
        for j in range(3): box('t%d%d'%(i,j),(-.42+i*.42,-1.02+(-.38+j*.38),.224),(.40,.36,.012),mat('C=3a3644;s=.6') if (i+j)%2==0 else mat('C=8a90a8;s=.7;m=.3'),.004)
    tube('bar',[(-.62,-.62,.2),(-.62,-.62,.95),(-.62,-.62,1.1),(-.5,-.62,1.18),(.5,-.62,1.18),(.62,-.62,1.1),(.62,-.62,.95),(.62,-.62,.2)] if 0 else [(-.66,-1.56,.2),(-.66,-1.56,1.08),(-.55,-1.56,1.14),(.55,-1.56,1.14),(.66,-1.56,1.08),(.66,-1.56,.2)],.028,mat('C=e83048;s=.7'),smooth=False)
    prof('tower',[(-.3,0),(.30,0),(.30,1.0),(.22,1.06),(.12,1.86),(.24,1.98),(.24,2.24),(-.3,2.24)],1.3,k,.02); box('mq',(0,-.246,2.11),(1.2,.012,.2),mat(MET),.003)
    for s in (-1,1):
        for z in (.35,.75): lathe('spk',(s*.4,-.302,z),[(.17,0),(.17,.012),(.15,.016),(.13,-.004),(.05,-.05),(0,-.04)],mat('C=2c2833;s=.45'),rot=(90,0,0),sides=32); lathe('spr',(s*.4,-.302,z),[(.17,0),(.182,0),(.182,.014),(.17,.014)],glow('ff5fc0' if z<.5 else '40d8ff',1.6),rot=(90,0,0),sides=32)
        tube('nn',[(s*.655,-z,y) for z,y in ((.30,.24),(.30,1.0),(.22,1.07),(.13,1.86),(.25,1.98),(.25,2.22))],.014,glow('ff5fc0',1.6),smooth=False); lathe('sl',(s*.55,-.1,2.24),[(.07,0),(.07,.04),(.05,.1),(0,.12)],glow('ffd040' if s>0 else '40d8ff',1.6),sides=20)
def claw():
    p=mat('C=ff7fb5;s=.75'); w=mat(WH); m=mat(MET); box('base',(0,0,.42),(1.1,1.0,.84),p,.03); box('foot',(0,0,.03),(1.04,.94,.06),mat(K),.01); box('bed',(0,0,.85),(1.0,.9,.03),mat('C=bfe8ff;s=.4'),.004)
    for s in (-1,1):
        for q in (-1,1): box('post',(s*.525,q*.475,1.36),(.05,.05,1.04),w,.01)
    box('top',(0,0,1.98),(1.1,1.0,.24),p,.03); box('in',(0,0,1.855),(1.0,.9,.01),glow('fff0f8',1.3)); box('mq',(0,-.505,1.98),(.96,.012,.18),m,.003); box('glf',(0,-.485,1.36),(1.0,.008,1.0),mat('G=e8f4ff20'))
    for s in (-1,1): box('gls',(s*.535,0,1.36),(.008,.9,1.0),mat('G=e8f4ff20'))
    box('bk',(0,.485,1.36),(1.0,.01,1.0),mat('C=ffd9ea;s=.6')); box('chute',(-.23,-.33,.92),(.012,.24,.13),mat('G=ff9fd060')); box('ch2',(-.365,-.21,.92),(.27,.012,.13),mat('G=ff9fd060')); box('hole',(-.365,-.33,.868),(.25,.22,.004),mat('C=100a18;s=.1'))
    box('deck',(0,-.60,.80),(1.0,.24,.05),w,.015,rot=(14,0,0)); stick(.22,.60,.83,-14); button(-.05,.62,.832,14,'ff3b6b'); button(-.17,.62,.832,14,'ffd040'); box('door',(-.3,-.505,.42),(.34,.02,.26),mat(K),.01); box('doorf',(-.3,-.512,.42),(.38,.012,.30),m,.006)
    for s in (-1,1): tube('nn',[(s*.555,-.505,.05),(s*.555,-.505,2.08)],.012,glow('ff5fa8',1.7),smooth=False)
    for x in (-.45,.45): box('rail',(x,0,1.82),(.03,.9,.03),m,.004)
def clawhead():
    # origin = top of the cable end; prongs are separate objects hinged at their top
    m=mat(MET); lathe('head',(0,0,0),[(0,-.10),(.035,-.10),(.05,-.085),(.05,-.02),(.03,0),(.012,.02),(0,.02)],m,sides=24)
    for i in range(3):
        a=i*2*math.pi/3; h=bpy.data.objects.new('prong%d'%i,None); bpy.context.scene.collection.objects.link(h); h.location=(math.cos(a)*.035,math.sin(a)*.035,-.075); h.rotation_euler=(0,0,a); o=tube('pr%d'%i,[(0,0,0),(.055,0,-.02),(.085,0,-.07),(.07,0,-.13),(.03,0,-.165)],.0065,m,parent=h); o2=ball('tip%d'%i,(.03,0,-.165),(.02,.03,.014),mat('C=ff5fa8;s=.5'),parent=h)
def pinball():
    k=mat('C=3a1a6a;s=.7'); m=mat(MET); prof('body',[(-.62,.62),(.66,.56),(.68,.72),(-.62,.98)],.6,k,.012); prof('top',[(-.58,.965),(.6,.722),(.6,.727),(-.58,.97)],.53,glow('2a6ad0',.35),0); prof('glass',[(-.6,.985),(.64,.745),(.64,.75),(-.6,.99)],.56,mat('G=e8f4ff18'),0)
    for s in (-1,1):
        for z in (-.5,.55): tube('leg',[(s*.27,-z,.6),(s*.31,-z*1.04,.0)],.018,m,smooth=False)
        box('rail',(s*.29,-.02,.875),(.03,1.28,.02),m,.005,rot=(10.8,0,0)); cyl('fb',(s*.31,-.52,.68),.014,.03,glow('ff3040',1),rot=(0,90,0))
    prof('head',[(-.68,.98),(-.42,.98),(-.36,1.62),(-.68,1.62)],.66,k,.015); box('bg',(0,.385,1.3),(.58,.012,.5),m,.003,rot=(-5.4,0,0)); import random; r=random.Random(3)
    for i in range(3): x,z=((-.12,-.12),(.12,-.14),(0,.02))[i]; y=.86-z*.2; lathe('bmp',(x,-z,y),[(.05,-.02),(.05,.01),(.03,.015),(.03,.03),(.055,.035),(.055,.05),(0,.055)],glow(('ff5a9a','ffd040','40d8ff')[i],1.2),sides=24)
    for s in (-1,1): box('fl',(s*.07,-.42,.775),(.12,.022,.02),mat('C=ffd040;s=.6'),.008,rot=(0,0,s*-24)); box('sl',(s*.18,-.3,.80),(.02,.2,.03),glow('ff5a9a',.8),.006,rot=(0,0,s*28))
    cyl('pl',(.22,-.71,.66),.012,.1,m,rot=(90,0,0)); ball('pk',(.22,-.765,.66),.034,mat(K))
def gasha(col='ff8fc0'):
    p=mat('C=%s;s=.75'%col); w=mat(WH); box('b',(0,0,.32),(.44,.44,.56),p,.03); box('f',(0,0,.03),(.4,.4,.06),mat(K),.01); lathe('n',(0,-.222,.42),[(.075,0),(.075,.015),(.055,.02),(0,.02)],w,rot=(90,0,0),sides=28); box('kn',(0,-.25,.42),(.1,.02,.026),mat(MET),.006); box('out',(0,-.222,.17),(.2,.012,.15),mat(K),.01); box('card',(0,-.223,.545),(.36,.008,.07),mat('C=fff4d0;s=.4')); box('gl',(0,0,.80),(.40,.40,.40),mat('G=e8f4ff28'),.01); box('t',(0,0,1.03),(.44,.44,.07),p,.02); box('t0',(0,0,.605),(.42,.42,.02),w)
    import random; r=random.Random(7); cs=['ff5a9a','40b8ff','ffd040','50d880','b070ff','ff8a30']
    for i in range(26): x,y,z=r.uniform(-.14,.14),r.uniform(-.14,.14),.65+(i//9)*.085+r.uniform(-.008,.008); lathe('c%d'%i,(x,y,z),[(0,-.04),(.028,-.028),(.04,0)],mat(WH),rot=(r.uniform(-50,50),r.uniform(-50,50),0),sides=12); lathe('d%d'%i,(x,y,z),[(.04,0),(.028,.028),(0,.04)],mat('C=%s;s=.85'%cs[i%6]),rot=(r.uniform(-50,50),r.uniform(-50,50),0),sides=12)
def vending():
    r=mat('C=2f8a4a;s=.7'); box('b',(0,0,.95),(.95,.72,1.8),r,.025); box('f',(0,0,.03),(.9,.66,.06),mat(K)); box('win',(-.10,-.363,1.2),(.62,.012,1.0),mat(K),.01); box('lit',(-.10,-.368,1.2),(.58,.008,.96),glow('fff6e0',.9)); cs=['2f9a4e','e8472e','f0a020','4a8ae0','e84a8a','8a5ae0']
    for j in range(4):
        box('sh',(-.10,-.39,.79+j*.24),(.58,.05,.012),mat(WH)); [lathe('can',(-.33+i*.092,-.39,.80+j*.24),[(0,0),(.026,0),(.03,.01),(.03,.105),(.024,.12),(0,.12)],mat('C=%s;s=.8;m=.3'%cs[(i+j)%6]),sides=12) for i in range(6)]
    box('pn',(.33,-.365,1.15),(.16,.012,.5),mat('C=22303a;s=.6'),.006); box('scr',(.33,-.374,1.32),(.12,.006,.06),glow('60e0ff',1)); [box('k%d'%i,(.29+(i%3)*.04,-.374,1.18-(i//3)*.045),(.028,.008,.03),mat(WH),.004) for i in range(9)]; box('sl',(.33,-.374,.98),(.07,.008,.02),mat(MET)); box('out',(-.1,-.365,.4),(.6,.012,.2),mat(K),.01); box('neon',(0,-.362,1.79),(.93,.012,.06),glow('9af0b0',1.6))
def pstool():
    m=mat(MET); lathe('b',(0,0,0),[(.17,0),(.17,.02),(.03,.04),(.022,.06),(.022,.5),(.14,.52),(0,.52)],m,sides=28); lathe('s',(0,0,0),[(0,.52),(.165,.52),(.18,.54),(.18,.57),(.16,.59),(0,.585)],mat('C=ff5a9a;s=.5'),sides=32,smooth=70); lathe('r',(0,0,0),[(.172,.528),(.187,.545),(.172,.552)],m,sides=32)
def plush():  capy(body='C=a8703c;s=.12;g=.1',eye='C=201418;s=.9',orange='C=ff9a2e;s=.3')
def dogplush():
    c='C=d8964a;s=.12;g=.1'; m=mat(c); l=mat('C=f4cf98;s=.12;g=.1'); k=mat('C=201418;s=.9'); d=mat('C=a8682c;s=.12;g=.1'); ball('b',(0,.05,.3),(.5,.46,.58),m); ball('be',(0,-.08,.28),(.36,.3,.42),l); ball('h',(0,-.05,.74),(.52,.48,.46),m); ball('mz',(0,-.27,.67),(.26,.22,.2),l); ball('n',(0,-.375,.71),(.08,.05,.06),k,seg=12)
    for s in (-1,1): ball('e',(s*.13,-.265,.79),(.06,.03,.075),k,seg=12); ball('ear',(s*.26,-.02,.76),(.11,.22,.34),d,rot=(0,s*-18,0)); ball('ft',(s*.17,-.24,.09),(.2,.32,.18),m); ball('ar',(s*.24,-.13,.36),(.14,.16,.3),m,rot=(30,s*20,0))
    ball('t',(0,.3,.3),(.12,.3,.12),m,rot=(40,0,0)); lathe('col',(0,-.02,.53),[(.19,-.02),(.215,0),(.19,.02)],mat('C=e03a4a;s=.5'),sides=24)
ALL={'cab0':lambda:cab('ff5a9a'),'cab1':lambda:cab('40d8ff'),'cab2':lambda:cab('ffd040'),'candy':candy,'racer':racer,'dance':dance,'claw':claw,'clawhead':clawhead,'pinball':pinball,'gasha0':gasha,'gasha1':lambda:gasha('7fd8ff'),'gasha2':lambda:gasha('ffe08a'),'vending':vending,'pstool':pstool,'plush':plush,'dogplush':dogplush}
for n in (A or ALL):
    reset(); ALL[n]()
    if PV: preview(os.path.join(PV,n+'.png'),(480,360),view=eval(os.environ.get("VW","(.6,-1.3,.5)")),samples=8)
    if n=='clawhead': bpy.context.view_layer.update(); export('fun/'+n,dist=.2,merge=False)
    else: turn(); export('fun/'+n,dist=.35)
